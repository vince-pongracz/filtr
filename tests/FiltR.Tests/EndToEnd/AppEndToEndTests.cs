using FiltR.Filtering;
using FiltR.Tests.TestSupport;

namespace FiltR.Tests.EndToEnd;

/// <summary>
/// Runs the real FiltR.exe.
/// These tests turn the screen grey for a moment and press Alt+F7.
/// </summary>
/// <remarks>
/// Every test starts and tears down its own app, so the tests do not depend on each other or on their order.
/// The simulated key presses share the real keyboard input stream.
/// Typing or holding a key while these tests run can change the combination Windows sees and make a test fail.
/// </remarks>
//
// STA test methods: AppUnderTest probes the hotkey with a WPF window, 
// which requires a single-threaded apartment.
// An apartment is COM's threading model: it decides which threads may call into an object.
// In a single-threaded apartment (STA) an object belongs to the thread that created it, 
// and only that thread may touch it.
// Other threads cannot call it directly; 
// their calls are queued as window messages and run by the owning thread's message loop.
// WPF builds on this: every window and control belongs to its creating thread (via its Dispatcher),
// and WPF refuses to create UI objects on a non-STA thread, throwing an InvalidOperationException.
// A WPF app's Main gets [STAThread] automatically, 
// but MSTest runs tests on multi-threaded apartment (MTA) threads by default.
// [STATestMethod] (MSTest 3.6+) runs the test on its own STA thread instead.
[TestClass]
[TestCategory(TestCategories.EndToEnd)]
public sealed class AppEndToEndTests
{
    [STATestMethod]
    public void SecondLaunch_ExitsAndLeavesTheFirstInstanceRunning()
    {
        // A using declaration (C# 8+) calls Dispose on the variable when the enclosing scope ends,
        // here it is the end of the test method.
        // Ref: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/using
        // The compiler turns it into a try/finally,
        // so Dispose runs even when an Assert fails, because a failing Assert throws an exception.
        // Several using declarations are disposed in reverse order.
        // app.Dispose kills FiltR and waits until the screen and the hotkey are released.
        // secondInstance is a plain Process: its Dispose only frees the OS handle and does not end the process,
        // which is why the test kills it explicitly when it keeps running.
        using var app = AppUnderTest.Start();
        using var secondInstance = AppUnderTest.StartAnotherInstance();

        var secondInstanceExited = secondInstance.WaitForExit(AppUnderTest.TIMEOUT);
        if (!secondInstanceExited)
        {
            secondInstance.Kill();
        }

        Assert.IsTrue(secondInstanceExited, "[FAIL] The 2nd kept running.");
        Assert.IsFalse(app.HasExited, "[FAIL] The 1st instance exited.");
    }

    [STATestMethod]
    public void ToggleHotkey_SwitchesGreyscaleOnAndOff()
    {
        using var app = AppUnderTest.Start();

        app.PressToggleHotkey();
        ScreenAssert.ColourEffectBecomes(ColourMatrices.Greyscale, AppUnderTest.TIMEOUT);

        app.PressToggleHotkey();
        ScreenAssert.ColourEffectBecomes(ColourMatrices.Identity, AppUnderTest.TIMEOUT);
    }

    [STATestMethod]
    public void KillingTheApp_RemovesTheColourEffect()
    {
        using var app = AppUnderTest.Start();
        app.PressToggleHotkey();
        ScreenAssert.ColourEffectBecomes(ColourMatrices.Greyscale, AppUnderTest.TIMEOUT);

        app.Kill();

        ScreenAssert.ColourEffectBecomes(ColourMatrices.Identity, AppUnderTest.TIMEOUT);
    }
}
