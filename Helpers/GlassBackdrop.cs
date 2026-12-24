using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using MiniDashboard.Core;
using MiniDashboard.Services;
namespace MiniDashboard.Helpers;
using System.Windows.Documents;

public sealed class GlassBackdrop
{
    private const double K = 0.5;           // thu nhỏ ảnh để làm mờ nhanh
    private const int BlurRadius = 3;        // tăng = mờ hơn
    private const double FillAnchorY = 0.5;  // nếu kiểu Fill bị lệch dọc, thử 0.333
    private string _signature = "";
    private const string OffKey = "desktop.glassOff";

    private static IAppSettingsStore? Store =>
        App.Services?.GetService(typeof(IAppSettingsStore)) as IAppSettingsStore;
    
    private readonly Window _window;
    private readonly Guid _id;
    private readonly Grid _layers = new() { Visibility = Visibility.Collapsed };
    private readonly ImageBrush _brush = new() { ViewboxUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill };
    private readonly List<(RECT Rect, BitmapSource Image)> _monitors = new();
    private readonly DispatcherTimer _reload = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private readonly MenuItem _menuItem = new() { Header = "Liquid Glass", IsCheckable = true };
    private static readonly Dictionary<string, BitmapSource> Cache = new();
    private Border? _surface; 
    private const double Frame = 18;          // bề rộng viền kính
    private const double PanelOpacity = 0.4; // độ đậm tấm nền nội dung
    private readonly DispatcherTimer _themeWatch = new() { Interval = TimeSpan.FromSeconds(2) };
    private Color _accentSource;
    private readonly Border _panel = new();
    private Thickness _normalMargin;
    private readonly GlassLens _lens = new();
    private FrameworkElement _root = null!;
    public static void Attach(Window window, Guid id) => _ = new GlassBackdrop(window, id);

