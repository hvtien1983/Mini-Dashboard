using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class MainWindow : Window
{
    private readonly WindowStateService _windowState = new();
    private readonly MainViewModel _viewModel;
    private readonly ITickService _tick;
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public MainWindow(MainViewModel viewModel, ITickService tick)
    {
        StartupTrace.Mark("MainWindow constructor begin");
        _viewModel = viewModel;
        _tick = tick;

        InitializeComponent();
        Loaded += (_, _) => StartupTrace.Mark("MainWindow Loaded");
        ContentRendered += OnFirstRender;
        DataContext = viewModel;
        MaximizeHook.Attach(this);

        ApplyOrientation(viewModel.Layout.Orientation, swapSize: false);
        viewModel.Layout.PropertyChanged += OnLayoutPropertyChanged;

        StateChanged += (_, _) => ApplyWindowStateVisuals();
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (WindowState == WindowState.Maximized && !Header.IsMouseOver)
                HideHeader();
        };

        RestoreState();

        IsVisibleChanged += (_, _) => UpdateActivity();
        StateChanged += (_, _) => UpdateActivity();
        StartupTrace.Mark("MainWindow constructor end");
    }

    private void OnLayoutPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LayoutViewModel.Orientation))
            ApplyOrientation(_viewModel.Layout.Orientation, swapSize: true);
    }

    /// <summary>Áp kích thước tối thiểu theo hướng; khi hướng đổi thì đổi chỗ Width ↔ Height.</summary>
    private void ApplyOrientation(DisplayOrientation orientation, bool swapSize)
    {
        var (minW, minH) = LayoutMetrics.MinSize(orientation);
        MinWidth = minW;
        MinHeight = minH;

        if (WindowState != WindowState.Normal) return;

        if (swapSize)
        {
            double w = Width, h = Height;
            Width = Math.Max(minW, h);
            Height = Math.Max(minH, w);
        }
        else
        {
            Width = Math.Max(Width, minW);
            Height = Math.Max(Height, minH);
        }
    }

    private void RestoreState()
    {
        var s = _windowState.Load();
        Topmost = s.Topmost;

        double vl = SystemParameters.VirtualScreenLeft;
        double vt = SystemParameters.VirtualScreenTop;
        double vr = vl + SystemParameters.VirtualScreenWidth;
        double vb = vt + SystemParameters.VirtualScreenHeight;

        bool onScreen =
            s.Width >= MinWidth && s.Height >= MinHeight &&
            s.Left + s.Width > vl + 60 && s.Left < vr - 60 &&
            s.Top >= vt - 10 && s.Top < vb - 40;

        if (!onScreen) return; // giữ CenterScreen mặc định trong XAML

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = s.Left;
        Top = s.Top;
        Width = s.Width;
        Height = s.Height;
    }

    private void SaveState()
    {
        var b = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        _windowState.Save(new WindowStateService.State(b.Left, b.Top, b.Width, b.Height, Topmost));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveState();
        base.OnClosing(e);
    }

    private void UpdateActivity()
    {
        bool active = IsVisible && WindowState != WindowState.Minimized;
        _tick.Paused = !active;
        _viewModel.SetWindowActive(active);
    }

    private void ApplyWindowStateVisuals()
    {
        bool max = WindowState == WindowState.Maximized;

        RootBorder.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12);
        RootBorder.BorderThickness = max ? new Thickness(0) : new Thickness(1);
        Header.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12, 12, 0, 0);

        MaximizeButton.Content = max ? "❐" : "☐";
        MaximizeButton.ToolTip = max ? "Khôi phục" : "Phóng to";

        HeaderRow.Height = max ? new GridLength(0) : new GridLength(36);
        _hideTimer.Stop();
        if (max)
        {
            HideHeader();
        }
        else
        {
            HotZone.Visibility = Visibility.Collapsed;
            Header.Visibility = Visibility.Visible;
        }
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void ShowHeader()
    {
        _hideTimer.Stop();
        HotZone.Visibility = Visibility.Collapsed;
        Header.Visibility = Visibility.Visible;
    }

    private void HideHeader()
    {
        Header.Visibility = Visibility.Collapsed;
        HotZone.Visibility = Visibility.Visible;
    }

    private void HotZone_MouseEnter(object sender, MouseEventArgs e)
    {
        ShowHeader();
        _hideTimer.Start();
    }

    private void Header_MouseEnter(object sender, MouseEventArgs e) => _hideTimer.Stop();

    private void Header_MouseLeave(object sender, MouseEventArgs e)
    {
        if (WindowState == WindowState.Maximized) _hideTimer.Start();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (WindowState == WindowState.Normal) DragMove();
    }
    private SettingsWindow? _settings;

    private void Settings_Click(object sender, RoutedEventArgs e) => ShowSettings();

    public void ShowSettings()
    {
        // đang mở rồi thì chỉ đưa lên trước
        if (_settings is not null) { _settings.Activate(); return; }

        var vm = App.Services.GetRequiredService<SettingsViewModel>();
        var win = new SettingsWindow(vm);

        if (IsVisible && WindowState != WindowState.Minimized)
        {
            win.Owner = this;
            WindowPlacement.PlaceBeside(win, this);
        }
        else
        {
            win.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        win.Loaded += (_, _) => win.Activate();

        _settings = win;
        try { win.ShowDialog(); }
        finally { _settings = null; }
    }

    // private void Settings_Click(object sender, RoutedEventArgs e)
    // {
    //     var vm = App.Services.GetRequiredService<SettingsViewModel>();
    //     var win = new SettingsWindow(vm) { Owner = this };
    //     WindowPlacement.PlaceBeside(win, this);
    //     win.ShowDialog();
    // }

    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        SaveState();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) { Hide(); }

    private void Maximize_Click(object sender, RoutedEventArgs e) { ToggleMaximize(); }


    private void OnFirstRender(object? sender, EventArgs e)
    {
        StartupTrace.Mark("MainWindow ContentRendered");
        ContentRendered -= OnFirstRender;

        // Đăng ký sau lần hiển thị đầu để lúc khởi động không bị reset cỡ đã lưu.
        // Từ đây, mỗi lần MinHeight đổi (do đổi hướng Dọc/Ngang) thì về cỡ tối thiểu mới.
        DependencyPropertyDescriptor
            .FromProperty(MinHeightProperty, typeof(Window))
            .AddValueChanged(this, (_, _) => WindowSizing.ResetToMinSize(this));
    }

}