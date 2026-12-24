using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MiniDashboard.Controls;

/// <summary>
/// ScrollViewer của WPF nuốt con lăn cả khi không cuộn được nữa, làm vùng cuộn bên ngoài đứng yên.
/// Gọi từ OnPreviewMouseWheel của khung chứa widget để chuyển con lăn cho vùng còn cuộn được gần nhất.
/// </summary>
public static class WheelRouter
{
    public static void Route(UIElement root, MouseWheelEventArgs e)
    {
        if (e.Handled || e.Delta == 0) return;

        ScrollViewer? target = null;
        bool blocked = false;
        var node = e.OriginalSource as DependencyObject;
        while (node is not null && node != root)
        {
            if (target is null && node is ScrollViewer viewer)
            {
                if (CanScroll(viewer, e.Delta))
                {
                    if (!blocked) return;   // vùng trong cùng cuộn được: để WPF và widget tự xử lý
                    target = viewer;
                }
                else blocked = true;
            }
            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }

        // node null: con lăn nằm trong popup (vd ComboBox đang mở), không phải trên widget
        if (node is null || !blocked) return;

        e.Handled = true;
        (target ?? root).RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent
        });
    }

    // Vùng chỉ cuộn ngang (dải giờ của Thời tiết) cũng nhận con lăn, cho tới khi hết dải
    private static bool CanScroll(ScrollViewer viewer, int delta) => viewer.ScrollableHeight > 0
        ? CanMove(viewer.VerticalOffset, viewer.ScrollableHeight, delta)
        : CanMove(viewer.HorizontalOffset, viewer.ScrollableWidth, delta);

    private static bool CanMove(double offset, double max, int delta)
        => delta > 0 ? offset > 0.5 : offset < max - 0.5;
}
