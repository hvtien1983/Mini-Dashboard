using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using MiniDashboard.Core;
using MiniDashboard.Services;

namespace MiniDashboard.Helpers;

public sealed class GlassBackdrop
{
    private const string OffKey = "desktop.glassOff";
    private const string GlobalKey = "desktop.glass";

    private static readonly int[] BlurLevels = { 7, 5, 3, 2, 1 };
    private static readonly double[] TintLevels = { 0.24, 0.16, 0.08, 0.04, 0.0 };
    private static readonly double[] PanelLevels = { 0.25, 0.35, 0.45, 0.60, 0.75 };

    private static readonly string[] PaletteKeys =
        { "TextBrush", "MutedBrush", "BorderBrush", "AccentBrush", "SurfaceBrush", "BgBrush", "SolidBgBrush" };

    private static event Action? GlobalChanged;

    private static IAppSettingsStore? Store =>
        App.Services?.GetService(typeof(IAppSettingsStore)) as IAppSettingsStore;

    public static bool GlobalEnabled
    {
        get => Store?.Get(GlobalKey) != "0";
        set => Write(GlobalKey, value ? "1" : "0");
    }

    public static int Clarity
    {
        get => ReadInt("desktop.glassClarity", 3, 1, 5);
        set => Write("desktop.glassClarity", value.ToString());
    }

    public static int PanelLevel
    {
        get => ReadInt("desktop.glassPanel", 3, 1, 5);
        set => Write("desktop.glassPanel", value.ToString());
    }

    public static int Frame
    {
        get => ReadInt("desktop.glassFrame", 16, 10, 30);
        set => Write("desktop.glassFrame", value.ToString());
    }

    private static int ReadInt(string key, int fallback, int min, int max) =>
        int.TryParse(Store?.Get(key), out var v) ? Math.Clamp(v, min, max) : fallback;

    private static void Write(string key, string value)
    {
        Store?.Set(key, value);
        GlobalChanged?.Invoke();
    }

    private readonly Window _window;
    private readonly Guid _id;
    private readonly Grid _layers = new() { Visibility = Visibility.Collapsed };
    private readonly ImageBrush _brush = new() { Stretch = Stretch.Fill };
    private readonly Border _panel = new();
    private readonly Border _tint = new();
    private readonly GlassLens _lens = new();
    private readonly MenuItem _menuItem = new() { Header = "Liquid Glass", IsCheckable = true };

    private FrameworkElement _root = null!;
    private Border? _surface;
    private Thickness _normalMargin;
    private Color _accentSource;
    private bool _wanted;
    private bool _active;

    public static void Attach(Window window, Guid id) => _ = new GlassBackdrop(window, id);

    private GlassBackdrop(Window window, Guid id)
    {
        _window = window;
        _id = id;
        _wanted = !ReadOffIds().Contains(id);
        BuildVisuals();

        window.LocationChanged += (_, _) => Update();
        window.SizeChanged += (_, _) => Update();
        window.DpiChanged += (_, _) => Update();
        window.SourceInitialized += (_, _) => Refresh();
        GlobalChanged += Refresh;
        window.Closed += (_, _) =>
        {
            GlobalChanged -= Refresh;
            Deactivate();
        };
    }

    private void BuildVisuals()
    {
        _root = (FrameworkElement)_window.Content;
        _surface = _root as Border ?? (_root as Panel)?.Children.OfType<Border>().FirstOrDefault();
        _normalMargin = (_surface ?? _root).Margin;

        var menu = _window.ContextMenu ?? _root.ContextMenu;
        if (menu is null) _window.ContextMenu = menu = new ContextMenu();
        menu.Items.Insert(0, _menuItem);
        _menuItem.Click += (_, _) =>
        {
            _wanted = _menuItem.IsChecked;
            SaveState();
            Refresh();
        };

        var corner = new CornerRadius(GlassLens.OuterRadius);

        _tint.CornerRadius = corner;
        _tint.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");

        
        _panel.CornerRadius = new CornerRadius(12);
        _panel.Background = new SolidColorBrush(Color.FromRgb(12, 14, 24));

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
        _layers.Children.Add(_tint);
        _layers.Children.Add(_panel);
        _layers.Children.Add(rim);

        _window.Content = null;
        var grid = new Grid();
        grid.Children.Add(_layers);
        grid.Children.Add(_root);
        _window.Content = grid;
    }

    // Đồng bộ với công tắc chung và công tắc riêng của widget
    private void Refresh()
    {
        WallpaperService.BlurRadius = BlurLevels[Clarity - 1];
        _menuItem.IsChecked = _wanted;
        _menuItem.IsEnabled = GlobalEnabled;
        bool on = _wanted && GlobalEnabled;

        if (on && !_active)
        {
            _active = true;
            WallpaperService.Changed += Apply;
            WallpaperService.Polled += CheckAccent;
            WallpaperService.Start();
        }
        else if (!on) Deactivate();

        Apply();
    }

    private void Deactivate()
    {
        if (!_active) return;
        _active = false;
        WallpaperService.Changed -= Apply;
        WallpaperService.Polled -= CheckAccent;
        WallpaperService.Stop();
    }

    private void Apply()
    {
        _tint.Opacity = TintLevels[Clarity - 1];
        _panel.Opacity = PanelLevels[PanelLevel - 1];
        _panel.Margin = new Thickness(Frame);
        ShowGlass(_active && WallpaperService.Screens.Count > 0);
        Update();
    }

    private void ShowGlass(bool on)
    {
        _layers.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        FrameworkElement body = (FrameworkElement?)_surface ?? _root;
        body.Margin = on ? new Thickness(Frame) : _normalMargin;

        if (on)
        {
            ApplyPalette();
            if (_surface is not null) _surface.Background = Brushes.Transparent;
        }
        else
        {
            foreach (var key in PaletteKeys) _root.Resources.Remove(key);
            _root.ClearValue(TextElement.ForegroundProperty);
            _surface?.SetResourceReference(Border.BackgroundProperty, "BgBrush");
        }
    }

    private static Color ThemeAccent() =>
        (Application.Current.TryFindResource("AccentBrush") as SolidColorBrush)?.Color ?? Colors.DeepSkyBlue;

    private void CheckAccent()
    {
        if (_layers.Visibility == Visibility.Visible && ThemeAccent() != _accentSource) ApplyPalette();
    }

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

    private void Update()
    {
        var screens = WallpaperService.Screens;
        if (_layers.Visibility != Visibility.Visible || screens.Count == 0) return;
        var hwnd = new WindowInteropHelper(_window).Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r)) return;

        int w = r.Right - r.Left, h = r.Bottom - r.Top;
        if (w <= 0 || h <= 0) return;

        long Overlap(WallpaperScreen s) =>
            (long)Math.Max(0, Math.Min(r.Right, s.Right) - Math.Max(r.Left, s.Left)) *
            Math.Max(0, Math.Min(r.Bottom, s.Bottom) - Math.Max(r.Top, s.Top));

        var best = screens.MaxBy(Overlap);
        _brush.ImageSource = _lens.Render(best.Image, r.Left - best.Left, r.Top - best.Top,
            w, h, VisualTreeHelper.GetDpi(_window).DpiScaleX, WallpaperService.Scale);
    }

    private static HashSet<Guid> ReadOffIds() =>
        (Store?.Get(OffKey) ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .ToHashSet();

    private void SaveState()
    {
        var ids = ReadOffIds();
        if (_wanted) ids.Remove(_id); else ids.Add(_id);
        Store?.Set(OffKey, string.Join(',', ids));
    }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
}