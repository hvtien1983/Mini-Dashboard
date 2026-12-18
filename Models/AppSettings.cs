namespace MiniDashboard.Models;

public class AppSettings
{
    public string ThemeId { get; set; } = "indigo";
    public int BgOpacity { get; set; } = 100;
    public string LayoutMode { get; set; } = "pane"; // "pane" or "board"
    public string? BoardLayout { get; set; }
}