    private GlassBackdrop(Window window, Guid id)
    {
        _window = window;
        _id = id;
        BuildVisuals();

        _reload.Tick += (_, _) => { _reload.Stop(); Load(); };
        window.LocationChanged += (_, _) => Update();
        window.SizeChanged += (_, _) => Update();
        window.DpiChanged += (_, _) => Update();
        window.SourceInitialized += (_, _) => SetEnabled(!ReadIds().Contains(_id));

        SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        window.Closed += (_, _) =>
        {
            _reload.Stop();
            SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        };
        _themeWatch.Tick += (_, _) =>
        {
            if (ThemeAccent() != _accentSource) ApplyPalette();
            try { if (ReadDesktop().Signature != _signature) Load(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Glass: {ex.Message}"); }
        };
        window.Closed += (_, _) => _themeWatch.Stop();
    }

    private void BuildVisuals()
    {
        var root = (FrameworkElement)_window.Content;
        _root = root;
        _normalMargin = (_surface ?? _root).Margin;
        _surface = root as Border ?? (root as Panel)?.Children.OfType<Border>().FirstOrDefault();

        var menu = _window.ContextMenu ?? root.ContextMenu;
        if (menu is null) _window.ContextMenu = menu = new ContextMenu();
        menu.Items.Insert(0, _menuItem);
        _menuItem.Click += (_, _) =>
        {
            SetEnabled(_menuItem.IsChecked);
            SaveState(_menuItem.IsChecked);
        };

        var corner = new CornerRadius(GlassLens.OuterRadius);
        var tint = new Border { CornerRadius = corner, Opacity = 0.08 };
        tint.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        _panel.Margin = new Thickness(Frame);
        _panel.CornerRadius = new CornerRadius(10);
        _panel.Opacity = PanelOpacity;
        _panel.Background = new SolidColorBrush(Color.FromRgb(12, 14, 24));
        //_panel.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");

        var rim = new Border
        {
            CornerRadius = corner,
            BorderThickness = new Thickness(1),
            BorderBrush = new LinearGradientBrush(
                Color.FromArgb(150, 255, 255, 255), Color.FromArgb(30, 255, 255, 255), 45),
            Background = new LinearGradientBrush(
                Color.FromArgb(45, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90)
        };

        _layers.Children.Add(new Border { CornerRadius = corner, Background = _brush });
        _layers.Children.Add(tint);
        _layers.Children.Add(_panel);
        _layers.Children.Add(rim);

        _window.Content = null;
        var grid = new Grid();
        grid.Children.Add(_layers);
        grid.Children.Add(root);
        _window.Content = grid;
    }

    private void SetEnabled(bool on)
    {
        _menuItem.IsChecked = on;
        if (on) { Load(); return; }
        ShowGlass(false);
    }

    private static readonly string[] PaletteKeys =
        { "TextBrush", "MutedBrush", "BorderBrush", "AccentBrush", "SurfaceBrush", "BgBrush", "SolidBgBrush" };

    private void ShowGlass(bool on)
    {
        _layers.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        FrameworkElement body = (FrameworkElement?)_surface ?? _root;
        body.Margin = on ? new Thickness(Frame) : _normalMargin;

        if (on)
        {
            ApplyPalette();
            if (_surface is not null) _surface.Background = Brushes.Transparent;
            _themeWatch.Start();
        }
        else
        {
            _themeWatch.Stop();
            foreach (var key in PaletteKeys) _root.Resources.Remove(key);
            _root.ClearValue(TextElement.ForegroundProperty);
            _surface?.SetResourceReference(Border.BackgroundProperty, "BgBrush");
        }
    }

    private static Color ThemeAccent() =>
        (Application.Current.TryFindResource("AccentBrush") as SolidColorBrush)?.Color ?? Colors.DeepSkyBlue;

    private void ApplyPalette()
    {
        _accentSource = ThemeAccent();
        var accent = _accentSource;

        // làm sáng màu nhấn nếu quá tối so với nền kính
        while (0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B < 155)
            accent = Color.FromRgb(
                (byte)(accent.R + (255 - accent.R) * 0.15),
                (byte)(accent.G + (255 - accent.G) * 0.15),
                (byte)(accent.B + (255 - accent.B) * 0.15));

        void Set(string key, Color color) => _root.Resources[key] = new SolidColorBrush(color);

        Set("TextBrush", Colors.White);
        Set("MutedBrush", Color.FromArgb(190, 255, 255, 255));
        Set("BorderBrush", Color.FromArgb(60, 255, 255, 255));
        Set("AccentBrush", accent);
        Set("SurfaceBrush", Colors.Transparent);
        Set("BgBrush", Color.FromArgb(30, 255, 255, 255));
        Set("SolidBgBrush", Color.FromRgb(28, 30, 42));
        TextElement.SetForeground(_root, Brushes.White);
    }

    private static long Stamp(string path) =>
        File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0;

    private static (List<(string Path, RECT Rect)> Monitors, int Position, uint Color, string Signature) ReadDesktop()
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

        int position = api.GetPosition();
        uint color = api.GetBackgroundColor();

        var transcoded = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Windows\Themes\TranscodedWallpaper");

        var signature = $"{position}|{color}|{Stamp(transcoded)}|" + string.Join(";", monitors.Select(m =>
            $"{m.Path},{Stamp(m.Path)},{m.Rect.Left},{m.Rect.Top},{m.Rect.Right},{m.Rect.Bottom}"));

        return (monitors, position, color, signature);
    }

    private void Load()
    {
        if (!_menuItem.IsChecked) return;
        try
        {
            var desk = ReadDesktop();
            if (desk.Monitors.Count == 0) return;

            var all = new Rect(
                new Point(desk.Monitors.Min(m => m.Rect.Left), desk.Monitors.Min(m => m.Rect.Top)),
                new Point(desk.Monitors.Max(m => m.Rect.Right), desk.Monitors.Max(m => m.Rect.Bottom)));
            uint c = desk.Color;
            var back = Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16));

            // dựng xong hết mới thay, lỗi giữa chừng thì vẫn giữ ảnh cũ
            var fresh = new List<(RECT Rect, BitmapSource Image)>();
            foreach (var m in desk.Monitors)
            {
                var key = $"{m.Path}|{Stamp(m.Path)}|{desk.Position}|{c}|" +
                        $"{m.Rect.Left},{m.Rect.Top},{m.Rect.Right},{m.Rect.Bottom}|{all}";
                if (!Cache.TryGetValue(key, out var image))
                {
                    if (Cache.Count > 8) Cache.Clear();
                    Cache[key] = image = Render(m.Path, desk.Position, back, m.Rect, all);
                }
                fresh.Add((m.Rect, image));
            }

            _monitors.Clear();
            _monitors.AddRange(fresh);
            _signature = desk.Signature;
            ShowGlass(true);
            Update();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Glass: {ex}");
            if (_monitors.Count == 0) ShowGlass(false);
        }
    }

