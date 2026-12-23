using System.Windows;
using System.Windows.Controls;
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
        MouseLeftButtonDown += (_, _) => DragMove();
        var menu = new ContextMenu();
        var back = new MenuItem { Header = "Về Dashboard" };
        back.Click += (_, _) => _desktop.ReturnToDashboard(CardId);
        menu.Items.Add(back);
        ContextMenu = menu;
    }
}
