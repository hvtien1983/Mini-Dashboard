using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Notes;

public sealed class NotesDefinition : IWidgetDefinition
{
    public string Key => "notes";
    public string DisplayName => "Ghi chú";
    public string Icon => "📝";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;
    public double DesignWidth => 280;
    public double DesignHeight => 360;

    public const string Text = "text";   // bản cũ lưu là "Text", tên không phân biệt hoa thường nên đọc được luôn
    public const string FontSize = "fontsize";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(FontSize, "Cỡ chữ", 13, min: 10, max: 28),
        WidgetInput.Text(Text, "Nội dung").AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new NotesViewModel(instance);
}