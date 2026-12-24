using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.SysMonitor;

public sealed class SysMonitorDefinition : IWidgetDefinition
{
    public string Key => "sysmon";
    public string DisplayName => "Hệ thống";
    public string Icon => "📊";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;

    // Chỉ là kích thước dự phòng; widget FillPane không dùng khung thiết kế này.
    public double DesignWidth => 280;
    public double DesignHeight => 420;
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 240;

    public const string ShowTopProcesses = "showtopprocesses";
    public const string TopProcessCount = "topprocesscount";
    public const string HighCpuThreshold = "highcputhreshold";

    // Ẩn hết vì chưa có gì để người dùng thấy: danh sách tiến trình đang tắt trong View,
    // HighCpuMessage chưa có nơi nhận. Bật lại phần nào thì bỏ AsHidden() ở phần đó.
    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.YesNo(ShowTopProcesses, "Hiện tiến trình tốn RAM", true).AsHidden(),
        WidgetInput.Number(TopProcessCount, "Số tiến trình", 3, min: 3, max: 8).AsHidden(),
        WidgetInput.Number(HighCpuThreshold, "Ngưỡng báo CPU cao", 80, min: 10, max: 100, unit: "%").AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new SysMonitorViewModel(instance, services);
}
