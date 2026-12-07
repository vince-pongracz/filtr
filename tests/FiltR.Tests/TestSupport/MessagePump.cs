using System.Diagnostics;
using System.Windows.Threading;

namespace FiltR.Tests.TestSupport;

/// <summary>
/// Processes window messages on the current thread, so that messages such as WM_HOTKEY get delivered.
/// </summary>
internal static class MessagePump
{
    public static bool RunUntil(Func<bool> condition, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (stopwatch.Elapsed > timeout)
            {
                return false;
            }

            ProcessPendingMessages();
            Thread.Sleep(10);
        }

        return true;
    }

    // Runs a nested message loop until the dispatcher reaches the low-priority callback, i.e. until all messages already queued have been handled.
    private static void ProcessPendingMessages()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }
}
