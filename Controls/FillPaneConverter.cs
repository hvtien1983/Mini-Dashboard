using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MiniDashboard.Controls;

/// <summary>Trả về true nếu widget đang hiển thị yêu cầu lấp đầy ô chứa.</summary>
public sealed class FillPaneConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is IFillPaneWidget)
            return true;

        if (value is DependencyObject d)
        {
            if (PaneHints.GetFillPane(d))
                return true;

            if (d is FrameworkElement fe && fe.DataContext is IFillPaneWidget)
                return true;
        }

        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}