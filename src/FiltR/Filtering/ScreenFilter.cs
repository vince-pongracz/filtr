using MathNet.Numerics.LinearAlgebra;
using Windows.Win32;
using Windows.Win32.UI.Magnification;

namespace FiltR.Filtering;

/// <summary>
/// Applies a colour matrix to the whole desktop through the Magnification API.
/// Windows removes the effect when this process exits, even after a crash.
/// </summary>
/// <remarks>
/// The Magnification functions do not set a Windows error code, so failures cannot be reported as a <see cref="System.ComponentModel.Win32Exception"/> with a meaningful reason.
/// Create only one instance per process: the Magnification runtime is shared by the whole process and not reference-counted, so disposing one instance would break any other.
/// </remarks>
internal sealed class ScreenFilter : IScreenFilter, IDisposable
{
    public ScreenFilter()
    {
        if (!PInvoke.MagInitialize())
        {
            throw new InvalidOperationException("The Windows Magnification API could not be initialised.");
        }
    }
    
    // C# normally doesn't let you handle raw memory addresses. 
    // unsafe turns that on for this single method, it's the dev's responsibility that the address passed to the MagSetFullscreenColorEffect is valid. 
    // It's needed here because Windows expects the address of the colour matrix (&effect), and the generated MAGCOLOREFFECT struct holds its 25 numbers in a fixed-size buffer. 
    // It is harmless in this case: effect is a local variable that lives until the call returns. 
    // That's also why the project file sets AllowUnsafeBlocks.
    // unsafe: to handle raw memory addresses.
    public unsafe bool TryApply(Matrix<float> matrix)
    {
        // A wrong size would otherwise fail late and unclearly: too many elements overflow the buffer, too few leave zeros.
        // These .NET 8+ guard helpers fill in the parameter name from the argument expression ([CallerArgumentExpression]),
        // so the error reads e.g. "matrix.RowCount ('4') must be equal to '5'."
        ArgumentOutOfRangeException.ThrowIfNotEqual(matrix.RowCount, ColourMatrices.SIZE);
        ArgumentOutOfRangeException.ThrowIfNotEqual(matrix.ColumnCount, ColourMatrices.SIZE);

        // Windows' float transform[5][5] is a C array, stored row by row; Math.NET stores column by column internally.
        var effect = new MAGCOLOREFFECT();
        matrix.ToRowMajorArray().CopyTo(effect.transform.AsSpan());

        return PInvoke.MagSetFullscreenColorEffect(&effect);
    }

    // At app exit this is redundant, because Windows removes the effect with the process anyway.
    // It is still the only way to restore normal colours while the process keeps running,
    // which the integration tests rely on: they create several filters in one test process.
    public void Dispose() => PInvoke.MagUninitialize();
}
