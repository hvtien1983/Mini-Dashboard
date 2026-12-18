using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MiniDashboard.Core;
using MiniDashboard.Core.Messages;
using MiniDashboard.Models;
using MiniDashboard.Controls;

namespace MiniDashboard.Widgets.SysMonitor;

public sealed partial class SysMonitorViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly SysMonitorSettings _settings;
    private readonly IServiceProvider? _services;
    private bool _isShown;
    private PerformanceCounter? _cpuCounter;
    private PerformanceCounter? _diskReadCounter;
    private long _prevBytesReceived;
    private long _prevBytesSent;
    private DateTime _prevNetSampleUtc = DateTime.MinValue;
    private readonly Queue<double> _cpuHistory = new(60);
    private readonly Queue<double> _netHistory = new(60);
    private bool _highCpuSent;

    public SysMonitorViewModel(WidgetInstance instance, IServiceProvider? services = null) : base(instance)
    {
        _services = services;
        _settings = GetSettings<SysMonitorSettings>();
        // Chỉ đọc settings — không gán property, không timer, không SaveSettings.
    }

    // ── Bindable properties ──────────────────────────────────────────────

    [ObservableProperty] private double _cpuPercent;
    [ObservableProperty] private double _ramPercent;
    [ObservableProperty] private double _ramUsedGb;
    [ObservableProperty] private double _ramTotalGb;
    [ObservableProperty] private double _diskPercent;
    [ObservableProperty] private double _diskUsedGb;
    [ObservableProperty] private double _diskTotalGb;
    [ObservableProperty] private double _netDownKbps;
    [ObservableProperty] private double _netUpKbps;
    [ObservableProperty] private string _netDownText = "0 KB/s";
    [ObservableProperty] private string _netUpText = "0 KB/s";
    [ObservableProperty] private string _diskReadSpeedText = "0 KB/s";
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private IReadOnlyList<double>? _cpuSparkline;
    [ObservableProperty] private IReadOnlyList<double>? _netSparkline;

    public ObservableCollection<ProcessInfoItem> TopProcesses { get; } = new();

    public bool ShowTopProcesses => _settings.ShowTopProcesses;

    // ── Lifecycle ────────────────────────────────────────────────────────

    public override void OnShown()
    {
        _isShown = true;
        EnsureCounters();
        // First sample is often 0 for PerformanceCounter — take a second one quickly.
        SampleMetrics();
    }

    public override void OnHidden()
    {
        _isShown = false;
        // Keep counters alive; they are cheap. Only stop work.
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (!_isShown) return;
        SampleMetrics();
    }

        protected override void OnDispose()
        {
            _isShown = false;
            _cpuCounter?.Dispose();
            _cpuCounter = null;
            _diskReadCounter?.Dispose();
            _diskReadCounter = null;
        }

    // ── Sampling ─────────────────────────────────────────────────────────

    private void EnsureCounters()
    {
        if (_cpuCounter is not null) return;
        try
        {
            // Prefer modern utility counter (matches Task Manager better on variable-frequency CPUs).
            _cpuCounter = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total", true);
            _ = _cpuCounter.NextValue(); // prime
        }
        catch
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                _ = _cpuCounter.NextValue();
            }
            catch
            {
                _cpuCounter = null;
            }
        }

        try
        {
            _diskReadCounter = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total", true);
            _ = _diskReadCounter.NextValue(); // prime
        }
        catch
        {
            _diskReadCounter = null;
        }
    }

    private void SampleMetrics()
    {
        try
        {
            // CPU
            double cpu = 0;
            if (_cpuCounter is not null)
            {
                cpu = Math.Clamp(_cpuCounter.NextValue(), 0, 100);
            }
            CpuPercent = Math.Round(cpu, 0);

            // RAM via GlobalMemoryStatusEx
            if (TryGetMemory(out var totalPhys, out var availPhys))
            {
                var used = totalPhys - availPhys;
                RamTotalGb = Math.Round(totalPhys / (1024.0 * 1024 * 1024), 1);
                RamUsedGb = Math.Round(used / (1024.0 * 1024 * 1024), 1);
                RamPercent = totalPhys > 0 ? Math.Round(used * 100.0 / totalPhys, 0) : 0;
            }

            // Disk read speed (PhysicalDisk "_Total", Disk Read Bytes/sec)
            try
            {
                if (_diskReadCounter is not null)
                {
                    var kbps = Math.Max(0, _diskReadCounter.NextValue()) / 1024.0;
                    DiskReadSpeedText = FormatSpeed(kbps);
                }
            }
            catch { /* ignore */ }

            // Network (sum of active interfaces)
            SampleNetwork();

            // History for sparklines
            PushHistory(_cpuHistory, CpuPercent);
            var netTotal = NetDownKbps + NetUpKbps;
            PushHistory(_netHistory, netTotal);
            CpuSparkline = _cpuHistory.ToArray();
            NetSparkline = _netHistory.ToArray();

            // Top processes (disabled - commented out in View)
            // if (_settings.ShowTopProcesses)
            //     RefreshTopProcesses();

            // High CPU message (debounce)
            if (CpuPercent >= _settings.HighCpuThreshold)
            {
                if (!_highCpuSent)
                {
                    _highCpuSent = true;
                    WeakReferenceMessenger.Default.Send(new HighCpuMessage(CpuPercent));
                }
            }
            else
            {
                _highCpuSent = false;
            }

            StatusText = "";
        }
        catch (Exception ex)
        {
            StatusText = "Lỗi lấy số liệu";
            Debug.WriteLine($"[SysMonitor] {ex.Message}");
        }
    }

    private void SampleNetwork()
    {
        long recv = 0, sent = 0;
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var stats = ni.GetIPv4Statistics();
                recv += stats.BytesReceived;
                sent += stats.BytesSent;
            }
        }
        catch { return; }

        var now = DateTime.UtcNow;
        if (_prevNetSampleUtc != DateTime.MinValue)
        {
            var dt = (now - _prevNetSampleUtc).TotalSeconds;
            if (dt > 0.2)
            {
                var down = Math.Max(0, (recv - _prevBytesReceived) / dt / 1024.0);
                var up = Math.Max(0, (sent - _prevBytesSent) / dt / 1024.0);
                NetDownKbps = down;
                NetUpKbps = up;
                NetDownText = FormatSpeed(down);
                NetUpText = FormatSpeed(up);
            }
        }

        _prevBytesReceived = recv;
        _prevBytesSent = sent;
        _prevNetSampleUtc = now;
    }

    private static string FormatSpeed(double kbps)
    {
        if (kbps >= 1024)
            return $"{kbps / 1024:0.0} MB/s";
        return $"{kbps:0} KB/s";
    }

    private static void PushHistory(Queue<double> q, double value)
    {
        if (q.Count >= 60) q.Dequeue();
        q.Enqueue(value);
    }

    private void RefreshTopProcesses()
    {
        try
        {
            var count = Math.Clamp(_settings.TopProcessCount, 3, 8);
            var list = Process.GetProcesses()
                .Where(p =>
                {
                    try { return !string.IsNullOrEmpty(p.ProcessName); }
                    catch { return false; }
                })
                .Select(p =>
                {
                    try
                    {
                        return new ProcessInfoItem
                        {
                            Name = p.ProcessName,
                            // WorkingSet is cheap; CPU% per process needs more work — show memory ranking.
                            MemoryMb = p.WorkingSet64 / (1024.0 * 1024)
                        };
                    }
                    catch
                    {
                        return null;
                    }
                })
                .Where(x => x is not null)
                .OrderByDescending(x => x!.MemoryMb)
                .Take(count)
                .ToList()!;

            // Update collection in place to reduce UI churn
            while (TopProcesses.Count > list.Count)
                TopProcesses.RemoveAt(TopProcesses.Count - 1);

            for (int i = 0; i < list.Count; i++)
            {
                if (i < TopProcesses.Count)
                {
                    // Replace if different
                    if (TopProcesses[i].Name != list[i]!.Name ||
                        Math.Abs(TopProcesses[i].MemoryMb - list[i]!.MemoryMb) > 1)
                        TopProcesses[i] = list[i]!;
                }
                else
                {
                    TopProcesses.Add(list[i]!);
                }
            }
        }
        catch { /* ignore */ }
    }

    // ── P/Invoke memory ──────────────────────────────────────────────────

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;

        public MEMORYSTATUSEX()
        {
            dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

    private static bool TryGetMemory(out ulong totalPhys, out ulong availPhys)
    {
        totalPhys = 0;
        availPhys = 0;
        try
        {
            var st = new MEMORYSTATUSEX();
            if (GlobalMemoryStatusEx(st))
            {
                totalPhys = st.ullTotalPhys;
                availPhys = st.ullAvailPhys;
                return true;
            }
        }
        catch { }
        return false;
    }
}
