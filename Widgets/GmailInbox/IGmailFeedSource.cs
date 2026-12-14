namespace MiniDashboard.Widgets.GmailInbox;

public interface IGmailFeedSource
{
    Task<IReadOnlyList<GmailMessageItem>> FetchAsync(
        string watchedLabelOrFolder,
        bool ignoreSpam,
        int maxItems,
        CancellationToken cancellationToken = default);
}