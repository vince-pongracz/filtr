# FiltR specification

## Overview

FiltR is a night screen mode program for Windows desktop devices.

- Configurable hotkeys switch between the night screen mode (e.g. greyscale) and the normal screen mode.
- The night screen mode is configurable: warmer colours, greyscale, or a custom colour matrix.
- Configurable schedules switch the night screen mode on and off, e.g. on at 22:00 on Mon–Fri and off at 06:00 the next morning.
- The app always runs in the background. Closing the settings window does not exit it; it keeps running as a low-power task that sleeps until a hotkey is pressed or a schedule fires.
- A tray icon (notification area) shows the current state, similar to the Bluetooth or Wi-Fi icons.
- A settings window configures the schedules, the presets and everything else in `config.yaml`.
- The settings window has its own night mode with a light/dark toggle.

## Technology

- C#, .NET 11 (`net11.0-windows8.0`: the Magnification colour effect needs Windows 8), x64 only.
- WPF for all UI. No WinForms (`UseWindowsForms` stays off).
- `global.json` pins the .NET 11 SDK, because this machine also has the .NET 10 SDK installed. `dotnet` command reads/uses it, checking for .NET versions.

| Feature | API / library |
| --- | --- |
| Screen filter | `MagInitialize`, `MagSetFullscreenColorEffect`, `MagUninitialize` (Magnification.dll), via CsWin32. The Magnification API does not support 32-bit processes on 64-bit Windows, hence x64 only. |
| Colour matrices | Math.NET Numerics (`Matrix<float>`), for presets, blending and tests; flattened row by row only when handed to Windows. |
| Global hotkey | `RegisterHotKey`, with `WM_HOTKEY` received through a WPF `HwndSource` hook. Registration fails if another app already owns the combination; the settings window shows this. |
| Tray icon | H.NotifyIcon.Wpf. Separate on/off icons, with variants for light and dark taskbars. The `.ico` files are drawn by `tools/IconGenerator` (H.NotifyIcon only accepts file-based images, and its generated text icons are not centred). |
| Settings UI | WPF + WPF-UI (lepoco) for a Windows 11 look |
| Settings window theme | WPF-UI: `System` follows the Windows app mode (`SystemThemeWatcher`); `Light` and `Dark` are fixed. |
| Config | YamlDotNet → `%APPDATA%\FiltR\config.yaml` |
| Sleep/wake, clock changes, lock/unlock | `SystemEvents.PowerModeChanged`, `SystemEvents.TimeChanged`, `SystemEvents.SessionSwitch` |
| Start with Windows | Registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin needed) |
| Only one copy running | The app holds a named `Mutex`, so no duplicates start. A second launch sends a message through a named pipe so the running copy opens its settings window, then exits. |
| Notifications | H.NotifyIcon.Wpf's built-in notifications (Windows 10/11 display them as toasts); no extra package. |
| Installer | Velopack (installer plus auto-update) or Inno Setup. Without code signing, SmartScreen shows a warning. |

## Architecture

The full-screen colour effect belongs to the process that set it: Windows removes it as soon as that process exits, even after a crash (verified 2026-11-17). Consequences:

- One process owns the filter, the tray icon, the hotkeys and the schedules.
- The settings window runs in the same process. Closing it only closes the window; the app exits only through the tray menu's Exit.
- The settings window's live preview uses the same filter service directly.

## Screen filter

`MagSetFullscreenColorEffect` applies a 5×5 colour matrix to the whole desktop (all monitors at once). Rows are input R, G, B, A, offset; columns are output R, G, B, A, w.

Alternatives that were rejected:

- `SetDeviceGammaRamp`: adjusts each colour channel separately and cannot mix channels, so it cannot produce greyscale.
- The built-in Windows colour filters (`HKCU\Software\Microsoft\ColorFiltering` plus simulating Win+Ctrl+C): a registry change only takes effect after the toggle, and only fixed filters are available.

Intensity blends between the identity matrix (no effect) and the preset's matrix. Fades animate the intensity over `fadeSeconds`.

Known limits:

- The lock screen is a separate secure desktop, so the filter probably does not cover it (to be confirmed in M0).
- The filter conflicts with Windows Magnifier and the built-in colour filters.
- Some exclusive-fullscreen or HDR games may bypass it.

## Hotkeys

- The default hotkey toggles the night screen mode on and off, regardless of the current state.
- The Fn key is handled by the keyboard's firmware and never reaches Windows, so it cannot be part of a hotkey. The default is Alt+F7.
- `RegisterHotKey` takes the combination away from every other app (e.g. Alt+F7 is Find Usages in JetBrains IDEs).
- A schedule's optional hotkey works alongside the default hotkey:
  - If its preset is not active, it switches to that preset, replacing whichever preset is active (e.g. greyscale → warm).
  - If its preset is active, it switches the night screen mode off.
