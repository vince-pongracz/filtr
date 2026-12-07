using System.IO;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FiltR.Tests.TestSupport;
using H.NotifyIcon;

namespace FiltR.Tests.Tray;

// STA test methods: WPF imaging objects require a single-threaded apartment.
[TestClass]
[TestCategory(TestCategories.Unit)]
public sealed class TrayIconResourceTests
{
    private const int BitmapInfoHeaderSize = 40;
    private static readonly int[] TraySizes = [16, 20, 24, 32, 48, 64];

    // Touching PackUriHelper runs its static constructor, which registers the pack:// scheme; 
    // without it new Uri("pack://…") throws UriFormatException.
    [ClassInitialize]
    public static void RegisterPackUriScheme(TestContext context)
    {
        // Outside a running WPF app, "pack://" URIs only parse after WPF has registered the scheme, which touching PackUriHelper triggers.
        _ = PackUriHelper.UriSchemePack;
    }

    [STATestMethod]
    [DataRow("night-mode-on.ico")]
    [DataRow("night-mode-off.ico")]
    [DataRow("night-mode-on-dark.ico")]
    [DataRow("night-mode-off-dark.ico")]
    public void Icon_ContainsEveryTraySize(string fileName)
    {
        var decoder = new IconBitmapDecoder(OpenResource(fileName), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        CollectionAssert.AreEquivalent(TraySizes, decoder.Frames.Select(frame => frame.PixelWidth).ToArray());
    }

    // System.Drawing's icon reader on .NET Framework misreads PNG-compressed entries, so every entry must be a classic bitmap.
    [TestMethod]
    [DataRow("night-mode-on.ico")]
    [DataRow("night-mode-off.ico")]
    [DataRow("night-mode-on-dark.ico")]
    [DataRow("night-mode-off-dark.ico")]
    public void Icon_StoresEveryImageAsClassicBitmap(string fileName)
    {
        using var buffer = new MemoryStream();
        OpenResource(fileName).CopyTo(buffer);
        var bytes = buffer.ToArray();

        var imageCount = BitConverter.ToInt16(bytes, 4);
        for (var i = 0; i < imageCount; i++)
        {
            var imageOffset = BitConverter.ToInt32(bytes, 6 + (16 * i) + 12);
            Assert.AreEqual(BitmapInfoHeaderSize, BitConverter.ToInt32(bytes, imageOffset), $"Image {i} is not a classic bitmap.");
        }
    }

    // (14, 40) lies inside the crescent's body but away from its outline (64-pixel design grid).
    [STATestMethod]
    [DataRow("night-mode-on.ico", 255)]
    [DataRow("night-mode-off.ico", 0)]
    [DataRow("night-mode-on-dark.ico", 255)]
    [DataRow("night-mode-off-dark.ico", 0)]
    public void Icon_FillsTheCrescentOnlyWhenOn(string fileName, int expectedAlpha)
    {
        var decoder = new IconBitmapDecoder(OpenResource(fileName), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var largest = new FormatConvertedBitmap(decoder.Frames.Single(frame => frame.PixelWidth == 64), PixelFormats.Bgra32, null, 0);

        var pixel = new byte[4];
        largest.CopyPixels(new Int32Rect(14, 40, 1, 1), pixel, 4, 0);

        Assert.AreEqual(expectedAlpha, pixel[3]);
    }

    // H.NotifyIcon only converts file- or stream-based images (DrawingImage and RenderTargetBitmap throw).
    [STATestMethod]
    [DataRow("night-mode-on.ico")]
    [DataRow("night-mode-off.ico")]
    [DataRow("night-mode-on-dark.ico")]
    [DataRow("night-mode-off-dark.ico")]
    public void Icon_CanBeConvertedByNotifyIcon(string fileName)
    {
        var image = new BitmapImage(ResourceUri(fileName));

        using var icon = image.ToIcon();

        Assert.IsGreaterThan(0, icon.Width);
    }

    private static Uri ResourceUri(string fileName) =>
        new($"pack://application:,,,/FiltR;component/Tray/Icons/{fileName}");

    private static Stream OpenResource(string fileName) =>
        Application.GetResourceStream(ResourceUri(fileName))?.Stream
        ?? throw new AssertFailedException($"{fileName} is not embedded as a resource.");
}
