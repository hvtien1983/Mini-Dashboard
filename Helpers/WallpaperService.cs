using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MiniDashboard.Helpers;

internal record struct WallpaperScreen(int Left, int Top, int Right, int Bottom, BitmapSource Image);

// Một nơi duy nhất đọc và làm mờ hình nền cho mọi widget
internal static class WallpaperService
{
    public const double Scale = 0.5;
    private static int _blur = 3;
    public static int BlurRadius
    {
        get => _blur;
        set
        {
            if (_blur == value) return;
            _blur = value;
            _signature = "";              // buộc làm mờ lại
            if (_users > 0) Refresh();
        }
    }
    
    private const double FillAnchorY = 0.5;

    private static readonly DispatcherTimer Timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private static string _signature = "";
    private static int _users;

    public static IReadOnlyList<WallpaperScreen> Screens { get; private set; } = [];
    public static event Action? Changed; // có ảnh mới
    public static event Action? Polled;  // mỗi 2 giây

    static WallpaperService() => Timer.Tick += (_, _) => { Refresh(); Polled?.Invoke(); };

    public static void Start()
    {
        if (_users++ > 0) return;
        Refresh();
        Timer.Start();
    }

    public static void Stop()
    {
        if (--_users > 0) return;
        Timer.Stop();
        Screens = [];
        _signature = "";
    }

    private static long Stamp(string path) =>
        File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0;

    private static void Refresh()
    {
        try
        {
            var type = Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"))!;
            var api = (IDesktopWallpaper)Activator.CreateInstance(type)!;

            var monitors = new List<(string Path, RECT Rect)>();
            for (uint i = 0; i < api.GetMonitorDevicePathCount(); i++)
            {
                var id = api.GetMonitorDevicePathAt(i);
                try
                {
                    var rect = api.GetMonitorRECT(id);
                    monitors.Add((api.GetWallpaper(id), rect));
                }
                catch (COMException) { } // màn hình đã rút
            }
            if (monitors.Count == 0) return;

            int position = api.GetPosition();
            uint c = api.GetBackgroundColor();
            var transcoded = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Windows\Themes\TranscodedWallpaper");

            var signature = $"{position}|{c}|{Stamp(transcoded)}|" + string.Join(";", monitors.Select(m =>
                $"{m.Path},{Stamp(m.Path)},{m.Rect.Left},{m.Rect.Top},{m.Rect.Right},{m.Rect.Bottom}"));
            if (signature == _signature) return;

            var all = new Rect(
                new Point(monitors.Min(m => m.Rect.Left), monitors.Min(m => m.Rect.Top)),
                new Point(monitors.Max(m => m.Rect.Right), monitors.Max(m => m.Rect.Bottom)));
            var back = Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16));

            var fresh = monitors.Select(m => new WallpaperScreen(
                m.Rect.Left, m.Rect.Top, m.Rect.Right, m.Rect.Bottom,
                Render(m.Path, position, back, m.Rect, all))).ToList();

            Screens = fresh;
            _signature = signature;
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            // giữ ảnh cũ, lần sau thử lại
            System.Diagnostics.Debug.WriteLine($"Wallpaper: {ex.Message}");
        }
    }

    private static BitmapSource Render(string path, int position, Color back, RECT mon, Rect all)
    {
        double mw = mon.Right - mon.Left, mh = mon.Bottom - mon.Top;
        int w = (int)(mw * Scale), h = (int)(mh * Scale);

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(back), null, new Rect(0, 0, w, h));
            if (File.Exists(path))
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                img.UriSource = new Uri(path);
                img.EndInit();
                double iw = img.PixelWidth, ih = img.PixelHeight;

                void Draw(double x, double y, double dw, double dh) =>
                    dc.DrawImage(img, new Rect(x * Scale, y * Scale, dw * Scale, dh * Scale));

                switch (position)
                {
                    case 0: Draw((mw - iw) / 2, (mh - ih) / 2, iw, ih); break;   // Center
                    case 1:                                                      // Tile
                        for (double y = 0; y < mh; y += ih)
                            for (double x = 0; x < mw; x += iw) Draw(x, y, iw, ih);
                        break;
                    case 2: Draw(0, 0, mw, mh); break;                           // Stretch
                    case 5:                                                      // Span
                        double s5 = Math.Max(all.Width / iw, all.Height / ih);
                        Draw(all.Left + (all.Width - iw * s5) / 2 - mon.Left,
                             all.Top + (all.Height - ih * s5) / 2 - mon.Top, iw * s5, ih * s5);
                        break;
                    default:                                                     // Fit, Fill
                        double s = position == 3 ? Math.Min(mw / iw, mh / ih) : Math.Max(mw / iw, mh / ih);
                        double anchorY = position == 3 ? 0.5 : FillAnchorY;
                        Draw((mw - iw * s) / 2, (mh - ih * s) * anchorY, iw * s, ih * s);
                        break;
                }
            }
        }

        var target = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);

        int stride = w * 4;
        var a = new byte[stride * h];
        var b = new byte[stride * h];
        target.CopyPixels(a, stride, 0);
        for (int pass = 0; pass < 3; pass++)
        {
            Blur(a, b, h, w, stride, 4);
            Blur(b, a, w, h, 4, stride);
        }

        var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, a, stride);
        result.Freeze();
        return result;
    }

    private static void Blur(byte[] src, byte[] dst, int lines, int length, int lineStep, int pixelStep)
    {
        for (int line = 0; line < lines; line++)
        for (int ch = 0; ch < 4; ch++)
        {
            int start = line * lineStep + ch, sum = 0;
            int At(int i) => src[start + Math.Clamp(i, 0, length - 1) * pixelStep];

            for (int i = -BlurRadius; i <= BlurRadius; i++) sum += At(i);
            for (int i = 0; i < length; i++)
            {
                dst[start + i * pixelStep] = (byte)(sum / (2 * BlurRadius + 1));
                sum += At(i + BlurRadius + 1) - At(i - BlurRadius);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.LPWStr)] string path);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string id);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
        uint GetMonitorDevicePathCount();
        RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string id);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
    }
}