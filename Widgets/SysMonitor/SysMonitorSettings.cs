namespace MiniDashboard.Widgets.SysMonitor;

public sealed class SysMonitorSettings
{
    /// <summary>Show top processes list (default true).</summary>
    public bool ShowTopProcesses { get; set; } = true;

    /// <summary>Number of top processes to show (3–8).</summary>
    public int TopProcessCount { get; set; } = 3;

    /// <summary>High CPU threshold (%) for HighCpuMessage.</summary>
    public double HighCpuThreshold { get; set; } = 80;
}
