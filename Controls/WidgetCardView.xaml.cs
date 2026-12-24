using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Controls;

public sealed class WidgetCardDragEventArgs : RoutedEventArgs
{
    public WidgetCardDragEventArgs(RoutedEvent routedEvent, object source, Point position, Point offset)
        : base(routedEvent, source)
    {
        Position = position;
        Offset = offset;
    }

    public Point Position { get; }
    public Point Offset { get; }
}

public sealed class WidgetCardResizeEventArgs : RoutedEventArgs
{
    public WidgetCardResizeEventArgs(RoutedEvent routedEvent, object source, double newHeight)
        : base(routedEvent, source)
    {
        NewHeight = newHeight;
    }

    public double NewHeight { get; }
}

public partial class WidgetCardView : UserControl
{
    public static readonly DependencyProperty WidgetProperty =
        DependencyProperty.Register(nameof(Widget), typeof(WidgetViewModelBase), typeof(WidgetCardView), new PropertyMetadata(null, OnWidgetPropertyChanged));
    public WidgetViewModelBase? Widget { get => (WidgetViewModelBase?)GetValue(WidgetProperty); set => SetValue(WidgetProperty, value); }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(WidgetCardView), new PropertyMetadata(""));
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public static readonly DependencyProperty CardHeightProperty =
        DependencyProperty.Register(nameof(CardHeight), typeof(double), typeof(WidgetCardView), new PropertyMetadata(200.0));
    public double CardHeight { get => (double)GetValue(CardHeightProperty); set => SetValue(CardHeightProperty, value); }

    public static readonly DependencyProperty DesignWidthProperty =
        DependencyProperty.Register(nameof(DesignWidth), typeof(double), typeof(WidgetCardView), new PropertyMetadata(300.0));
    public double DesignWidth { get => (double)GetValue(DesignWidthProperty); set => SetValue(DesignWidthProperty, value); }

    public static readonly DependencyProperty DesignHeightProperty =
        DependencyProperty.Register(nameof(DesignHeight), typeof(double), typeof(WidgetCardView), new PropertyMetadata(200.0));
    public double DesignHeight { get => (double)GetValue(DesignHeightProperty); set => SetValue(DesignHeightProperty, value); }

    public static readonly DependencyProperty IsPlaceholderProperty =
        DependencyProperty.Register(nameof(IsPlaceholder), typeof(bool), typeof(WidgetCardView), new PropertyMetadata(false));
    public bool IsPlaceholder { get => (bool)GetValue(IsPlaceholderProperty); set => SetValue(IsPlaceholderProperty, value); }

    public static readonly DependencyProperty IsBeingDraggedProperty =
        DependencyProperty.Register(nameof(IsBeingDragged), typeof(bool), typeof(WidgetCardView), new PropertyMetadata(false));
    public bool IsBeingDragged { get => (bool)GetValue(IsBeingDraggedProperty); set => SetValue(IsBeingDraggedProperty, value); }

    public static readonly RoutedEvent RemoveRequestedEvent = EventManager.RegisterRoutedEvent(
        "RemoveRequested", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(WidgetCardView));
    public event RoutedEventHandler RemoveRequested
    {
        add => AddHandler(RemoveRequestedEvent, value);
        remove => RemoveHandler(RemoveRequestedEvent, value);
    }

    public static readonly RoutedEvent DragStartedEvent = EventManager.RegisterRoutedEvent(
        "DragStarted", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(WidgetCardView));
    public event RoutedEventHandler DragStarted
    {
        add => AddHandler(DragStartedEvent, value);
        remove => RemoveHandler(DragStartedEvent, value);
    }

    public static readonly RoutedEvent DraggingEvent = EventManager.RegisterRoutedEvent(
        "Dragging", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(WidgetCardView));
    public event RoutedEventHandler Dragging
    {
        add => AddHandler(DraggingEvent, value);
        remove => RemoveHandler(DraggingEvent, value);
    }

    public static readonly RoutedEvent DragEndedEvent = EventManager.RegisterRoutedEvent(
        "DragEnded", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(WidgetCardView));
    public event RoutedEventHandler DragEnded
    {
        add => AddHandler(DragEndedEvent, value);
        remove => RemoveHandler(DragEndedEvent, value);
    }

    public static readonly RoutedEvent CardResizingEvent = EventManager.RegisterRoutedEvent(
        "CardResizing", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(WidgetCardView));
    public event RoutedEventHandler CardResizing
    {
        add => AddHandler(CardResizingEvent, value);
        remove => RemoveHandler(CardResizingEvent, value);
    }

    private const double DragThreshold = 6.0;
    private bool _handlePressed;
    private bool _isDraggingCard;
    private Point _dragStartHandle;
    private Point _dragOffset;

    private const double ResizeSnap = 30.0;
    private const double ResizeMinHeight = 120.0;
    private const double ResizeMaxHeight = 900.0;
    private bool _isResizingCard;
    private double _resizeStartY;
    private double _resizeStartHeight;

