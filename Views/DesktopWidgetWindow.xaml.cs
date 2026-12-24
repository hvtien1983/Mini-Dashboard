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

    // ScrollViewer cho nội dung cao vô hạn nên widget không biết chiều cao cửa sổ (mặt kim, hồ cá bị cắt).
    // FillPane: đúng bằng phần nhìn thấy, widget tự cuộn bên trong. Còn lại: thu phóng cả khung như trên Board.
    private void FitToWindow()
    {
        var presenter = VisualTreeHelper.GetChildrenCount(Host) > 0 ? VisualTreeHelper.GetChild(Host, 0) : null;
        var view = presenter is not null && VisualTreeHelper.GetChildrenCount(presenter) > 0
            ? VisualTreeHelper.GetChild(presenter, 0) as FrameworkElement
            : null;
        if (view is null || Scroller.ActualWidth <= 0 || Scroller.ActualHeight <= 0) return;

        if (Widget is IFillPaneWidget || PaneHints.GetFillPane(view))
        {
            view.MinHeight = 0;   // MinHeight dành cho thẻ Board; giữ lại ở đây sẽ sinh hai thanh cuộn lồng nhau
            Host.Height = Scroller.ActualHeight;
        }
        else if (view.Width > 0 && view.Height > 0)
        {
            double scale = Math.Min(Scroller.ActualWidth / view.Width, Scroller.ActualHeight / view.Height);
            view.LayoutTransform = new ScaleTransform(scale, scale);
            Host.Height = Scroller.ActualHeight;
        }
    }
}
