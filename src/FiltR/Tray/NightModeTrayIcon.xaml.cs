using System.Windows;
using System.Windows.Media;
using FiltR.Filtering;
using H.NotifyIcon.Core;

namespace FiltR.Tray;

/// <summary>
/// Tray icon that shows whether the night screen mode is on, 
/// and a notification when Windows refuses the effect.
/// A left click or the menu toggles it.
/// </summary>
internal partial class NightModeTrayIcon
{
    private readonly NightMode nightMode;

    public NightModeTrayIcon(NightMode nightMode)
    {
        this.nightMode = nightMode;
        InitializeComponent();

        // Register event handler methods.
        nightMode.ChangedEvent += (_, _) => ShowState();
        nightMode.ApplyFailedEvent += (_, _) => ShowApplyFailed();
        ShowState();

        // The icon is not part of any window, so it has to be created explicitly.
        // Efficiency mode stays off: the app already idles in its message loop, and the lower process priority could delay the hotkey response under load.
        ForceCreate(enablesEfficiencyMode: false);
    }

    private void ShowApplyFailed() =>
        ShowNotification(
            "FiltR",
            "Windows refused the screen colour effect. Windows Magnifier or the built-in colour filters may be active.",
            NotificationIcon.Warning);

    private void ShowState()
    {
        // TODO VP 2026.12.07.: add the hotkey combination helper to the ToolTipText
        IconSource = (ImageSource)FindResource(nightMode.IsOn ? "OnIcon" : "OffIcon");
        ToolTipText = nightMode.IsOn ? "FiltR: night mode on" : "FiltR: night mode off";
        NightModeMenuItem.IsChecked = nightMode.IsOn;
    }

    private void OnTrayLeftMouseUp(object sender, RoutedEventArgs e) => nightMode.Toggle();

    private void OnNightModeClick(object sender, RoutedEventArgs e) => nightMode.Toggle();

    private void OnExitClick(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
