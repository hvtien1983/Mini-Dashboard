using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace MiniDashboard.Widgets.Launcher;

public sealed record LauncherStart(string? Error = null, Task<string?>? Completion = null);

public interface ILauncherRunner
{
    // Hoàn tất ngay sau khi mở. Chỉ lệnh ẩn mới trả về tác vụ theo dõi.
    Task<LauncherStart> RunAsync(LauncherItem item, bool locate, CancellationToken token);
}

public sealed class LauncherRunner : ILauncherRunner
{
    private readonly Func<ProcessStartInfo, Process?> _start;
    private readonly Func<string, bool> _fileExists;

    public LauncherRunner() : this(Process.Start, File.Exists) { }

    public LauncherRunner(Func<ProcessStartInfo, Process?> start, Func<string, bool> fileExists)
    {
        _start = start;
        _fileExists = fileExists;
    }

    public const string UncError = "cmd.exe không hỗ trợ thư mục làm việc UNC. Hãy chọn ổ đĩa cục bộ.";

    public static bool IsUnc(string path)
    {
        string normalized = path.Trim().Trim('"').Replace('/', '\\');
        if (!normalized.StartsWith(@"\\", StringComparison.Ordinal)) return false;
        // Cho phép đường dẫn ổ cục bộ mở rộng, ví dụ \\?\C:\...
        return !(normalized.StartsWith(@"\\?\", StringComparison.Ordinal) &&
            normalized.Length >= 7 && char.IsAsciiLetter(normalized[4]) && normalized[5..7] == @":\");
    }

    private static string CommandDirectory(string path)
    {
        var directory = string.IsNullOrWhiteSpace(path)
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : path;
        if (IsUnc(directory)) throw new ArgumentException(UncError);
        if (!Path.IsPathFullyQualified(directory)) throw new DirectoryNotFoundException();
        return directory;
    }

    // Bỏ '\' cuối để nó không nuốt dấu nháy đóng. Gốc ổ giữ nguyên, không cần nháy.
    private static string ExplorerPath(string path)
    {
        if (path.Length == 3 && Path.IsPathFullyQualified(path) && Path.EndsInDirectorySeparator(path))
            return path;
        return "\"" + path.TrimEnd('\\') + "\"";
    }

    public static ProcessStartInfo BuildStartInfo(LauncherItem item, bool locate = false)
    {
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        if (locate && item.CanLocate)
            return new(explorer, "/select," + ExplorerPath(item.Target)) { UseShellExecute = true };

        return item.Kind switch
        {
            LauncherKind.App => new(explorer, $"\"shell:AppsFolder\\{item.Target}\"") { UseShellExecute = true },
            LauncherKind.File => new(item.Target, item.Arguments)
            {
                UseShellExecute = true,
                WorkingDirectory = string.IsNullOrWhiteSpace(item.WorkingDirectory)
                    ? Path.GetDirectoryName(item.Target) ?? "" : item.WorkingDirectory
            },
            LauncherKind.Folder => new(explorer, ExplorerPath(item.Target)) { UseShellExecute = false },
            LauncherKind.Link when LauncherItem.IsLink(item.Target) => new(item.Target) { UseShellExecute = true },
            // /s bỏ đúng cặp ngoặc kép ngoài cùng. Không escape lại nội dung lệnh.
            LauncherKind.Command => new(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
            {
                Arguments = $"/d /s {(item.Mode == CommandMode.KeepOpen ? "/k" : "/c")} \"{item.Target}\"",
                WorkingDirectory = CommandDirectory(item.WorkingDirectory),
                UseShellExecute = false,
                CreateNoWindow = item.Mode == CommandMode.Hidden
            },
            _ => throw new ArgumentException("Đích không hợp lệ.")
        };
    }

    public Task<LauncherStart> RunAsync(LauncherItem item, bool locate, CancellationToken token)
    {
        // Một ổ mạng chậm chỉ giữ luồng của chính lần mở này.
        var result = new TaskCompletionSource<LauncherStart>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                token.ThrowIfCancellationRequested();
                if (item.Kind == LauncherKind.Folder && !Directory.Exists(item.Target))
                {
                    token.ThrowIfCancellationRequested();
                    result.TrySetResult(new LauncherStart(File.Exists(item.Target)
                        ? "đích là file, cần thư mục" : "không tìm thấy thư mục"));
                    return;
                }
                if (item.Kind == LauncherKind.File && !_fileExists(item.Target))
                {
                    token.ThrowIfCancellationRequested();
                    result.TrySetResult(new LauncherStart(Directory.Exists(item.Target)
                        ? "đích là thư mục, cần file" : "không tìm thấy file"));
                    return;
                }
                var info = BuildStartInfo(item, locate);
                token.ThrowIfCancellationRequested();
                var process = _start(info);
                result.TrySetResult(AfterStart(item, process, token));
            }
            catch (Exception ex) { result.TrySetResult(new LauncherStart(Describe(ex))); }
        }) { IsBackground = true, Name = "Launcher.Start" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task.WaitAsync(token);
    }

    private static LauncherStart AfterStart(LauncherItem item, Process? process, CancellationToken token)
    {
        if (item.Kind == LauncherKind.Command && item.Mode == CommandMode.Hidden && process != null)
            return new LauncherStart(Completion: WatchAsync(process, token));
        process?.Dispose();
        return new LauncherStart();
    }

    private static async Task<string?> WatchAsync(Process process, CancellationToken token)
    {
        using (process)
        {
            try
            {
                await process.WaitForExitAsync(token).ConfigureAwait(false);
                return process.ExitCode == 0 ? null : $"mã lỗi {process.ExitCode}";
            }
            catch (Exception ex) { return Describe(ex); }
        }
    }

    internal static string? Describe(Exception ex) => ex switch
    {
        OperationCanceledException or Win32Exception { NativeErrorCode: 1223 } => null,
        ArgumentException { Message: UncError } => UncError,
        DirectoryNotFoundException => "không tìm thấy thư mục",
        FileNotFoundException => "không tìm thấy file",
        Win32Exception { NativeErrorCode: 2 or 3 }
            => "không tìm thấy file hoặc thư mục",
        Win32Exception { NativeErrorCode: 1155 or 31 } => "không có ứng dụng mở",
        Win32Exception { NativeErrorCode: 267 } => "thư mục làm việc không hợp lệ",
        UnauthorizedAccessException or Win32Exception { NativeErrorCode: 5 } => "không có quyền truy cập",
        _ => "không mở được"
    };
}
