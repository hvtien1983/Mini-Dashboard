namespace MiniDashboard.Widgets.GmailInbox;

public interface IGmailLabelSource
{
    /// <summary>Lấy danh sách nhãn thật của tài khoản. Ném exception nếu không đọc được.</summary>
    Task<IReadOnlyList<string>> GetLabelsAsync(CancellationToken cancellationToken = default);
}