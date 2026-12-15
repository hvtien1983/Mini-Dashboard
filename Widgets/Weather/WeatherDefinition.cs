using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Weather;

public sealed class WeatherDefinition : IWidgetDefinition
{
    public string Key => "weather";
    public string DisplayName => "Thời tiết";
    public string Icon => "🌤️";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => true;

    public double DesignWidth => 280;
    public double DesignHeight => 360;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new WeatherViewModel(instance);
}
