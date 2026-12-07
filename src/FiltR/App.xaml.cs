using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using FiltR.Filtering;
using FiltR.Hotkeys;
using FiltR.Tray;
using H.NotifyIcon.Core;

namespace FiltR;

/// <summary>
/// Starts the background app: screen filter, tray icon and toggle hotkey.
/// There is no main window.
/// </summary>
public partial class App : Application
{
    // "Local\" scopes the mutex to the current Windows session, like the screen filter itself.
    private const string SingleInstanceMutexName = @"Local\FiltR_App";

    // TODO VP: Fixed hotkeys until the config file arrives in M2.
    private const ModifierKeys ToggleModifiers = ModifierKeys.Alt;
    private const Key ToggleKey = Key.F7;

    private Mutex? singleInstanceMutex;
    private ScreenFilter? screenFilter;
    private NightModeTrayIcon? trayIcon;
    private GlobalHotkey? toggleHotkey;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        screenFilter = new ScreenFilter();
        var nightMode = new NightMode(screenFilter);
        trayIcon = new NightModeTrayIcon(nightMode);

        try
        {
            toggleHotkey = new GlobalHotkey(ToggleModifiers, ToggleKey);
            toggleHotkey.PressedEvent += (_, _) => nightMode.Toggle();
        }
        catch (Win32Exception exception)
        {
            trayIcon.ShowNotification(
                "FiltR",
                $"The {ToggleModifiers}+{ToggleKey} hotkey could not be registered: {exception.Message}",
                NotificationIcon.Warning);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        toggleHotkey?.Dispose();
        trayIcon?.Dispose();
        screenFilter?.Dispose();
        singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
