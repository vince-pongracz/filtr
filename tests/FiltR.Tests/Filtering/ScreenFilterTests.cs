using FiltR.Filtering;
using FiltR.Tests.TestSupport;
using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.Filtering;

// Each test starts from normal colours and disposes its filter in a using block, so a failing assertion cannot leak into another test.
[TestClass]
[TestCategory(TestCategories.Integration)]
public sealed class ScreenFilterTests
{
    // Dims the screen by 1 %: a real, non-identity matrix that is not noticeable on screen.
    private static readonly Matrix<float> SlightDim = Matrix<float>.Build.DenseOfArray(new float[,]
    {
        { 0.99f, 0,     0,     0, 0 },
        { 0,     0.99f, 0,     0, 0 },
        { 0,     0,     0.99f, 0, 0 },
        { 0,     0,     0,     1, 0 },
        { 0,     0,     0,     0, 1 },
    });

    [TestInitialize]
    public void RequireNormalColours() =>
        MatrixAssert.AreEqual(ColourMatrices.Identity, MagnificationProbe.ReadColourEffectWithOwnRuntime());

    [TestMethod]
    public void TryApply_SetsTheColourEffectForTheWholeDesktop()
    {
        using var filter = new ScreenFilter();

        var applied = filter.TryApply(SlightDim);

        Assert.IsTrue(applied);
        MatrixAssert.AreEqual(SlightDim, MagnificationProbe.ReadColourEffect());
    }

    [TestMethod]
    public void Dispose_RestoresNormalColours()
    {
        using (var filter = new ScreenFilter())
        {
            Assert.IsTrue(filter.TryApply(SlightDim));
        }
        // it is disposed by the using block, so the colour effect should be gone

        MatrixAssert.AreEqual(ColourMatrices.Identity, MagnificationProbe.ReadColourEffectWithOwnRuntime());
    }
}