- All hotkeys must differ from each other.

## Scheduler

- Only one preset is active at any time. Schedules must not overlap; config validation rejects overlapping schedules.
- A schedule switches its preset on at its start time and off at its end time. The trigger only applies the state; nothing polls afterwards.
- Overnight schedules work seamlessly: 22:00–06:00 does not switch off and on again at midnight. The schedule belongs to the day it starts, so Fri 22:00 runs until Sat 06:00.
- Re-evaluate when:
  - the timer reaches the next start or end time;
  - the PC wakes from sleep;
  - the clock, time zone or daylight-saving time changes (the timer is recalculated, otherwise it fires an hour early or late);
  - the session is unlocked: re-apply the current state only, in case Windows dropped the filter (to be confirmed in M0).
- After waking from sleep, the state changes only if a start or end time passed while the PC was asleep; the latest one that passed wins. Otherwise the current state stays, including a manual override.
- Locking or unlocking does not change the state.
- Manual override: a hotkey switches the state regardless of the schedule, so the app tracks the current state. The override holds until the next start or end time.

## Notifications

When `showNotifications` is true, the tray icon shows a short notification when a schedule switches the night screen mode on or off.

Problems are always shown, regardless of `showNotifications`:

- a hotkey cannot be registered;
- Windows refuses the colour effect (e.g. while Windows Magnifier or the built-in colour filters are active). The night screen mode then keeps its previous state.

## Config

`%APPDATA%\FiltR\config.yaml`, read and written with YamlDotNet.

- Saving from the settings window rewrites the file, which drops hand-written comments. The explanatory comments are kept by declaring them on the config model with `[YamlMember(Description = "...")]`, which YamlDotNet writes as `#` comments above each setting.
- YamlDotNet reads `22:00` into a `TimeOnly` correctly, but writes a `TimeOnly` back as an object (`hour:`, `minute:`, …). A small `IYamlTypeConverter` writes times as `"HH:mm"`.

Template:

```yaml
startWithWindows: true
showNotifications: true
appTheme: System              # System | Light | Dark (the settings window's own night mode)

# Default hotkey, toggles the night screen mode on and off regardless of the current state.
manualToggle:
  hotkey: { modifiers: [Alt], key: F7 }   # modifiers: Alt | Ctrl | Shift | Win
  preset: greyscale

presets:
  - id: greyscale
    name: Greyscale
    kind: Greyscale           # Greyscale | Warm | Custom
    intensity: 1.0            # 0.0 = no effect, 1.0 = full effect
    brightness: 1.0           # 1.0 = unchanged, lower values dim the screen
  - id: warm
    name: Warm
    kind: Warm
    intensity: 0.6
    brightness: 1.0
  - id: red-night
    name: Red night
    kind: Custom
    # 5x5 colour matrix for MagSetFullscreenColorEffect.
    # Rows = input R, G, B, A, offset; columns = output R, G, B, A, w.
    # This one maps luminance (Rec. 709 weights) to red only.
    matrix:
      - [0.21, 0, 0, 0, 0]
      - [0.72, 0, 0, 0, 0]
      - [0.07, 0, 0, 0, 0]
      - [0,    0, 0, 1, 0]
      - [0,    0, 0, 0, 1]

schedules:
  - enabled: true
    days: [Mon, Tue, Wed, Thu, Fri]
    start: "22:00"
    end: "06:00"              # earlier than start, so it ends the next morning
    preset: greyscale
    fadeSeconds: 4            # optional; omit for an instant switch
    # Optional; see "Hotkeys". Must differ from manualToggle.hotkey and from other schedules' hotkeys.
    hotkey: { modifiers: [Ctrl, Alt], key: B }
```

## Milestones

- **M0 – quick test:** a console app that turns greyscale on, waits for a key, and turns it off.
  - Done: the filter is removed when the process is killed (verified 2026-11-17).
  - To do: check whether the filter covers the lock screen, and whether it survives lock/unlock and a UAC prompt.
- **M1:** tray icon plus a fixed hotkey that toggles greyscale, with on/off icons and tray menu items Toggle and Exit.
  - Done (2026-11-17): Alt+F7 and a left click on the tray icon toggle greyscale; the tray menu has Night mode and Exit; a second launch exits at once.
  - To do: tray icon variants for the light taskbar.
- **M2:** YAML config, several presets, a strength setting and fade transitions.
- **M3:** the scheduler, handling for sleep/wake and clock changes, manual override, and notifications. Write the unit tests here.
- **M4:** settings window with a hotkey recorder, preset editor with live preview, schedule editor, and the light/dark toggle.
- **M5:** start with Windows, single-instance check, installer.
- **M6 (optional):** per-app exceptions.
