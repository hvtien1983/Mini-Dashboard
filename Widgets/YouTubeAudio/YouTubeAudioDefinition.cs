using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.YouTubeAudio;

public sealed class YouTubeAudioDefinition : IWidgetDefinition
{
    public string Key => "youtube_audio";
    public string DisplayName => "YouTube Audio";
    public string Icon => "🎵";
    public WidgetSize DefaultSize => WidgetSize.Tall;
    public bool AllowMultiple => false;

    public double DesignWidth => 320;
    public double DesignHeight => 360;
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 280;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new YouTubeAudioViewModel(instance);
}
