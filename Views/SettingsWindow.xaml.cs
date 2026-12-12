using System.ComponentModel;
using System.Windows;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Đóng cửa sổ khi chưa bấm Lưu = Không lưu: trả về cài đặt cũ.
        if (DataContext is SettingsViewModel { IsDirty: true } vm)
            vm.RevertCommand.Execute(null);

        base.OnClosing(e);
    }
}
