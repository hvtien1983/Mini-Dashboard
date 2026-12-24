using System.Text.Json.Nodes;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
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
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 240;

    public const string City = "city";
    public const string RefreshMinutes = "refreshminutes";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.List(City, "Tỉnh/thành",
            [.. WeatherCities.All.Select(c => (WidgetOption)c.Name)], defaultValue: "Hà Nội"),
        WidgetInput.Number(RefreshMinutes, "Làm mới mỗi", 15, min: 5, max: 120, step: 5, unit: "phút"),
    ];

    // Bản cũ lưu tên kèm toạ độ; tên có thể thuộc danh sách trước sáp nhập
    public void MigrateSettings(JsonObject values)
    {
        if (values["LocationName"] is JsonValue old && old.TryGetValue<string>(out var name))
            values[City] ??= WeatherCities.Resolve(name, Read("Latitude", 21.0285), Read("Longitude", 105.8542)).Name;
        foreach (var key in new[] { "LocationName", "Latitude", "Longitude", "LastFetchedUtc" })
            values.Remove(key);

        double Read(string key, double fallback)
            => values[key] is JsonValue v && v.TryGetValue<double>(out var d) ? d : fallback;
    }

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new WeatherViewModel(instance);
}
