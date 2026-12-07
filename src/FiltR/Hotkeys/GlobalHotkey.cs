using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Interop;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace FiltR.Hotkeys;

/// <summary>
/// A system-wide hotkey registered with <c>RegisterHotKey</c>.
/// </summary>
internal sealed class GlobalHotkey : IDisposable
{
    // Hotkey ids only need to be unique per window, and every instance has its own window.
    private const int HotkeyId = 1;

    // A message-only window receives WM_HOTKEY without ever being visible.
    private const nint MessageOnlyParent = -3; // HWND_MESSAGE

    private readonly HwndSource window;

    public GlobalHotkey(ModifierKeys modifiers, Key key)
    {
        window = new HwndSource(new HwndSourceParameters("FiltR hotkey") { ParentWindow = MessageOnlyParent });
        window.AddHook(OnWindowMessage);

        // WPF's ModifierKeys values (Alt = 1, Control = 2, Shift = 4, Windows = 8) match the MOD_* flags.
        // MOD_NOREPEAT stops a held-down combination from toggling repeatedly.
        var nativeModifiers = (HOT_KEY_MODIFIERS)modifiers | HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        var virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);

        if (!PInvoke.RegisterHotKey(new HWND(window.Handle), HotkeyId, nativeModifiers, virtualKey))
        {
            var error = new Win32Exception();
            window.Dispose();
            throw error;
        }
    }

    public event EventHandler? PressedEvent;

    public void Dispose()
    {
        PInvoke.UnregisterHotKey(new HWND(window.Handle), HotkeyId);
        window.Dispose();
    }

    private nint OnWindowMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == PInvoke.WM_HOTKEY && wParam == HotkeyId)
        {
            PressedEvent?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return 0;
    }
}
