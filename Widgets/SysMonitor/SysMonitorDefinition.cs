using MiniDashboard.Core;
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

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new SysMonitorViewModel(instance, services);
}
