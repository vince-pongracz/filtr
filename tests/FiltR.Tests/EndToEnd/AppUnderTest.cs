using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using FiltR.Filtering;
using FiltR.Hotkeys;
using FiltR.Tests.TestSupport;
using Keyboard = FiltR.Tests.TestSupport.Keyboard;

namespace FiltR.Tests.EndToEnd;

/// <summary>
/// The real FiltR.exe, started from a clean state for one test and torn down afterwards.
/// </summary>
/// <remarks>
/// Probing the hotkey creates a WPF window, so this class must be used from an STA thread.
/// </remarks>
internal sealed class AppUnderTest : IDisposable
{
    public static readonly TimeSpan TIMEOUT = TimeSpan.FromSeconds(15);

    // ERROR_HOTKEY_ALREADY_REGISTERED (1409, 0x581) is a Windows system error code from WinError.h.
    // RegisterHotKey fails with it when another app has already taken the same key combination.
    // GlobalHotkey turns a failed RegisterHotKey into a Win32Exception,
    // whose parameterless constructor stores the last Win32 error (GetLastError) in NativeErrorCode.
    // Comparing NativeErrorCode with this code tells "Alt+F7 is taken" apart from any other failure.
    // Ref: https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--1300-1699-
    // Ref: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey
    private const int ErrorHotkeyAlreadyRegistered = 1409;

    // TODO VP: later take these from the config file
    private const ModifierKeys ToggleModifiers = ModifierKeys.Alt;
    private const Key ToggleKey = Key.F7;

    private static readonly string AppPath = Path.Combine(AppContext.BaseDirectory, "FiltR.exe");

    private readonly Process process;

    private AppUnderTest(Process process) => this.process = process;

    public bool HasExited => process.HasExited;

    public static AppUnderTest Start()
    {
        RequireCleanState();

        var app = new AppUnderTest(Process.Start(AppPath));
        try
        {
            // Input idle means startup has finished and the message loop runs, so the hotkey is registered by now.
            // Probing earlier could briefly take Alt+F7 away from the starting app.
            Assert.IsTrue(app.process.WaitForInputIdle(TIMEOUT), "FiltR did not finish starting.");
            Assert.IsTrue(IsToggleHotkeyTaken(), "FiltR did not register Alt+F7.");
            return app;
        }
        catch
        {
            app.Dispose();
            throw;
        }
    }

    public static Process StartAnotherInstance() => Process.Start(AppPath);

    public void PressToggleHotkey() => Keyboard.Press(ToggleModifiers, ToggleKey);

    public void Kill()
    {
        process.Kill();
        process.WaitForExit();
    }

    // Waits instead of asserting, so that a failure here cannot hide the test's own failure.
    // The next test's clean-state check reports anything that was not released.
    public void Dispose()
    {
        if (!process.HasExited)
        {
            Kill();
        }

        process.Dispose();
        MessagePump.RunUntil(IsCleanState, TIMEOUT);
    }

    private static void RequireCleanState()
    {
        // Assert.Inconclusive throws an AssertInconclusiveException, which ends the test straight away,
        // like a failing Assert does.
        // The runner reports the test as inconclusive instead of failed, and shows the message in the results.
        // That fits here: these checks find a problem with the machine, not with FiltR,
        // so the test cannot tell whether FiltR works and must not claim that it is broken.
        // Ref: https://learn.microsoft.com/en-us/dotnet/api/microsoft.visualstudio.testtools.unittesting.assert.inconclusive
        if (Process.GetProcessesByName("FiltR").Length > 0)
        {
            Assert.Inconclusive("FiltR is already running; exit it before running the end-to-end tests.");
        }

        if (!MagnificationProbe.HasColourEffect(ColourMatrices.Identity))
        {
            Assert.Inconclusive("The screen already has a colour effect; turn off Windows Magnifier and the colour filters.");
        }

        if (IsToggleHotkeyTaken())
        {
            Assert.Inconclusive("Another app uses Alt+F7.");
        }
    }

    private static bool IsCleanState() =>
        MagnificationProbe.HasColourEffect(ColourMatrices.Identity) && !IsToggleHotkeyTaken();

    private static bool IsToggleHotkeyTaken()
    {
        try
        {
            new GlobalHotkey(ToggleModifiers, ToggleKey).Dispose();
            return false;
        }
        // The exception filter (when ...) catches only the "already registered" error.
        // Any other exception, e.g. a Win32Exception with a different code, is not caught and keeps propagating,
        // so MSTest reports it as a test failure, with its message and stack trace.
        // A filter is evaluated before the stack is unwound, so a rejected exception keeps its original stack trace.
        // Ref: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/exception-handling-statements#a-when-exception-filter
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorHotkeyAlreadyRegistered)
        {
            return true;
        }
    }
}
