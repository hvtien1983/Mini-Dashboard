using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class DesktopWidgetWindow : Window
{
    public WidgetViewModelBase? Widget { get; }
    public Guid CardId { get; }
    private readonly DesktopHostService _desktop;

    public DesktopWidgetWindow(WidgetViewModelBase widget, BoardCardViewModel card)
    {
        InitializeComponent();
        Widget = widget;
        CardId = card.Id;
        DataContext = this;
        DesktopPin.Attach(this);
        var desktop = App.Services?.GetService(typeof(DesktopHostService)) as DesktopHostService;
        _desktop = desktop!;
        Loaded += (_, _) => FitToWindow();
        Scroller.SizeChanged += (_, _) => FitToWindow();
        MouseLeftButtonDown += (_, _) => DragMove();
        var menu = new ContextMenu();
        var back = new MenuItem { Header = "Về Dashboard" };
        back.Click += (_, _) => _desktop.ReturnToDashboard(CardId);
        menu.Items.Add(back);
        ContextMenu = menu;
    }

    // ScrollViewer cho nội dung cao vô hạn nên widget FillPane không biết chiều cao cửa sổ (mặt kim bị cắt).
    // Giữ đúng chiều cao nhìn thấy; chỉ cuộn khi cửa sổ thấp hơn MinHeight của widget.
    private void FitToWindow()
    {
        var presenter = VisualTreeHelper.GetChildrenCount(Host) > 0 ? VisualTreeHelper.GetChild(Host, 0) : null;
        var view = presenter is not null && VisualTreeHelper.GetChildrenCount(presenter) > 0
            ? VisualTreeHelper.GetChild(presenter, 0) as FrameworkElement
            : null;
        if (view is null || (Widget is not IFillPaneWidget && !PaneHints.GetFillPane(view))) return;
        Host.Height = Math.Max(Scroller.ActualHeight, view.MinHeight);
    }
}
