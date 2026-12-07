using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.TestSupport;

internal static class MatrixAssert
{
    private const float Tolerance = 0.0001f;

    // Element-wise on purpose: Math.NET's AlmostEqual compares the L2 norm of the whole difference matrix instead,
    // which is a different criterion and harder to relate to a single wrong element.
    // Matrices of different sizes cannot be subtracted, so Math.NET throws an ArgumentException for them.
    public static bool AreClose(Matrix<float> expected, Matrix<float> actual) =>
        (expected - actual).ForAll(element => Math.Abs(element) <= Tolerance);

    public static void AreEqual(Matrix<float> expected, Matrix<float> actual) =>
        Assert.IsTrue(
            AreClose(expected, actual),
            $"Matrices differ by more than {Tolerance}.\n" +
            $"Expected:\n{expected.ToMatrixString()}\n" +
            $"Actual:\n{actual.ToMatrixString()}");
}
