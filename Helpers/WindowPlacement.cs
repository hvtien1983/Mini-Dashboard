using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MiniDashboard.Helpers;

public static class WindowPlacement
{
    private const int MONITOR_DEFAULTTONEAREST = 2;

    /// <summary>Đặt child nằm bên phải owner; không đủ chỗ thì bên trái; vẫn không đủ thì sát mép phải màn hình.</summary>
    public static void PlaceBeside(Window child, Window owner, double gap = 8)
    {
        Rect work = GetWorkAreaDip(owner);

        double cw = child.Width;
        double ch = Math.Min(child.Height, work.Height);
        child.Height = ch;

        Rect o = owner.WindowState == WindowState.Maximized
            ? work
            : new Rect(owner.Left, owner.Top, owner.ActualWidth, owner.ActualHeight);

        double left = o.Right + gap;
        if (left + cw > work.Right) left = o.Left - cw - gap;
        if (left < work.Left) left = Math.Max(work.Left, work.Right - cw);

        double top = Math.Clamp(o.Top, work.Top, Math.Max(work.Top, work.Bottom - ch));

        child.WindowStartupLocation = WindowStartupLocation.Manual;
        child.Left = left;
        child.Top = top;
    }

    /// <summary>Dành cho cửa sổ tự co theo nội dung: gọi khi đã Loaded, lúc chiều cao thật đã biết.</summary>
    public static void KeepOnScreen(Window child, Window owner)
    {
        Rect work = GetWorkAreaDip(owner);
        child.MaxHeight = work.Height;
        double height = Math.Min(child.ActualHeight, work.Height);
        child.Top = Math.Clamp(child.Top, work.Top, work.Bottom - height);
    }

    private static Rect GetWorkAreaDip(Window owner)
    {
        var hwnd = new WindowInteropHelper(owner).Handle;
        if (hwnd != IntPtr.Zero)
        {
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            {
                var source = PresentationSource.FromVisual(owner);
                var m = source?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
                var tl = m.Transform(new Point(info.rcWork.left, info.rcWork.top));
                var br = m.Transform(new Point(info.rcWork.right, info.rcWork.bottom));
                return new Rect(tl, br);
            }
        }
        return SystemParameters.WorkArea;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left; public int top; public int right; public int bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}
