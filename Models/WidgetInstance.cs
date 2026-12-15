namespace MiniDashboard.Models;

public class WidgetInstance : EntityBase
{
    public Guid PageId { get; set; }
    public DashboardPage? Page { get; set; }
    public string WidgetKey { get; set; } = "";
    public int SortOrder { get; set; }
    public WidgetSize Size { get; set; } = WidgetSize.Normal;
    public string SettingsJson { get; set; } = "{}";
}