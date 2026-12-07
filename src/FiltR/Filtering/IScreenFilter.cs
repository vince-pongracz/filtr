using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Filtering;

/// <summary>
/// Applies a 5×5 colour matrix (see <see cref="ColourMatrices"/>) to the whole screen.
/// </summary>
internal interface IScreenFilter
{
    /// <summary>
    /// Applies the matrix.
    /// Returns false when Windows refuses the effect; the screen then stays as it was.
    /// </summary>
    bool TryApply(Matrix<float> matrix);
}
