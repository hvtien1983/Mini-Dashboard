using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Clock;

public sealed class ClockDefinition : IWidgetDefinition
{
    public string Key => "clock";
    public string DisplayName => "Đồng hồ";
    public string Icon => "🕒";
    public WidgetSize DefaultSize => WidgetSize.Compact;
    public bool AllowMultiple => true;

    public double DesignWidth => 200;
    public double DesignHeight => 80;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new ClockViewModel(instance);
}