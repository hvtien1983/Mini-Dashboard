using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class SettingsWindow : Window
{
    private Window? _owner;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        DesktopSection.DataContext = new DesktopSettingsViewModel();
        MaxHeight = SystemParameters.WorkArea.Height - 20;
        Loaded += (_, _) =>
        {
            _owner = Owner;
            if (_owner != null) _owner.SizeChanged += OwnerSizeChanged;
        };
        Closed += (_, _) =>
        {
            if (_owner != null) _owner.SizeChanged -= OwnerSizeChanged;
        };
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        DragMove();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // Cửa sổ chính đổi kích thước (vd đổi hướng) thì dời Cài đặt để vẫn nằm cạnh.
    private void OwnerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_owner != null) WindowPlacement.PlaceBeside(this, _owner);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Đóng cửa sổ khi chưa bấm Lưu = Không lưu: trả về cài đặt cũ.
        if (DataContext is SettingsViewModel { IsDirty: true } vm)
            vm.RevertCommand.Execute(null);

        base.OnClosing(e);
    }
}
