using System.IO;

namespace MiniDashboard.Widgets.AiQuota;

/// <summary>Hỏi "codex app-server" bằng account/rateLimits/read. Không gọi model nên không tốn hạn mức.</summary>
public sealed class CodexQuotaSource : IQuotaSource
{
    private const int RequestId = 2;

    public string Name => "Codex";

    public async Task<IReadOnlyList<QuotaWindow>> ReadAsync(CancellationToken ct)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var exe = await Task.Run(() => QuotaCli.Find("codex.exe",
                      Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", "codex.exe")), ct).ConfigureAwait(false)
                  ?? throw new QuotaException("Không tìm thấy Codex trên máy.");
        var message = await QuotaCli.AskAsync(exe, ["app-server"],
        [
            """{"id":1,"method":"initialize","params":{"clientInfo":{"name":"mini-dashboard","version":"1"}}}""",
            """{"method":"initialized"}""",
            $$"""{"id":{{RequestId}},"method":"account/rateLimits/read"}""",
        ], m => m.Number("id") == RequestId && m.At("method") is null, ct).ConfigureAwait(false);

        if (message.At("result", "rateLimits") is not { } limits)
            throw new QuotaException("Codex chưa trả về hạn mức. Kiểm tra mạng và đăng nhập Codex.");

        var windows = new List<QuotaWindow>();
        foreach (var key in (string[])["primary", "secondary"])
        {
            if (limits.At(key) is not { } window || window.Number("usedPercent") is not { } used) continue;
            DateTimeOffset? resetsAt = window.Number("resetsAt") is { } seconds and > 0 and < 253402300800
                ? DateTimeOffset.FromUnixTimeSeconds((long)seconds) : null;
            windows.Add(new QuotaWindow(Label(window.Number("windowDurationMins")), used, resetsAt));
        }
        return windows.Count > 0 ? windows : throw new QuotaException("Codex không trả về khung giới hạn nào.");
    }

    private static string Label(double? minutes) => minutes switch
    {
        null or <= 0 => "Giới hạn",
        10080 => "Tuần",
        >= 1440 => $"{minutes / 1440:0.#} ngày",
        >= 60 => $"{minutes / 60:0.#} giờ",
        _ => $"{minutes:0} phút",
    };
}
