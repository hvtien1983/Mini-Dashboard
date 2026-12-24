using System.ComponentModel.DataAnnotations.Schema;
using MiniDashboard.Core.Settings;

namespace MiniDashboard.Models;

public class WidgetInstance : EntityBase
{
    public Guid PageId { get; set; }
    public DashboardPage? Page { get; set; }
    public string WidgetKey { get; set; } = "";
    public int SortOrder { get; set; }
    public WidgetSize Size { get; set; } = WidgetSize.Normal;
    public string SettingsJson { get; set; } = "{}";

    /// <summary>Input do definition đăng ký; WidgetRegistry gán trước khi tạo ViewModel, không lưu DB.</summary>
    [NotMapped] public IReadOnlyList<WidgetInput> Inputs { get; set; } = [];
}