using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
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
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 200;

    public const string FishCount = "fishcount";
    public const string SwimSpeed = "swimspeed";
    public const string PondColor = "pondcolor";
    public const string Mood = "moodhappiness";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(FishCount, "Số cá", 3, min: 1, max: 3, unit: "con"),
        WidgetInput.Number(SwimSpeed, "Tốc độ bơi", 38, min: 10, max: 100),
        WidgetInput.Color(PondColor, "Màu nước", "#0E2431", hint: "Màu tối giúp cá nổi rõ hơn."),
        WidgetInput.Number(Mood, "Vui vẻ", 80, min: 0, max: 100).AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new KoiPondViewModel(instance);
}