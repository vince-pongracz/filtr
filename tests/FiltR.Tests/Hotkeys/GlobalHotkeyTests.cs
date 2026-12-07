using System.ComponentModel;
using System.Windows.Input;
using FiltR.Hotkeys;
using FiltR.Tests.TestSupport;
using Keyboard = FiltR.Tests.TestSupport.Keyboard;

namespace FiltR.Tests.Hotkeys;

// STA test methods: GlobalHotkey creates a WPF window, which requires a single-threaded apartment.
[TestClass]
[TestCategory(TestCategories.Integration)]
public sealed class GlobalHotkeyTests
{
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    // F24 has no key on ordinary keyboards, so no other app is expected to use this combination.
    private const ModifierKeys Modifiers = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;
    private const Key HotkeyKey = Key.F24;

    [STATestMethod]
    public void Constructor_WhenTheCombinationIsTaken_ThrowsHotkeyAlreadyRegistered()
    {
        using var first = new GlobalHotkey(Modifiers, HotkeyKey);

        var exception = Assert.ThrowsExactly<Win32Exception>(() => new GlobalHotkey(Modifiers, HotkeyKey));

        Assert.AreEqual(ErrorHotkeyAlreadyRegistered, exception.NativeErrorCode);
    }

    [STATestMethod]
    public void Dispose_AllowsTheCombinationToBeRegisteredAgain()
    {
        // Registers Ctrl+Alt+Shift+F24 and then releases it
        new GlobalHotkey(Modifiers, HotkeyKey).Dispose();

        // Registers it again, which would fail if the release was unsuccessful.
        // using makes sure that it is released again, when the test ends.
        using var registeredAgain = new GlobalHotkey(Modifiers, HotkeyKey);
        
        // NOTE VP 2026.11.17.: No explicit assert: the second constructor throws 
        // ERROR_HOTKEY_ALREADY_REGISTERED if the combination was not released.
    }

    [STATestMethod]
    public void Pressed_IsRaisedOnceWhenTheCombinationIsPressed()
    {
        using var hotkey = new GlobalHotkey(Modifiers, HotkeyKey);
        int pressCount = 0;
        hotkey.PressedEvent += (_, _) => pressCount++;

        Keyboard.Press(Modifiers, HotkeyKey);

        Assert.IsTrue(MessagePump.RunUntil(() => pressCount > 0, TimeSpan.FromSeconds(5)), "WM_HOTKEY did not arrive.");
        Assert.AreEqual(1, pressCount);
    }
}
