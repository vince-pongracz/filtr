using MathNet.Numerics.LinearAlgebra;

namespace FiltR.Tests.TestSupport;

internal static class ScreenAssert
{
    // Polls because another process applies the effect, which takes a moment after the key press or kill.
    public static void ColourEffectBecomes(Matrix<float> expected, TimeSpan timeout)
    {
        MessagePump.RunUntil(() => MagnificationProbe.HasColourEffect(expected), timeout);
        MatrixAssert.AreEqual(expected, MagnificationProbe.ReadColourEffectWithOwnRuntime());
    }
}
