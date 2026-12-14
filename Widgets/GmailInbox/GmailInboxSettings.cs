namespace MiniDashboard.Widgets.GmailInbox;

public sealed class GmailInboxSettings
{
    public string WatchedLabelOrFolder { get; set; } = "INBOX";
    public bool IgnoreSpam { get; set; } = true;
    public bool NotifyOnNewMail { get; set; } = true;
    public int MaxItems { get; set; } = 10;
    public int PollIntervalSeconds { get; set; } = 60;
    public string? LastSeenMessageId { get; set; }
}