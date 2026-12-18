using System.Windows.Controls;
using System.Windows.Input;

namespace MiniDashboard.Widgets.Weather;

public partial class WeatherView : UserControl
{
    public WeatherView() { InitializeComponent(); }

    // Chỉ xử lý giao diện: con lăn chuột cuộn ngang dải "Trong ngày".
    // Khi dải không tràn thì để sự kiện đi tiếp cho ScrollViewer dọc bên ngoài.
    private void HourlyScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer sv && sv.ScrollableWidth > 0)
        {
            sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
            e.Handled = true;
        }
    }
    private void DailyScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer || e.Delta == 0)
            return;

        double offset = scrollViewer.HorizontalOffset - e.Delta * 0.5;
        scrollViewer.ScrollToHorizontalOffset(Math.Clamp(offset, 0, scrollViewer.ScrollableWidth));
        e.Handled = true;
    }
}
