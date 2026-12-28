using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using MiniDashboard.Helpers;

namespace MiniDashboard.Widgets.AiQuota;

/// <summary>
/// Hỏi một CLI đã đăng nhập sẵn qua stdin/stdout, mỗi dòng một JSON.
/// CLI tự dùng đăng nhập của nó: app không đọc token, không ghi lại câu trả lời.
/// </summary>
internal static class QuotaCli
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>Gửi các dòng yêu cầu rồi chờ dòng đầu tiên khớp isReply. CLI luôn bị tắt khi hàm kết thúc hoặc bị huỷ.</summary>
    public static async Task<JsonElement> AskAsync(string exePath, IEnumerable<string> args, IEnumerable<string> requests,
        Func<JsonElement, bool> isReply, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            // Mở tiến trình mất vài chục ms nên không làm trên luồng giao diện
            return await Task.Run(() => RunAsync(exePath, args, requests, isReply, limit.Token), limit.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException && limit.IsCancellationRequested)
        {
            ct.ThrowIfCancellationRequested();
            throw new QuotaException("Quá lâu không có trả lời.");
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            throw new QuotaException("Không chạy được chương trình để hỏi hạn mức.");
        }
    }

    private static async Task<JsonElement> RunAsync(string exePath, IEnumerable<string> args, IEnumerable<string> requests,
        Func<JsonElement, bool> isReply, CancellationToken ct)
    {
        var utf8 = new UTF8Encoding(false);
        var start = new ProcessStartInfo(exePath)
        {
            WorkingDirectory = AppPaths.DataDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = utf8,
            StandardOutputEncoding = utf8,
        };
        foreach (var arg in args) start.ArgumentList.Add(arg);

        using var process = Process.Start(start) ?? throw new IOException("Không mở được tiến trình.");
        // Process.Dispose không đóng hai stream này một khi đã lấy ra dùng
        using var output = process.StandardOutput;
        using var input = process.StandardInput;
        // Huỷ là tắt ngay tại chỗ gọi Cancel: lúc thoát app không còn thời gian chờ finally chạy
        using var killOnCancel = ct.Register(() => Kill(process));
        try
        {
            process.BeginErrorReadLine();   // đọc bỏ, để CLI không bị nghẽn vì stderr đầy

            // Giữ stdin mở: các CLI này thoát khi hết đầu vào, trước khi kịp trả lời
            foreach (var request in requests)
                await input.WriteLineAsync(request.AsMemory(), ct).ConfigureAwait(false);
            await input.FlushAsync(ct).ConfigureAwait(false);

            while (await output.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
            {
                if (TryParse(line) is { } message && isReply(message)) return message;
            }
            ct.ThrowIfCancellationRequested();
            throw new QuotaException("Chương trình thoát trước khi trả lời.");
        }
        finally
        {
            Kill(process);
        }
    }

    /// <summary>Tìm file .exe trong PATH, rồi tới các đường dẫn cài mặc định.</summary>
    public static string? Find(string fileName, params IEnumerable<string> fallbacks)
    {
        var inPath = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(folder => Path.Combine(folder.Trim('"'), fileName));
        return inPath.Concat(fallbacks).FirstOrDefault(File.Exists);
    }

    private static JsonElement? TryParse(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;   // dòng log lẫn trong stdout
        }
    }

    private static void Kill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException or AggregateException) { }
    }
}

internal static class QuotaJson
{
    /// <summary>Đi theo đường dẫn khoá; null khi thiếu khoá, sai kiểu hoặc giá trị là null.</summary>
    public static JsonElement? At(this JsonElement element, params ReadOnlySpan<string> path)
    {
        foreach (var name in path)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element)) return null;
        }
        return element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? null : element;
    }

    public static double? Number(this JsonElement element, string name)
        => element.At(name) is { ValueKind: JsonValueKind.Number } value && value.TryGetDouble(out var number) && double.IsFinite(number) ? number : null;

    public static string? String(this JsonElement element, string name)
        => element.At(name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
}
