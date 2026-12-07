using System.Runtime.InteropServices;
using FiltR.Filtering;
using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.TestSupport;

/// <summary>
/// Reads the colour effect that is active on the whole desktop, whichever process set it.
/// </summary>
/// <remarks>
/// The Magnification runtime is shared by the whole process and not reference-counted.
/// A MagUninitialize here would therefore also shut it down for a live ScreenFilter in this process.
/// </remarks>
internal static class MagnificationProbe
{
    /// <summary>
    /// Reads the effect while a live ScreenFilter keeps the runtime initialised in this process.
    /// </summary>
    public static Matrix<float> ReadColourEffect()
    {
        var rowMajor = new float[ColourMatrices.SIZE * ColourMatrices.SIZE];
        if (!MagGetFullscreenColorEffect(rowMajor))
        {
            throw new InvalidOperationException("MagGetFullscreenColorEffect failed.");
        }

        // Windows fills a C array, row by row; Math.NET's plain Dense(rows, columns, array) would read it column by column.
        return Matrix<float>.Build.DenseOfRowMajor(ColourMatrices.SIZE, ColourMatrices.SIZE, rowMajor);
    }

    /// <summary>
    /// Initialises the runtime just for the read.
    /// Use only when no ScreenFilter lives in this process.
    /// </summary>
    public static Matrix<float> ReadColourEffectWithOwnRuntime()
    {
        if (!MagInitialize())
        {
            throw new InvalidOperationException("MagInitialize failed.");
        }

        try
        {
            return ReadColourEffect();
        }
        finally
        {
            MagUninitialize();
        }
    }

    /// <summary>
    /// Checks the active effect with its own runtime.
    /// Use only when no ScreenFilter lives in this process.
    /// </summary>
    public static bool HasColourEffect(Matrix<float> expected) =>
        MatrixAssert.AreClose(expected, ReadColourEffectWithOwnRuntime());

    [DllImport("Magnification.dll")]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll")]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll")]
    private static extern bool MagGetFullscreenColorEffect([Out] float[] effect);
}
