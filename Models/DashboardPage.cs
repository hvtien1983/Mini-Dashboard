namespace MiniDashboard.Models;

public class DashboardPage : EntityBase
{
    public string Title { get; set; } = "";
    public string Icon { get; set; } = "";
    public int SortOrder { get; set; }
    public List<WidgetInstance> Widgets { get; set; } = new();
}