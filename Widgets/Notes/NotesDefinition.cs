using Microsoft.Extensions.DependencyInjection;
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

    public const string LegacyText = "text";   // bản cũ lưu nội dung trong thẻ; nay ở NotesStore, chỉ còn đọc để chuyển sang
    public const string FontSize = "fontsize";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(FontSize, "Cỡ chữ", 13, min: 10, max: 28),
        WidgetInput.Text(LegacyText, "Nội dung bản cũ").AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new NotesViewModel(instance, services.GetRequiredService<INotesStore>());
}