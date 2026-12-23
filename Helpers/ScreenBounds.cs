using System.Runtime.InteropServices;
using System.Windows;

namespace MiniDashboard.Helpers;

public static class ScreenBounds
{
    public static bool IsVisible(Rect rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return false;
        var center = new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
        return MonitorFromPoint(center) != IntPtr.Zero;
    }

    public static Rect PrimaryWorkArea()
    {
        var rc = new RECT();
        SystemParametersInfo(SPI_GETWORKAREA, 0, ref rc, 0);
        return new Rect(rc.Left, rc.Top, rc.Right - rc.Left, rc.Bottom - rc.Top);
    }

    public static void CenterOnPrimary(Window w)
    {
        var area = PrimaryWorkArea();
        w.Left = area.Left + (area.Width - w.Width) / 2;
        w.Top = area.Top + (area.Height - w.Height) / 2;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    private static IntPtr MonitorFromPoint(Point p)
    {
        var pt = new POINT { X = (int)p.X, Y = (int)p.Y };
        return MonitorFromPoint(pt, 2); // MONITOR_DEFAULTTONEAREST
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

    private const uint SPI_GETWORKAREA = 48;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
}
