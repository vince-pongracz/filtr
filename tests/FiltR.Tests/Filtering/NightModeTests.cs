using FiltR.Filtering;
using FiltR.Tests.TestSupport;
using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.Filtering;

[TestClass]
[TestCategory(TestCategories.Unit)]
public sealed class NightModeTests
{
    [TestMethod]
    public void NewNightMode_IsOffAndAppliesNothing()
    {
        var filter = new FakeScreenFilter();
        var nightMode = new NightMode(filter);

        Assert.IsFalse(nightMode.IsOn);
        Assert.IsEmpty(filter.AppliedMatrices);
    }

    [TestMethod]
    public void Toggle_TurnsOnAndAppliesGreyscale()
    {
        var filter = new FakeScreenFilter();
        var nightMode = new NightMode(filter);

        nightMode.Toggle();

        Assert.IsTrue(nightMode.IsOn);
        MatrixAssert.AreEqual(ColourMatrices.Greyscale, filter.AppliedMatrices.Single());
    }

    [TestMethod]
    public void ToggleTwice_TurnsOffAndRestoresNormalColours()
    {
        var filter = new FakeScreenFilter();
        var nightMode = new NightMode(filter);

        nightMode.Toggle();
        nightMode.Toggle();

        Assert.IsFalse(nightMode.IsOn);
        MatrixAssert.AreEqual(ColourMatrices.Identity, filter.AppliedMatrices.Last());
    }

    [TestMethod]
    public void Toggle_RaisesChangedEventAfterTheStateChanged()
    {
        var filter = new FakeScreenFilter();
        var nightMode = new NightMode(filter);
        bool? stateSeenBySubscriber = null;
        nightMode.ChangedEvent += (_, _) => stateSeenBySubscriber = nightMode.IsOn;

        nightMode.Toggle();

        Assert.IsTrue(stateSeenBySubscriber);
    }

    [TestMethod]
    public void Toggle_WhenWindowsRefusesTheEffect_KeepsTheStateAndRaisesApplyFailed()
    {
        var disabledFilter = new FakeScreenFilter { AcceptsEffects = false };
        var nightMode = new NightMode(disabledFilter);
        int changedCount = 0;
        int applyFailedCount = 0;

        nightMode.ChangedEvent += (_, _) => changedCount++;
        nightMode.ApplyFailedEvent += (_, _) => applyFailedCount++;

        nightMode.Toggle();

        Assert.IsFalse(nightMode.IsOn);
        Assert.AreEqual(0, changedCount);
        Assert.AreEqual(1, applyFailedCount);
    }

    [TestMethod]
    public void Toggle_WhenWindowsRefusesTurningOff_StaysOn()
    {
        var filter = new FakeScreenFilter();
        var nightMode = new NightMode(filter);
        nightMode.Toggle();
        filter.AcceptsEffects = false;

        nightMode.Toggle();

        Assert.IsTrue(nightMode.IsOn);
    }

    // TODO VP: maybe extract this class into a separate file? Why was not it extracted?
    private sealed class FakeScreenFilter : IScreenFilter
    {
        public bool AcceptsEffects { get; set; } = true;

        public List<Matrix<float>> AppliedMatrices { get; } = [];

        public bool TryApply(Matrix<float> matrix)
        {
            if (AcceptsEffects)
            {
                AppliedMatrices.Add(matrix);
            }

            return AcceptsEffects;
        }
    }
}
