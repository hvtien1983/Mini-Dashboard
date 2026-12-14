using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.KoiPond;

public sealed class KoiPondDefinition : IWidgetDefinition
{
    public string Key => "koipond";
    public string DisplayName => "Hồ cá koi";
    public string Icon => "🐟";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;
    public double DesignWidth => 320;
    public double DesignHeight => 250;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new KoiPondViewModel(instance);
}