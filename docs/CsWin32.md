# CsWin32 in FiltR

FiltR calls a few Windows functions directly: the Magnification API for the screen filter, and `RegisterHotKey` for the global hotkey.
[CsWin32](https://github.com/microsoft/CsWin32) (NuGet package `Microsoft.Windows.CsWin32`) writes the C# declarations for these calls, so nobody has to write `[DllImport]` signatures and structs by hand.

Everything below was checked on 2026-11-17 against the CsWin32 documentation and this project's build (CsWin32 0.3.371, .NET 11).

## What it is

- A C# source generator by Microsoft (MIT licence) that adds "a user-defined set of Win32 P/Invoke methods and supporting types" to a project ([README](https://github.com/microsoft/CsWin32)).
- It reads Microsoft's machine-readable description of the Windows API, the `Microsoft.Windows.SDK.Win32Metadata` `.winmd` files.
- It runs at compile time and generates code only for the names listed in [src/FiltR/NativeMethods.txt](../src/FiltR/NativeMethods.txt).

## How FiltR uses it

- `NativeMethods.txt` lists one name per line; lines starting with `//` are comments ([getting started](https://microsoft.github.io/CsWin32/docs/getting-started.html)).
- The functions and constants appear on the `Windows.Win32.PInvoke` class, e.g. `PInvoke.MagInitialize()` and `PInvoke.WM_HOTKEY`.
- Supporting types appear under the `Windows.Win32` namespace, e.g. `MAGCOLOREFFECT`, `HWND` and `HOT_KEY_MODIFIERS`.
- The generated declarations load DLLs from `System32` only (`DefaultDllImportSearchPaths(DllImportSearchPath.System32)`).
- The generated code is `internal`, so it stays inside the FiltR assembly.

## Nothing ships with the app

- The package reference has `PrivateAssets="all"`: it is a build-time tool and not a dependency of the app.
- The build output contains no CsWin32 assembly, only FiltR's own files and the H.NotifyIcon libraries.

## Unsafe code

- CsWin32's generated code uses pointers, so it needs `AllowUnsafeBlocks`.
- The CsWin32 package sets `AllowUnsafeBlocks` to `true` itself (in its `Microsoft.Windows.CsWin32.props`).
- FiltR's project file sets it explicitly anyway, because `ScreenFilter.TryApply` passes a pointer to Windows (`&effect`) and our own code should not rely on a package default.
- `MagSetFullscreenColorEffect` is generated with a pointer parameter only (`MAGCOLOREFFECT*`), and `MAGCOLOREFFECT` holds its 25 values in a fixed-size buffer, hence the `unsafe` method.

## CsWin32 and x64

FiltR builds as x64 only, and that requirement comes from Windows, not from CsWin32.

- Microsoft states: "The Magnification API is not supported under WOW64; that is, a 32-bit magnifier application will not run correctly on 64-bit Windows" ([Magnification API overview](https://learn.microsoft.com/en-us/windows/win32/winauto/magapi/magapi-intro)).
- `Magnification.dll` exists in both `System32` (64-bit) and `SysWOW64` (32-bit), so a 32-bit build would still load; it is simply unsupported.
- CsWin32 generates ordinary C# source, which compiles for any target.
- Handles such as `HWND` and `HANDLE` are generated as structs around a `void*` pointer, whose size follows the process (8 bytes in an x64 process).
- Some Windows APIs differ per CPU architecture; CsWin32 only generates those when the project targets a specific architecture, and warns with PInvoke005 under Any CPU ([architecture-specific APIs](https://microsoft.github.io/CsWin32/docs/ArchSpecificAPIs.html)).
- None of FiltR's APIs are architecture-specific: the project also builds as Any CPU without errors or PInvoke005 warnings.
- `<PlatformTarget>x64</PlatformTarget>` therefore exists only for the Magnification API's support statement.

## Adding a Windows function

1. Add its name (or a struct or constant name) to `NativeMethods.txt`.
2. Build; the declaration appears on `Windows.Win32.PInvoke`.
3. Check the generated signature, e.g. whether it sets `SetLastError` (the Magnification functions do not, so `new Win32Exception()` would report an unrelated error for them).

To read the generated code, build with `-p:EmitCompilerGeneratedFiles=true`; the files then appear under `obj/`.
