using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using MiniDashboard.Services;

namespace MiniDashboard.Views;

public partial class MainWindow : Window
{
    private readonly WindowStateService _windowState = new();

    public MainWindow()
    {
        InitializeComponent();
        RestoreState();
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

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Pin_Click(object sender, RoutedEventArgs e) { Topmost = !Topmost; SaveState(); }

    private void Minimize_Click(object sender, RoutedEventArgs e) { Hide(); }

    private void Close_Click(object sender, RoutedEventArgs e) { Close(); }

    private void SaveState()
    {
        if (WindowState != WindowState.Normal) return;
        _windowState.Save(new WindowStateService.State(Left, Top, Width, Height, Topmost));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveState();
        base.OnClosing(e);
    }
}
