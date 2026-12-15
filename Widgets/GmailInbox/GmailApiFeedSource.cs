using System.Globalization;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed class GmailApiFeedSource : IGmailFeedSource, IGmailLabelSource
{
    private readonly GmailOAuthService _authService;

    public GmailApiFeedSource(GmailOAuthService authService)
    {
        _authService = authService;
    }

    public async Task<IReadOnlyList<GmailMessageItem>> FetchAsync(
        string watchedLabelOrFolder,
        bool ignoreSpam,
        int maxItems,
        CancellationToken cancellationToken = default)
    {
        if (!_authService.IsSignedIn)
            return [];

        GmailService service = _authService.CreateGmailService();

        var listReq = service.Users.Messages.List("me");
        listReq.MaxResults = Math.Clamp(maxItems * 2, 10, 50);

        string target = string.IsNullOrWhiteSpace(watchedLabelOrFolder)
            ? "INBOX"
            : watchedLabelOrFolder.Trim();

        // Xây dựng query q cho Gmail API: bỏ qua SPAM/TRASH nếu IgnoreSpam = true
        var queryParts = new List<string>();
        if (ignoreSpam)
        {
            queryParts.Add("-label:SPAM");
            queryParts.Add("-label:TRASH");
        }

        if (string.Equals(target, "UNREAD", StringComparison.OrdinalIgnoreCase))
        {
            queryParts.Add("is:unread");
        }
        else if (!string.Equals(target, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            // Hỗ trợ cả nhãn hệ thống (INBOX, IMPORTANT, STARRED) lẫn nhãn người dùng
            string safeLabel = target.Contains(' ') ? $"\"{target}\"" : target;
            queryParts.Add($"label:{safeLabel}");
        }

        if (queryParts.Count > 0)
        {
            listReq.Q = string.Join(" ", queryParts);
        }

        ListMessagesResponse listRes = await listReq.ExecuteAsync(cancellationToken);
        if (listRes.Messages is null || listRes.Messages.Count == 0)
            return [];

        var result = new List<GmailMessageItem>();

        foreach (var stub in listRes.Messages.Take(maxItems))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var getReq = service.Users.Messages.Get("me", stub.Id);
            getReq.Format = UsersResource.MessagesResource.GetRequest.FormatEnum.Metadata;
            getReq.MetadataHeaders = new Google.Apis.Util.Repeatable<string>(["From", "Subject", "Date"]);

            Message msg = await getReq.ExecuteAsync(cancellationToken);
            IList<string> labelIds = msg.LabelIds ?? [];

            bool isSpam = labelIds.Contains("SPAM") || labelIds.Contains("TRASH");
            if (ignoreSpam && isSpam)
                continue;

            string fromHeader = GetHeader(msg.Payload?.Headers, "From") ?? "(Không rõ người gửi)";
            string subjectHeader = GetHeader(msg.Payload?.Headers, "Subject") ?? "(Không có tiêu đề)";
            DateTime receivedLocal = ParseMessageDate(msg.InternalDate, GetHeader(msg.Payload?.Headers, "Date"));

            string displayLabel = !string.Equals(target, "ALL", StringComparison.OrdinalIgnoreCase)
                ? target
                : (labelIds.FirstOrDefault() ?? "INBOX");

            result.Add(new GmailMessageItem
            {
                Id = msg.Id ?? Guid.NewGuid().ToString("N"),
                Sender = CleanSenderName(fromHeader),
                Subject = subjectHeader,
                Snippet = msg.Snippet ?? string.Empty,
                ReceivedAtLocal = receivedLocal,
                LabelOrFolder = displayLabel,
                IsSpam = isSpam,
                IsUnread = labelIds.Contains("UNREAD")
            });
        }

        return result;
    }
    public async Task<IReadOnlyList<string>> GetLabelsAsync(CancellationToken cancellationToken = default)
    {
        if (!_authService.IsSignedIn)
            return [];

        GmailService service = _authService.CreateGmailService();
        ListLabelsResponse res = await service.Users.Labels.List("me").ExecuteAsync(cancellationToken);

        var result = new List<string> { "INBOX", "UNREAD", "IMPORTANT", "STARRED" };

        var userLabels = (res.Labels ?? [])
            .Where(l => string.Equals(l.Type, "user", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(l.Name))
            .Select(l => l.Name!)
            .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase);

        result.AddRange(userLabels);
        return result;
    }
    private static string? GetHeader(IList<MessagePartHeader>? headers, string name)
    {
        return headers?
            .FirstOrDefault(h => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase))
            ?.Value;
    }

    private static DateTime ParseMessageDate(long? internalDateMs, string? dateHeader)
    {
        if (internalDateMs.HasValue && internalDateMs.Value > 0)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(internalDateMs.Value).LocalDateTime;
        }

        if (!string.IsNullOrWhiteSpace(dateHeader) &&
            DateTimeOffset.TryParse(dateHeader, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
        {
            return dto.LocalDateTime;
        }

        return DateTime.Now;
    }

    private static string CleanSenderName(string fromRaw)
    {
        // Ví dụ: "GitHub <noreply@github.com>" -> "GitHub"
        int ltIndex = fromRaw.IndexOf('<');
        if (ltIndex > 0)
        {
            return fromRaw[..ltIndex].Trim().Trim('"');
        }
        return fromRaw.Trim();
    }
}