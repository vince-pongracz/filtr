using System.Runtime.InteropServices;
using System.Windows.Input;

namespace FiltR.Tests.TestSupport;

/// <summary>
/// Simulates real key presses, which reach global hotkeys just like physical ones.
/// </summary>
internal static class Keyboard
{
    private const uint KeyUp = 0x0002; // KEYEVENTF_KEYUP

    // RegisterHotKey accepts either physical key of a modifier (e.g. MOD_CONTROL means "either CTRL key"),
    // so pressing one per modifier mirrors a real user.
    private static readonly (ModifierKeys Modifier, Key Key)[] ModifierKeysInOrder =
    [
        (ModifierKeys.Control, Key.LeftCtrl),
        (ModifierKeys.Alt, Key.LeftAlt),
        (ModifierKeys.Shift, Key.LeftShift),
        (ModifierKeys.Windows, Key.LWin),
    ];

    /// <summary>
    /// Presses a key combination the way a person does: hold the modifiers, tap the key, release the modifiers.
    /// </summary>
    /// <remarks>
    /// The events are injected into the system-wide input stream, just as the keyboard driver does.
    /// That is why hotkey detection sees them: Windows raises WM_HOTKEY when the key goes down while
    /// the registered modifiers are held.
    /// Posting WM_KEYDOWN to a window would skip that detection.
    /// The release order of the modifiers does not matter, only that each is released,
    /// so none is left stuck down for later tests.
    /// </remarks>
    public static void Press(ModifierKeys modifiers, Key key)
    {
        var modifierKeys = ModifierKeysInOrder
            .Where(m => modifiers.HasFlag(m.Modifier))
            .Select(m => m.Key)
            .ToList();

        foreach (var modifierKey in modifierKeys)
        {
            Send(modifierKey, isUp: false);
        }

        Send(key, isUp: false);
        Send(key, isUp: true);

        foreach (var modifierKey in modifierKeys)
        {
            Send(modifierKey, isUp: true);
        }
    }

    private static void Send(Key key, bool isUp) =>
        keybd_event((byte)KeyInterop.VirtualKeyFromKey(key), 0, isUp ? KeyUp : 0, 0);

    // TODO VP 2026.11.17.: refactor it to SendInput...
    // keybd_event is superseded by SendInput, but it is far simpler to declare and sufficient here.
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, nuint extraInfo);
}
