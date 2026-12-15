namespace MiniDashboard.Widgets.GmailInbox;

public interface IGmailMailProvider
{
    Task<IReadOnlyList<GmailMessageItem>> FetchMessagesAsync(
        string watchedLabelOrFolder,
        bool ignoreSpam,
        int maxItems,
        CancellationToken cancellationToken = default);
}