public WidgetCardView()
{
    InitializeComponent();
    ContentHost.Margin = BoardMetrics.CardContentPadding;

    var menu = new ContextMenu();
    var toDesktop = new MenuItem { Header = "Đến Desktop" };
    toDesktop.Click += (_, _) =>
    {
        if (DataContext is BoardCardViewModel card)
        {
            var desktop = App.Services?.GetService(typeof(Services.DesktopHostService)) as Services.DesktopHostService;
            desktop?.SendToDesktop(card);
        }
    };
    menu.Items.Add(toDesktop);
    ContextMenu = menu;
}

    private void RemoveBtn_Click(object sender, RoutedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(RemoveRequestedEvent, this));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size desired = base.MeasureOverride(availableSize);

        if (Widget is IFillPaneWidget)
        {
            var widgetRoot = FindWidgetRoot(ContentHost);
            if (widgetRoot is { MinHeight: > 0 })
            {
                double headerHeight = Card.Child is Grid grid && grid.RowDefinitions.Count > 0 && grid.RowDefinitions[0].Height.IsAbsolute
                    ? grid.RowDefinitions[0].Height.Value
                    : 22.0;
                double chrome = headerHeight + ContentHost.Margin.Top + ContentHost.Margin.Bottom
                                + Card.BorderThickness.Top + Card.BorderThickness.Bottom;
                double needed = widgetRoot.MinHeight + chrome;
                if (desired.Height < needed) desired.Height = needed;
            }
        }

        return desired;
    }

    private FrameworkElement? FindWidgetRoot(DependencyObject parent)
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ContentPresenter presenter && presenter.Content == Widget)
            {
                return VisualTreeHelper.GetChildrenCount(presenter) > 0
                    ? VisualTreeHelper.GetChild(presenter, 0) as FrameworkElement
                    : null;
            }

            var found = FindWidgetRoot(child);
            if (found != null) return found;
        }

        return null;
    }

    // ScrollViewer trong widget nuốt con lăn cả khi không cuộn được nữa: chuyển tiếp cho Board.
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        base.OnPreviewMouseWheel(e);
        if (e.Handled) return;

        bool blocked = false;
        var node = e.OriginalSource as DependencyObject;
        while (node is not null && node != this)
        {
            if (node is ScrollViewer viewer)
            {
                if (viewer.ScrollableWidth > 0) return;   // dải ngang tự xử lý con lăn (Weather)
                if (e.Delta > 0 ? viewer.VerticalOffset > 0 : viewer.VerticalOffset < viewer.ScrollableHeight) return;
                blocked = true;
            }
            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }
        // node null: con lăn nằm trong popup (vd ComboBox đang mở), không phải trên thẻ
        if (node is null || !blocked) return;

        e.Handled = true;
        RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = this });
    }

    private void DragHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        _handlePressed = true;
        _isDraggingCard = false;
        _dragStartHandle = e.GetPosition(DragHandle);
        _dragOffset = e.GetPosition(this);
        DragHandle.CaptureMouse();
        e.Handled = true;
    }

    private void DragHandle_MouseMove(object sender, MouseEventArgs e)
    {
        if (_isDraggingCard)
        {
            RaiseEvent(new WidgetCardDragEventArgs(DraggingEvent, this, e.GetPosition(this), _dragOffset));
            e.Handled = true;
            return;
        }

        if (!_handlePressed || e.LeftButton != MouseButtonState.Pressed) return;
        Point current = e.GetPosition(DragHandle);
        double dx = current.X - _dragStartHandle.X;
        double dy = current.Y - _dragStartHandle.Y;
        double khoangCach = Math.Sqrt(dx * dx + dy * dy);
        bool ketQua = khoangCach >= DragThreshold;
        if (!ketQua) return;

        _isDraggingCard = true;
        DragHandle.CaptureMouse();
        var args = new WidgetCardDragEventArgs(DragStartedEvent, this, e.GetPosition(this), _dragOffset);
        RaiseEvent(args);
        if (args.Handled)
        {
            _isDraggingCard = false;
            _handlePressed = false;
            DragHandle.ReleaseMouseCapture();
        }
        e.Handled = true;
    }

    private void DragHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isDraggingCard) EndDrag();
        _handlePressed = false;
        e.Handled = true;
    }

    private void DragHandle_LostMouseCapture(object sender, MouseEventArgs e)
    {
        string[] lines = Environment.StackTrace.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        string shortStack = lines.Length > 0 ? string.Join(" | ", lines, 0, Math.Min(6, lines.Length)) : "";
        if (_isDraggingCard) EndDrag();
    }

    private void EndDrag()
    {
        if (!_isDraggingCard) return;
        _isDraggingCard = false;
        _handlePressed = false;
        RaiseEvent(new WidgetCardDragEventArgs(DragEndedEvent, this, Mouse.GetPosition(this), _dragOffset));
        DragHandle.ReleaseMouseCapture();
    }

    private void ResizeStrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        _isResizingCard = true;
        _resizeStartY = e.GetPosition(this).Y;
        _resizeStartHeight = CardHeight;
        ResizeStrip.CaptureMouse();
        e.Handled = true;
    }

    private void ResizeStrip_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isResizingCard) return;
        double currentY = e.GetPosition(this).Y;
        double delta = currentY - _resizeStartY;
        double newHeight = _resizeStartHeight + delta;
        newHeight = Math.Round(newHeight / ResizeSnap) * ResizeSnap;
        newHeight = Math.Clamp(newHeight, ResizeMinHeight, ResizeMaxHeight);

        if (DataContext is BoardCardViewModel vm) vm.CardHeight = newHeight;
        RaiseEvent(new WidgetCardResizeEventArgs(CardResizingEvent, this, newHeight));
        e.Handled = true;
    }

    private void ResizeStrip_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        EndResize();
        e.Handled = true;
    }

    private void ResizeStrip_LostMouseCapture(object sender, MouseEventArgs e)
    {
        EndResize();
    }

    private void EndResize()
    {
        if (!_isResizingCard) return;
        _isResizingCard = false;
        ResizeStrip.ReleaseMouseCapture();
    }

    private static void OnWidgetPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is WidgetCardView view && view.IsLoaded && e.NewValue is WidgetViewModelBase widget && !widget.IsDisposed)
            view.ShowWidget(widget);
    }

    private void ShowWidget(WidgetViewModelBase widget)
    {
        var key = widget.Instance.WidgetKey;
        StartupTrace.Mark($"OnShown {key} begin");
        widget.OnShown();
        StartupTrace.Mark($"OnShown {key} end");
    }

    private void Root_Loaded(object sender, RoutedEventArgs e)
    {
        if (Widget is { IsDisposed: false }) ShowWidget(Widget);
    }

private void Root_Unloaded(object sender, RoutedEventArgs e)
{
    if (Widget is { IsDisposed: false } && (DataContext is not BoardCardViewModel b || !b.IsOnDesktop))
        Widget.OnHidden();
}
}
