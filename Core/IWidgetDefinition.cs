using MiniDashboard.Models;

namespace MiniDashboard.Core;

public interface IWidgetDefinition
{
    string Key { get; }
    string DisplayName { get; }
    string Icon { get; }
    WidgetSize DefaultSize { get; }
    bool AllowMultiple { get; }
    WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance);

    /// <summary>Kích thước "thiết kế" của widget. Khung Pane scale widget theo tỉ lệ này.</summary>
    double DesignWidth => 300;
    double DesignHeight => 200;
}