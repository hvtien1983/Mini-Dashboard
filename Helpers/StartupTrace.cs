using System.Diagnostics;

namespace MiniDashboard.Helpers;

public static class StartupTrace
{
    [Conditional("DEBUG")]
    public static void Mark(string label)
    {
        var ms = (long)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
        Debug.WriteLine($"[Startup +{ms} ms] {label} (thread {Environment.CurrentManagedThreadId})");
    }
}
