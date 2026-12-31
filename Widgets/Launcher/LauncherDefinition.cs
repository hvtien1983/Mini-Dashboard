using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Launcher;

public sealed class LauncherDefinition : IWidgetDefinition
{
    public string Key => "launcher";
    public string DisplayName => "Mở nhanh";
    public string Icon => "🚀";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;
    public double MinDesktopWidth => 220;
    public double MinDesktopHeight => 180;

    public const string IconSize = "iconsize";
    public const string ShowLabels = "showlabels";
    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(IconSize, "Cỡ biểu tượng", 32, min: 24, max: 64, step: 4),
        WidgetInput.YesNo(ShowLabels, "Hiện tên", true)
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new LauncherViewModel(instance, services.GetRequiredService<ILauncherStore>(),
            services.GetRequiredService<ILauncherRunner>(), services.GetRequiredService<ILauncherShell>());
}
