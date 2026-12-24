using MiniDashboard.Core;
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

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new NotesViewModel(instance);
}