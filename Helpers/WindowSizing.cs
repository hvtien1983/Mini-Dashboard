using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace MiniDashboard.Helpers;

public static class WindowSizing
{
    /// <summary>
    /// Đưa cửa sổ về MinWidth x MinHeight hiện tại và kéo vào vùng làm việc của màn hình.
    /// Chạy sau khi binding đã cập nhật MinWidth/MinHeight của hướng mới.
    /// </summary>
    public static void ResetToMinSize(Window w)
        => w.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Apply(w)));

    private static void Apply(Window w)
    {
        if (w.WindowState != WindowState.Normal) w.WindowState = WindowState.Normal;
        w.Width = w.MinWidth;
        w.Height = w.MinHeight;
        KeepInWorkArea(w);
    }

    public static void KeepInWorkArea(Window w)
    {
        var hwnd = new WindowInteropHelper(w).Handle;
        if (hwnd == IntPtr.Zero) return;

        var monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info)) return;

        var dpi = VisualTreeHelper.GetDpi(w);
        double left = info.rcWork.Left / dpi.DpiScaleX;
        double top = info.rcWork.Top / dpi.DpiScaleY;
        double right = info.rcWork.Right / dpi.DpiScaleX;
        double bottom = info.rcWork.Bottom / dpi.DpiScaleY;

        double width = Math.Min(w.Width, right - left);
        double height = Math.Min(w.Height, bottom - top);
        w.Width = width;
        w.Height = height;
        w.Left = Math.Clamp(w.Left, left, right - width);
        w.Top = Math.Clamp(w.Top, top, bottom - height);
    }

    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}