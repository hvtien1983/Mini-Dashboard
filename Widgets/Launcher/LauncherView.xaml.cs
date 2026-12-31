using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace MiniDashboard.Widgets.Launcher;

public partial class LauncherView : UserControl
{
    private Button? _pressed;
    private Point _origin;
    private LauncherItem? _dragged;
    private int _feedbackVersion;
    private (Point Point, bool Moving)? _preview;
    private bool _wasHidden;

    public LauncherView()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) ReportDpi();
            _wasHidden = !IsVisible;
        };
        Home.SizeChanged += (_, _) => FitHome();
        UndoBar.IsVisibleChanged += (_, _) => FitHome();
        ErrorLine.IsVisibleChanged += (_, _) => FitHome();
        Tiles.SizeChanged += (_, _) => Tiles.Tag = Tiles.ActualHeight < 60 ? "Compact" : null;
        Tiles.ScrollChanged += (_, _) =>
        {
            if (_preview is { } preview && Model is { IsDisposed: false } &&
                Destination(preview.Point, preview.Moving) == null) HideFeedback();
        };
        // Để Button nhận Down, focus và capture trước khi chặn nổi tới DragMove.
        AddHandler(MouseLeftButtonDownEvent, new MouseButtonEventHandler(BlockButtonBubble), true);
        FormScroll.IsVisibleChanged += (_, _) =>
        {
            if (!FormScroll.IsVisible && Model?.PageIndex == 0) FormScroll.ScrollToTop();
        };
    }

    private LauncherViewModel? Model => DataContext as LauncherViewModel;

    private void FitHome()
    {
        bool shortView = Home.ActualHeight < 140 && (UndoBar.IsVisible || ErrorLine.IsVisible);
        // Lỗi có thể tồn tại lâu. Trả lại hàng Thêm ngay khi hết thời gian hoàn tác.
        AddBar.Visibility = shortView && UndoBar.IsVisible ? Visibility.Collapsed : Visibility.Visible;
        HomeBody.Margin = shortView ? new Thickness(0, 2, 0, 2) : new Thickness(0, 6, 0, 6);
        AddBar.Margin = UndoBar.Margin = ErrorLine.Margin = new Thickness(8, shortView ? 1 : 4, 8, 0);
    }

    private void ViewLoaded(object sender, RoutedEventArgs e) => ReportDpi();

    private void ReportDpi()
    {
        if (IsVisible) Model?.SetDpi(VisualTreeHelper.GetDpi(this).DpiScaleX, retryFailed: _wasHidden);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        if (IsVisible) Model?.SetDpi(newDpi.DpiScaleX);
    }

    private void ViewUnloaded(object sender, RoutedEventArgs e)
    {
        if (_pressed is { IsMouseCaptured: true } button) button.ReleaseMouseCapture();
        _pressed = null;
        EndMove();
    }

    private static void BlockButtonBubble(object sender, MouseButtonEventArgs e)
    {
        for (var node = e.OriginalSource as Visual; node is not null && node != sender;
             node = VisualTreeHelper.GetParent(node) as Visual)
        {
            if (node is not Button) continue;
            e.Handled = true;
            break;
        }
    }

    private void BrowseTarget(object sender, RoutedEventArgs e)
    {
        if (Model?.Editor is not { } editor) return;
        if (editor.IsFile)
        {
            var dialog = new OpenFileDialog { Title = "Chọn file" };
            if (dialog.ShowDialog(Window.GetWindow(this)) == true) editor.Target = dialog.FileName;
        }
        else if (PickFolder() is { } folder) editor.Target = folder;
    }

    private void BrowseDirectory(object sender, RoutedEventArgs e)
    {
        if (Model?.Editor is { } editor && PickFolder() is { } folder) editor.WorkingDirectory = folder;
    }

    private string? PickFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Chọn thư mục" };
        return dialog.ShowDialog(Window.GetWindow(this)) == true ? dialog.FolderName : null;
    }

    private void TilePressed(object sender, MouseButtonEventArgs e)
    {
        _pressed = (Button)sender;
        _origin = e.GetPosition(this);
    }

    private void TileReleased(object sender, MouseEventArgs e)
    {
        if (_pressed == sender) _pressed = null;
    }

    private void TileMoved(object sender, MouseEventArgs e)
    {
        if (_pressed != sender || sender is not Button { IsMouseCaptured: true, DataContext: LauncherItem item } button
            || e.LeftButton != MouseButtonState.Pressed || !IsLoaded || _dragged is not null) return;
        var delta = e.GetPosition(this) - _origin;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        e.Handled = true;
        _pressed = null;
        button.ReleaseMouseCapture(); // ButtonBase bỏ IsPressed trước khi thả chuột, không phát Click
        if (!IsLoaded || !button.IsLoaded) return;
        _dragged = item;
        try
        {
            var data = new DataObject();
            // Chỉ truyền dấu hiệu. Nút nguồn là tham chiếu cục bộ, không giải tuần tự dữ liệu từ nơi khác.
            data.SetData(LauncherDropParser.InternalFormat, "move", false);
            DragDrop.DoDragDrop(this, data, DragDropEffects.Move);
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException) { }
        finally { EndMove(); }
    }

    protected override void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        base.OnQueryContinueDrag(e);
        if (e.OriginalSource != this || IsLoaded && _dragged is not null && Model is { IsDisposed: false }) return;
        e.Action = DragAction.Cancel;
        e.Handled = true;
    }

    private void EndMove()
    {
        _dragged = null;
        HideFeedback();
    }

    private DragDropEffects GetDropEffect(DragEventArgs e)
    {
        if (!IsLoaded || Model is not { PageIndex: 0, CanEdit: true, IsDisposed: false })
            return DragDropEffects.None;
        try
        {
            if (e.Data.GetDataPresent(LauncherDropParser.InternalFormat, false))
                return _dragged is not null && Viewport.Contains(e.GetPosition(Tiles))
                    ? e.AllowedEffects & DragDropEffects.Move : DragDropEffects.None;

            if (LauncherDropParser.CanRead(e.Data))
                return (e.AllowedEffects & DragDropEffects.Copy) != 0
                    ? DragDropEffects.Copy : e.AllowedEffects & DragDropEffects.Link;
        }
        catch (Exception) { /* Nguồn OLE đã ngắt kết nối. */ }
        return DragDropEffects.None;
    }

    private Rect Viewport => new(0, 0, Tiles.ViewportWidth, Tiles.ViewportHeight);

    private (LauncherGroup Group, int Slot)? Destination(Point point, bool moving)
    {
        var groups = Model!.Groups;
        var viewport = Viewport;
        if (viewport.Height < 2 || viewport.Width < 2 || !GroupList.IsVisible)
        {
            Marker.Visibility = Visibility.Collapsed;
            return moving ? null : (groups[0], groups[0].Items.Count);
        }

        // File ngoài vẫn thả được trên thanh nút. Chỉ xét phần lưới đang thấy.
        point.Y = Math.Clamp(point.Y, 1, viewport.Height - 1);
        var zones = new List<LauncherZone>();
        foreach (var group in groups)
        {
            if (GroupList.ItemContainerGenerator.ContainerFromItem(group) is not FrameworkElement container)
            {
                Marker.Visibility = Visibility.Collapsed;
                return moving ? null : (groups[0], groups[0].Items.Count);
            }
            var bounds = Bounds(container);
            var panel = FindWrapPanel(container);
            var tiles = new List<Rect>();
            if (moving && panel != null)
                foreach (UIElement child in panel.Children) tiles.Add(Bounds(child));
            zones.Add(new LauncherZone(bounds, tiles));
        }
        var placement = LauncherPlacement.Find(zones, point, moving);
        var marker = Rect.Intersect(placement.Marker, viewport);
        if (marker.IsEmpty || marker.Height < 1 || marker.Width < 1) return null;
        ShowMarker(marker.X, marker.Y, marker.Width, marker.Height);
        var target = groups[placement.GroupIndex];
        return (target, moving ? placement.Slot : target.Items.Count);

        // ContentPresenter trong WrapPanel bao gồm cả lề của nút.
        Rect Bounds(UIElement element) => new(element.TranslatePoint(new Point(), Tiles), element.RenderSize);
    }

    private static WrapPanel? FindWrapPanel(DependencyObject root)
    {
        if (root is WrapPanel panel) return panel;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (FindWrapPanel(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
        return null;
    }

    private void ShowMarker(double x, double y, double width, double height)
    {
        Canvas.SetLeft(Marker, x);
        Canvas.SetTop(Marker, y);
        Marker.Width = width;
        Marker.Height = height;
        Marker.BorderThickness = new Thickness(1);
        Marker.Visibility = Visibility.Visible;
    }

    private void DragOverHome(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = GetDropEffect(e);
        if (e.Effects == DragDropEffects.None) { HideFeedback(); return; }
        _feedbackVersion++;
        DropFrame.Visibility = Visibility.Visible;
        var point = e.GetPosition(Tiles);
        _preview = (point, e.Effects == DragDropEffects.Move);
        if (point.Y >= 0 && point.Y < 12 && Tiles.VerticalOffset > 0) Tiles.LineUp();
        else if (point.Y > Tiles.ActualHeight - 12 && point.Y < Tiles.ActualHeight && Tiles.VerticalOffset < Tiles.ScrollableHeight) Tiles.LineDown();
        if (Destination(point, e.Effects == DragDropEffects.Move) == null)
        {
            e.Effects = DragDropEffects.None;
            HideFeedback();
        }
    }

    private void LeaveHome(object sender, DragEventArgs e)
    {
        e.Handled = true;
        // Đi qua phần tử con có thể phát Leave rồi Enter trong cùng lượt xử lý.
        int version = ++_feedbackVersion;
        Dispatcher.InvokeAsync(() =>
        {
            if (version == _feedbackVersion) HideFeedback();
        }, DispatcherPriority.Background);
    }

    private void HideFeedback()
    {
        _feedbackVersion++;
        _preview = null;
        DropFrame.Visibility = Marker.Visibility = Visibility.Collapsed;
    }

    private void DropOnHome(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = GetDropEffect(e);
        try
        {
            if (e.Effects == DragDropEffects.None || Model is not { } model) return;
            bool moving = e.Effects == DragDropEffects.Move;
            if (Destination(e.GetPosition(Tiles), moving) is not { } destination)
            {
                e.Effects = DragDropEffects.None;
                return;
            }
            var (target, slot) = destination;
            if (moving)
            {
                if (_dragged is null || !model.MoveItem(_dragged, target, slot)) e.Effects = DragDropEffects.None;
                return;
            }
            var drop = LauncherDropParser.Capture(e.Data);
            if (drop is null) e.Effects = DragDropEffects.None;
            _ = model.ImportAsync(drop, target);
        }
        finally { HideFeedback(); }
    }
}
