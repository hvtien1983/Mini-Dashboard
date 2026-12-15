using System.Drawing;
using System.Windows;

namespace MiniDashboard.Helpers;

public static class IconFactory
{
    public static Icon CreateTrayIcon()
    {
        var uri = new Uri("pack://application:,,,/Assets/Logo.ico");
        using var stream = Application.GetResourceStream(uri)?.Stream
            ?? throw new InvalidOperationException("Không tìm thấy Assets/Logo.ico trong resource đã nhúng.");
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }
}
