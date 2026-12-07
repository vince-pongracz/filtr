[![Build and Test](https://github.com/vince-pongracz/filtr/actions/workflows/build.yml/badge.svg)](https://github.com/vince-pongracz/filtr/actions/workflows/build.yml)



# FiltR

A night screen mode for Windows: a hotkey switches the whole screen to greyscale and back.
FiltR runs in the background with a tray icon.

See [docs/spec.md](docs/spec.md) for the full specification and milestones.

## Requirements

- Windows 10 or 11, x64
- .NET 11 SDK

## Build and run

```sh
dotnet build
dotnet run --project src/FiltR
```

- **Alt+F7** or a left click on the tray icon toggles greyscale.
- Right-click the tray icon for the menu; **Exit** quits FiltR and restores normal colours.

Windows 11 puts new tray icons in the overflow menu (^) at first; drag the moon onto the taskbar to keep it visible.

## Tests

```sh
dotnet test --filter "TestCategory!=EndToEnd"   # unit, icon and integration tests; nothing visible
dotnet test                                     # everything, including the end-to-end tests
```

- **Integration** tests use real Windows state without visible changes: a 1 % screen dim and a Ctrl+Alt+Shift+F24 hotkey.
- **EndToEnd** tests run the real FiltR.exe, press Alt+F7 and turn the screen grey for a moment. Exit FiltR first, and don't type while they run: the simulated key presses share the real keyboard input.

## Regenerating the tray icons

Under `tools`, there is the code to generate the icons used by the FiltR app.
To regenerate the icons, run the following:

```sh
dotnet run --project tools/IconGenerator -- src/FiltR/Tray/Icons
```
