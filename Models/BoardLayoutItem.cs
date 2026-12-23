namespace MiniDashboard.Models;

public record BoardLayoutItem(Guid Id, string WidgetKey, double CardHeight, int ColumnSpan, bool IsOnDesktop = false, double DesktopLeft = 0, double DesktopTop = 0, double DesktopWidth = 0, double DesktopHeight = 0);
