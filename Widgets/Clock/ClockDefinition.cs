using System.Text.Json.Nodes;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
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

    public const string Face = "face";
    public const string TimeType = "timetype";
    public const string TimeFormat = "timeformat";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.List(Face, "Mặt đồng hồ", [new("digital", "Số"), new("analog", "Kim")]),
        WidgetInput.List(TimeType, "Kiểu giờ", [new("12", "12 giờ"), new("24", "24 giờ")], defaultValue: "24"),
        WidgetInput.List(TimeFormat, "Định dạng", ["hh:mm", "hh:mm:ss"], defaultValue: "hh:mm:ss",
            hint: "Mặt kim: hh:mm sẽ ẩn kim giây."),
    ];

    // Bản cũ lưu ba cờ bật/tắt
    public void MigrateSettings(JsonObject values)
    {
        Move("UseAnalog", Face, "analog", "digital");
        Move("Use24Hour", TimeType, "24", "12");
        Move("ShowSeconds", TimeFormat, "hh:mm:ss", "hh:mm");

        void Move(string oldName, string name, string whenTrue, string whenFalse)
        {
            if (values[oldName] is JsonValue old && old.TryGetValue<bool>(out var on))
                values[name] ??= on ? whenTrue : whenFalse;
            values.Remove(oldName);
        }
    }

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new ClockViewModel(instance);
}