    // private void Load()
    // {
    //     if (!_menuItem.IsChecked) return;
    //     _monitors.Clear();
    //     try
    //     {
    //         var type = Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"))!;
    //         var api = (IDesktopWallpaper)Activator.CreateInstance(type)!;

    //         var found = new List<(string Id, RECT Rect)>();
    //         for (uint i = 0; i < api.GetMonitorDevicePathCount(); i++)
    //         {
    //             var id = api.GetMonitorDevicePathAt(i);
    //             try { found.Add((id, api.GetMonitorRECT(id))); }
    //             catch (COMException) { } // màn hình đã rút
    //         }
    //         if (found.Count == 0) { ShowGlass(false); return; }

    //         var all = new Rect(
    //             new Point(found.Min(m => m.Rect.Left), found.Min(m => m.Rect.Top)),
    //             new Point(found.Max(m => m.Rect.Right), found.Max(m => m.Rect.Bottom)));

    //         uint c = api.GetBackgroundColor(); // 0x00BBGGRR
    //         var back = Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16));
    //         int position = api.GetPosition();

    //         foreach (var m in found)
    //         {
    //             var path = api.GetWallpaper(m.Id);
    //             var key = $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{position}|{c}|" +
    //                     $"{m.Rect.Left},{m.Rect.Top},{m.Rect.Right},{m.Rect.Bottom}|{all}";
    //             if (!Cache.TryGetValue(key, out var image))
    //             {
    //                 if (Cache.Count > 8) Cache.Clear();
    //                 Cache[key] = image = Render(path, position, back, m.Rect, all);
    //             }
    //             _monitors.Add((m.Rect, image));
    //         }
    //         ShowGlass(true);
    //         Update();
    //     }
    //     catch (Exception ex)
    //     {
    //         MessageBox.Show(ex.ToString(), "Lỗi kính mờ");
    //         System.Diagnostics.Debug.WriteLine($"Glass: {ex}");
    //         ShowGlass(false);
    //     }
    // }

    private static BitmapSource Render(string path, int position, Color back, RECT mon, Rect all)
    {
        double mw = mon.Right - mon.Left, mh = mon.Bottom - mon.Top;
        int w = (int)(mw * K), h = (int)(mh * K);

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(back), null, new Rect(0, 0, w, h));
            if (File.Exists(path))
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.UriSource = new Uri(path);
                img.EndInit();
                double iw = img.PixelWidth, ih = img.PixelHeight;

                void Draw(double x, double y, double dw, double dh) =>
                    dc.DrawImage(img, new Rect(x * K, y * K, dw * K, dh * K));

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
            Blur(a, b, h, w, stride, 4);   // ngang
            Blur(b, a, w, h, 4, stride);   // dọc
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

    private void Update()
    {
        if (_layers.Visibility != Visibility.Visible || _monitors.Count == 0) return;
        var hwnd = new WindowInteropHelper(_window).Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r)) return;

        long Overlap(RECT m) =>
            (long)Math.Max(0, Math.Min(r.Right, m.Right) - Math.Max(r.Left, m.Left)) *
            Math.Max(0, Math.Min(r.Bottom, m.Bottom) - Math.Max(r.Top, m.Top));

        var best = _monitors.MaxBy(m => Overlap(m.Rect));
        
        int w = r.Right - r.Left, h = r.Bottom - r.Top;
        if (w <= 0 || h <= 0) return;

        _brush.ViewboxUnits = BrushMappingMode.RelativeToBoundingBox;
        _brush.Viewbox = new Rect(0, 0, 1, 1);
        _brush.ImageSource = _lens.Render(best.Image, r.Left - best.Rect.Left, r.Top - best.Rect.Top,
            w, h, VisualTreeHelper.GetDpi(_window).DpiScaleX, K);
    }

    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.Desktop) QueueReload();
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => QueueReload();

    private void QueueReload() => _window.Dispatcher.BeginInvoke(() => { _reload.Stop(); _reload.Start(); });

    private static HashSet<Guid> ReadIds() =>
        (Store?.Get(OffKey) ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .ToHashSet();

    private void SaveState(bool on)
    {
        var ids = ReadIds();
        if (on) ids.Remove(_id); else ids.Add(_id);
        Store?.Set(OffKey, string.Join(',', ids));
    }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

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