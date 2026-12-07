using FiltR.Filtering;
using FiltR.Tests.TestSupport;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.Filtering;

[TestClass]
[TestCategory(TestCategories.Unit)]
public sealed class ColourMatricesTests
{
    private const float TOLERANCE = 0.0001f;

    [TestMethod]
    public void Identity_LeavesColoursUnchanged()
    {
        var colour = Rgba(0.2f, 0.5f, 0.9f, 0.7f);

        var result = Transform(ColourMatrices.Identity, colour);

        // Math.NET's Vector.Equals compares element by element, exactly, which the identity matrix can meet.
        Assert.AreEqual(colour, result);
    }

    // MSTest data-driven test: each [DataRow] is one set of arguments for the method's parameters.
    // The values are attribute arguments, so they must be compile-time constants:
    // literals, enums, typeof, null, or one-dimensional arrays of these -- not e.g. decimal or DateTime.
    // They are matched to the parameters by position, so their count and types must fit the signature.
    // For computed data or other types, use the [DynamicData] attribute.
    // Each row counts as a separate test case.
    // Ref testing: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-mstest-writing-tests-data-driven
    // Ref attribute types allowed: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/attributes#2324-attribute-parameter-types
    [TestMethod]
    [DataRow(1f, 0f, 0f)]
    [DataRow(0f, 1f, 0f)]
    [DataRow(0f, 0f, 1f)]
    [DataRow(0.3f, 0.6f, 0.9f)]
    public void Greyscale_GivesEqualRedGreenAndBlue(float red, float green, float blue)
    {
        var result = Transform(ColourMatrices.Greyscale, Rgba(red, green, blue, 1));

        Assert.AreEqual(result[0], result[1], TOLERANCE);
        Assert.AreEqual(result[0], result[2], TOLERANCE);
    }

    [TestMethod]
    public void Greyscale_KeepsWhiteWhite()
    {
        var white = Rgba(1, 1, 1, 1);
        var result = Transform(ColourMatrices.Greyscale, white);

        // AlmostEqual checks the Euclidean distance between the two colours, as the weights do not sum to exactly 1 in float.
        Assert.IsTrue(result.AlmostEqual(white, TOLERANCE), $"Expected white, got {result.ToVectorString()}");
    }

    [TestMethod]
    [DataRow(1f, 0f, 0f, 0.2126f)]
    [DataRow(0f, 1f, 0f, 0.7152f)]
    [DataRow(0f, 0f, 1f, 0.0722f)]
    public void Greyscale_WeightsChannelsByRec709Luminance(float red, float green, float blue, float expectedGrey)
    {
        var result = Transform(ColourMatrices.Greyscale, Rgba(red, green, blue, 1));

        Assert.AreEqual(expectedGrey, result[0], TOLERANCE);
    }

    [TestMethod]
    public void Greyscale_KeepsAlphaUnchanged()
    {
        float alpha = 0.5f;
        var result = Transform(ColourMatrices.Greyscale, Rgba(0.2f, 0.5f, 0.9f, alpha));

        Assert.AreEqual(alpha, result[3], TOLERANCE);
    }

    // Applies the matrix the way the Magnification API does: the row vector [R G B A 1] times the matrix.
    // Math.NET Numerics handles matrices of any size: https://numerics.mathdotnet.com/Matrix
    // A colour is a vector, so it goes in and comes out as one; a matrix would wrongly suggest a transformation.
    private static Vector<float> Transform(Matrix<float> tr_matrix, Vector<float> rgba)
    {
        // Collection expression (C# 12): [...] builds a new collection of the target type, here a float[].
        // The spread element '..' copies every item of rgba in, then 1 is appended (the int converts to float).
        // Ref: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions
        var input = Vector<float>.Build.Dense([.. rgba, 1.0f]);

        // A vector on the left of '*' is a row vector, so this is [R G B A 1] × M, the same order as Windows.
        var output = input * tr_matrix;

        // The fifth output is the w column, which only keeps the matrix square and is not a colour channel.
        return output.SubVector(0, 4);
    }

    private static Vector<float> Rgba(float red, float green, float blue, float alpha) =>
        Vector<float>.Build.Dense([red, green, blue, alpha]);
}
