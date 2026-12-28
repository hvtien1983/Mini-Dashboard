namespace MiniDashboard.Widgets.AiQuota;

/// <summary>Một khung giới hạn của gói thuê bao, vd khung 5 giờ hoặc khung tuần.</summary>
public sealed record QuotaWindow(string Label, double UsedPercent, DateTimeOffset? ResetsAt);

public interface IQuotaSource
{
    string Name { get; }

    /// <summary>Lỗi có thể nói với người dùng thì ném <see cref="QuotaException"/>.</summary>
    Task<IReadOnlyList<QuotaWindow>> ReadAsync(CancellationToken ct);
}

/// <summary>Message là câu tiếng Việt hiện thẳng lên widget, không chứa nội dung thô từ CLI.</summary>
public sealed class QuotaException(string message) : Exception(message);
