using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Filtering;

/// <summary>
/// 5×5 colour matrices for <see cref="ScreenFilter"/>.
/// Windows multiplies each pixel as the row vector [R G B A 1] by the matrix.
/// Rows are input R, G, B, A, offset; columns are output R, G, B, A, w.
/// The offset row is multiplied by the constant 1, so it adds a fixed amount to each output channel, e.g. to tint or brighten.
/// The w column only keeps the matrix square for this homogeneous form; it must stay 0, 0, 0, 0, 1.
/// </summary>
/// <remarks>
/// Math.NET matrices are mutable, so each property builds a new matrix (=>) rather than sharing one static instance,
/// which any caller could otherwise change for the whole app.
/// </remarks>
internal static class ColourMatrices
{
    public const int SIZE = 5;

    public static Matrix<float> Identity => Matrix<float>.Build.DenseIdentity(SIZE);

    // Grey means equal R, G and B, so all three output columns hold the same weights and each output channel gets one brightness value.
    // That value is the weighted sum 0.2126 R + 0.7152 G + 0.0722 B, because the eye is far more sensitive to green than to blue;
    // an unweighted average would make pure blue look as bright as pure green.
    // The weights are Rec. 709's, because the Windows desktop is sRGB, which shares Rec. 709's primaries and white point.
    // The weights sum to 1, so white stays white and overall brightness is kept.
    // Strictly they apply to linear light, but the matrix sees gamma-encoded values and cannot linearise them;
    // the result is luma rather than true luminance, which is close enough for a screen filter.
    // https://en.wikipedia.org/wiki/Rec._709#Luma_coefficients
    // float[,] is a two-dimensional (rectangular) array: each inner { } is one row, so the code reads like the matrix.
    public static Matrix<float> Greyscale => Matrix<float>.Build.DenseOfArray(new float[,]
    {
        { 0.2126f, 0.2126f, 0.2126f, 0, 0 },
        { 0.7152f, 0.7152f, 0.7152f, 0, 0 },
        { 0.0722f, 0.0722f, 0.0722f, 0, 0 },
        { 0,       0,       0,       1, 0 },
        { 0,       0,       0,       0, 1 },
    });
}
