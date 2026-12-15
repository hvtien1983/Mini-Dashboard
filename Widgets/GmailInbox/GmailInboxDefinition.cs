using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed class GmailInboxDefinition : IWidgetDefinition
{
    public string Key => "gmail_inbox";
    public string DisplayName => "Gmail";
    public string Icon => "✉️";
    public WidgetSize DefaultSize => WidgetSize.Tall;
    public bool AllowMultiple => false;
    public double DesignWidth => 320;
    public double DesignHeight => 360;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
    {
        var feedSource = services.GetService<IGmailFeedSource>();
        var authService = services.GetService<IGmailAuthService>();
        return new GmailInboxViewModel(instance, feedSource, authService);
    }
}