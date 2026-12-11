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
}