using System.Windows;
using System.Windows.Controls;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class DesktopWidgetWindow : Window
{
    public WidgetViewModelBase? Widget { get; }

    public DesktopWidgetWindow(WidgetViewModelBase widget)
    {
        InitializeComponent();
        Widget = widget;
        DataContext = this;
        DesktopPin.Attach(this);
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 20;
        Top = area.Top + 20;
        MouseLeftButtonDown += (_, _) => DragMove();
        var menu = new ContextMenu();
        var close = new MenuItem { Header = "Ðóng" };
        close.Click += (_, _) => Close();
        menu.Items.Add(close);
        ContextMenu = menu;
    }
}
