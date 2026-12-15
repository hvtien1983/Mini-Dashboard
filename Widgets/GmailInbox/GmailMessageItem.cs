using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed partial class GmailMessageItem : ObservableObject
{
    public string Id { get; init; } = string.Empty;
    public string Sender { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Snippet { get; init; } = string.Empty;
    public DateTime ReceivedAtLocal { get; init; }
    public string LabelOrFolder { get; init; } = "INBOX";
    public bool IsSpam { get; init; }
    public bool IsNewArrival { get; set; }

    [ObservableProperty]
    private bool _isUnread;

    public string TimeLabel => ReceivedAtLocal.Date == DateTime.Today
        ? ReceivedAtLocal.ToString("HH:mm")
        : ReceivedAtLocal.ToString("dd/MM");
}