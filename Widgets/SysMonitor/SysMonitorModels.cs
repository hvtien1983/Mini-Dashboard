namespace MiniDashboard.Widgets.SysMonitor;

public sealed class ProcessInfoItem
{
    public string Name { get; init; } = "";
    public double CpuPercent { get; init; }
    public double MemoryMb { get; init; }
    public string MemoryText => MemoryMb >= 1024
        ? $"{MemoryMb / 1024:0.0} GB"
        : $"{MemoryMb:0} MB";
}

public sealed class MetricSample
{
    public DateTime TimestampUtc { get; init; }
    public double Cpu { get; init; }
    public double RamPercent { get; init; }
    public double DiskPercent { get; init; }
    public double NetDownKbps { get; init; }
    public double NetUpKbps { get; init; }
}
