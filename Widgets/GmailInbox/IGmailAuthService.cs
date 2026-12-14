namespace MiniDashboard.Widgets.GmailInbox;

public interface IGmailAuthService
{
    bool IsSignedIn { get; }
    string? ConnectedEmail { get; }

    Task<bool> SignInAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}