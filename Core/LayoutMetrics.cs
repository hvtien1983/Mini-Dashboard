namespace MiniDashboard.Core;

public static class LayoutMetrics
{
    public static (double MinWidth, double MinHeight) MinSize(DisplayOrientation orientation) =>
        orientation == DisplayOrientation.Landscape ? (480, 300) : (320, 420);
}
