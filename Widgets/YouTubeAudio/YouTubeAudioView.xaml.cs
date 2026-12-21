using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace MiniDashboard.Widgets.YouTubeAudio;

public partial class YouTubeAudioView : UserControl
{
    public YouTubeAudioView() => InitializeComponent();

    private void Seek_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (DataContext is YouTubeAudioViewModel vm && ((Slider)sender).Maximum > 1) vm.IsSeeking = true;
    }

    private void Seek_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (DataContext is YouTubeAudioViewModel vm) vm.IsSeeking = false;
    }
}
