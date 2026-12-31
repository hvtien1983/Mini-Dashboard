using System.Windows.Controls;
using System.Windows.Input;

namespace MiniDashboard.Widgets.ClipboardHistory;

public partial class ClipboardView : UserControl
{
    public ClipboardView() => InitializeComponent();

    private void KeepInWidget(object sender, MouseButtonEventArgs e) => e.Handled = true;
}
