using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Draws FiltR's tray icons and writes them as multi-size .ico files, so Windows can pick a sharp size for every display scaling.
// Usage: dotnet run --project tools/IconGenerator -- <output directory>

// NOTE VP 2026.12.07.: "Runs without a main": it is C# top-level statements. 
// ---
// Compiler wraps the file in a generated Program class with a Main method, 
// makes args available, and turns WriteIcon and EncodeIconImage 
// into local functions inside that Main.
// Docs: https://learn.microsoft.com/en-gb/dotnet/csharp/fundamentals/program-structure/top-level-statements
// Only one file per project may do this!

const double DesignSize = 64;
int[] iconSizes = [16, 20, 24, 32, 48, 64];

// A crescent moon: a disc minus an offset disc.
var crescent = new CombinedGeometry(
    GeometryCombineMode.Exclude,
    new EllipseGeometry(new Point(30, 34), 24, 24),
    new EllipseGeometry(new Point(44, 22), 20, 20));

// TODO VP 2026.12.07.: Solve that it is considered from the repo root.
string outputDirectory = "src/FiltR/Tray/Icons";

if (args.Length != 1)
{
    Console.WriteLine("Output directory specification is weird (too many or no args), using default: " + outputDirectory);
    Console.WriteLine("---");
    Console.WriteLine("Usage: dotnet run --project tools/IconGenerator -- <output directory>");
} 
else {
    outputDirectory = args[0];
    Console.WriteLine("Output directory: " + outputDirectory);
}
Directory.CreateDirectory(outputDirectory);

// White icons: for a dark taskbar.
WriteIcon("night-mode-on.ico", new GeometryDrawing(Brushes.White, null, crescent));
WriteIcon("night-mode-off.ico", new GeometryDrawing(null, new Pen(Brushes.White, 5), crescent));
// Dark icons: for a light taskbar.
// TODO VP 2026.12.07.: Depending on system settings/theme, use white or dark icons in the app...
// "Misplaced TODO: "Depending on system settings/theme, use white or dark icons" sits in the generator, but the choice happens at runtime in NightModeTrayIcon. The approach is in my previous message: read SystemUsesLightTheme and react to SystemEvents.UserPreferenceChanged."
WriteIcon("night-mode-on-dark.ico", new GeometryDrawing(Brushes.Black, null, crescent));
WriteIcon("night-mode-off-dark.ico", new GeometryDrawing(null, new Pen(Brushes.Black, 5), crescent));



void WriteIcon(string fileName, Drawing drawing)
{
    var images = iconSizes.Select(size => (size, data: EncodeIconImage(drawing, size))).ToList();

    using var writer = new BinaryWriter(File.Create(Path.Combine(outputDirectory, fileName)));

    // ICONDIR header: reserved, type (1 = icon), image count.
    writer.Write((short)0);
    writer.Write((short)1);
    writer.Write((short)images.Count);

    // One ICONDIRENTRY per image.
    // TODO VP 2026.12.07.: use constants instead of magic numbers, or a struct with [StructLayout(LayoutKind.Sequential)].
    var offset = 6 + (16 * images.Count);
    foreach (var (size, data) in images)
    {
        writer.Write((byte)size);  // width
        writer.Write((byte)size);  // height
        writer.Write((byte)0);     // palette colours
        writer.Write((byte)0);     // reserved
        writer.Write((short)1);    // colour planes
        writer.Write((short)32);   // bits per pixel
        writer.Write(data.Length);
        writer.Write(offset);
        offset += data.Length;
    }

    foreach (var (_, data) in images)
    {
        writer.Write(data);
    }
}

// Encodes one image in the classic BMP (DIB) icon format rather than PNG: System.Drawing's icon reader on .NET Framework misreads PNG entries, and DIB entries work everywhere.
static byte[] EncodeIconImage(Drawing drawing, int size)
{
    var visual = new DrawingVisual();
    using (var context = visual.RenderOpen())
    {
        context.PushTransform(new ScaleTransform(size / DesignSize, size / DesignSize));
        context.DrawDrawing(drawing);
    }

    var rendered = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
    rendered.Render(visual);

    // Icons expect straight alpha, while WPF renders premultiplied alpha.
    var pixels = new byte[size * size * 4];
    new FormatConvertedBitmap(rendered, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, size * 4, 0);

    // NOTE VP 2026.12.07.: auto-closes the stream at the end of the scope -- like defer in Go
    // Dispose order is reverse of the order of creation.
    using var stream = new MemoryStream();
    using var writer = new BinaryWriter(stream);

    // BITMAPINFOHEADER; the height counts twice because the colour image is followed by the AND mask.
    writer.Write(40);
    writer.Write(size);
    writer.Write(size * 2);
    writer.Write((short)1);   // planes
    writer.Write((short)32);  // bits per pixel
    writer.Write(new byte[24]); // no compression, default sizes, resolutions and palette

    // DIB rows are stored bottom-up.
    for (var row = size - 1; row >= 0; row--)
    {
        writer.Write(pixels, row * size * 4, size * 4);
    }

    // AND mask: all zeros, as the alpha channel already defines transparency.
    // Rows are padded to 32 bits.
    var maskRowBytes = (size + 31) / 32 * 4;
    writer.Write(new byte[maskRowBytes * size]);

    writer.Flush();
    return stream.ToArray();
}
