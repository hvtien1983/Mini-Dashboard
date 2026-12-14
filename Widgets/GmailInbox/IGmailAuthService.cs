namespace MiniDashboard.Widgets.GmailInbox;

public interface IGmailAuthService
{
    bool IsSignedIn { get; }
    string? ConnectedEmail { get; }

    /// <summary>Đã có token lưu từ lần đăng nhập trước chưa.</summary>
    bool HasSavedToken { get; }

    /// <summary>Đăng nhập âm thầm bằng token đã lưu, không mở trình duyệt. Thất bại thì trả về false.</summary>
    Task<bool> TrySilentSignInAsync(CancellationToken cancellationToken = default);

    Task<bool> SignInAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}