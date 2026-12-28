using System.Globalization;
using System.IO;

namespace MiniDashboard.Widgets.AiQuota;

/// <summary>
/// Hỏi Claude Code bằng yêu cầu điều khiển "get_usage" (cùng số liệu với lệnh /usage). Không gọi model nên không tốn hạn mức.
/// "get_usage" không có trong tài liệu công khai, bản Claude Code sau có thể đổi. Đã thử với 2.1.358.
/// </summary>
public sealed class ClaudeQuotaSource : IQuotaSource
{
    private const string RequestId = "quota";

    private static readonly string[] Args =
    [
        "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose",
        // Không lưu phiên, không nạp MCP, hook hay công cụ: chỉ cần câu trả lời về hạn mức
        "--no-session-persistence", "--strict-mcp-config", "--setting-sources", "", "--tools", "",
    ];

    private static readonly (string Key, string Label)[] Windows =
    [
        ("five_hour", "5 giờ"),
        ("seven_day", "Tuần"),
        ("seven_day_opus", "Tuần (Opus)"),
        ("seven_day_sonnet", "Tuần (Sonnet)"),
    ];

    public string Name => "Claude";

    public async Task<IReadOnlyList<QuotaWindow>> ReadAsync(CancellationToken ct)
    {
        var exe = await Task.Run(FindExe, ct).ConfigureAwait(false)
                  ?? throw new QuotaException("Không tìm thấy Claude Code trên máy.");
        var message = await QuotaCli.AskAsync(exe, Args,
            [$$$"""{"type":"control_request","request_id":"{{{RequestId}}}","request":{"subtype":"get_usage"}}"""],
            m => m.At("response") is { } r && r.String("request_id") == RequestId, ct).ConfigureAwait(false);

        var response = message.At("response")!.Value;
        if (response.String("subtype") != "success")
            throw new QuotaException("Bản Claude Code này không trả lời về hạn mức.");
        if (response.At("response", "rate_limits_available") is { ValueKind: System.Text.Json.JsonValueKind.False })
            throw new QuotaException("Claude Code chưa đăng nhập bằng gói thuê bao.");
        if (response.At("response", "rate_limits") is not { } limits)
            throw new QuotaException("Claude chưa trả về hạn mức, sẽ thử lại.");

        var windows = new List<QuotaWindow>();
        foreach (var (key, label) in Windows)
        {
            if (limits.At(key) is not { } window || window.Number("utilization") is not { } used) continue;
            DateTimeOffset? resetsAt = DateTimeOffset.TryParse(window.String("resets_at"), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var time) ? time : null;
            windows.Add(new QuotaWindow(label, used, resetsAt));
        }
        return windows.Count > 0 ? windows : throw new QuotaException("Claude không trả về khung giới hạn nào.");
    }

    private static string? FindExe()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return QuotaCli.Find("claude.exe",
            [Path.Combine(home, ".local", "bin", "claude.exe"), .. DesktopCopies(Path.Combine(local, "Claude-Data"))]);
    }

    /// <summary>Bản đi kèm app Claude desktop: Claude-Data\(gói)\claude-code\(phiên bản)\(mã)\claude.exe, mới nhất trước.</summary>
    private static IEnumerable<string> DesktopCopies(string root)
    {
        try
        {
            if (!Directory.Exists(root)) return [];
            return Directory.GetDirectories(root)
                .Select(package => Path.Combine(package, "claude-code"))
                .Where(Directory.Exists)
                .SelectMany(Directory.GetDirectories)
                .Select(folder => (Folder: folder, Version: Version.TryParse(Path.GetFileName(folder), out var v) ? v : null))
                .Where(x => x.Version is not null)
                .OrderByDescending(x => x.Version)
                .SelectMany(x => Directory.GetDirectories(x.Folder).OrderByDescending(Directory.GetLastWriteTimeUtc))
                .Select(folder => Path.Combine(folder, "claude.exe"))
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];   // app Claude đang cập nhật; lần làm mới sau sẽ tìm lại
        }
    }
}
