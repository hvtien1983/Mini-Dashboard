using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace MiniDashboard.Widgets.GitHubWatch;

public sealed class GitCredential
{
    public string Username { get; }
    internal readonly string Password;

    public GitCredential(string username, string password)
    {
        if (!ValidField(username) || !ValidField(password) || username == password || LooksLikeToken(username) ||
            password.Any(c => c < '!' || c > '~')) throw new CredentialException();
        Username = username;
        Password = password;
    }

    // Username được lưu xuống đĩa nên không nhận chuỗi có dạng token.
    private static bool LooksLikeToken(string value) => value.StartsWith("github_pat_", StringComparison.Ordinal)
        || value.Length > 4 && value.StartsWith("gh", StringComparison.Ordinal) && value[3] == '_';

    internal static bool ValidField(string? value) => !string.IsNullOrWhiteSpace(value)
        && value.IndexOfAny(['\r', '\n', '\0']) < 0;
}

public interface IGitCredentialSource
{
    Task<GitCredential> FillAsync(string? username, CancellationToken ct);
    Task RejectAsync(GitCredential expired, CancellationToken ct);
}

public sealed class CredentialException(bool missingGit = false)
    : Exception(missingGit ? "Cần cài Git for Windows để đăng nhập" : "Không tìm thấy đăng nhập GitHub.");

public sealed class GitCredentialSource(string? executable = null) : IGitCredentialSource
{
    private static readonly TimeSpan StopGrace = TimeSpan.FromSeconds(2);

    // Chỉ nút đăng nhập truyền username null.
    public async Task<GitCredential> FillAsync(string? username, CancellationToken ct)
    {
        string output = await ExecuteAsync(username, null, ct).ConfigureAwait(false);
        string? user = null, password = null;
        using var reader = new StringReader(output);
        while (reader.ReadLine() is { Length: > 0 } line)
        {
            int split = line.IndexOf('=');
            if (split < 1) continue;
            switch (line[..split])
            {
                case "username": user = line[(split + 1)..]; break;
                case "password": password = line[(split + 1)..]; break;
            }
        }
        return new GitCredential(user ?? "", password ?? "");
    }

    public async Task RejectAsync(GitCredential expired, CancellationToken ct)
        => _ = await ExecuteAsync(expired.Username, expired.Password, ct).ConfigureAwait(false);

    private async Task<string> ExecuteAsync(string? username, string? password, CancellationToken ct)
    {
        if (username != null && !GitCredential.ValidField(username)) throw new CredentialException();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(username is null ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(20));
        try
        {
            var result = await Task.Run(() => RunAsync(username, password, limit.Token), limit.Token)
                .ConfigureAwait(false);
            limit.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (Exception) when (limit.IsCancellationRequested)
        {
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException("Quá thời gian chờ Git.");
        }
        catch (CredentialException) { throw; }
        catch (Exception) { throw new CredentialException(); }
    }

    private async Task<string> RunAsync(string? username, string? password, CancellationToken ct)
    {
        string? path = executable ?? FindGit();
        if (path is null || !Path.IsPathFullyQualified(path) || !File.Exists(path))
            throw new CredentialException(missingGit: true);

        var start = new ProcessStartInfo(path)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(path)!,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8
        };
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment.Remove("GIT_ASKPASS");
        start.Environment.Remove("SSH_ASKPASS");
        // Người dùng tự bấm đăng nhập thì được mở cửa sổ, kể cả khi app kế thừa GCM_INTERACTIVE=never.
        start.Environment.Remove("GCM_INTERACTIVE");
        if (username != null) start.Environment["GCM_INTERACTIVE"] = "never";
        foreach (var arg in new[] { "-c", "core.askPass=", "credential", password is null ? "fill" : "reject" })
            start.ArgumentList.Add(arg);

        ct.ThrowIfCancellationRequested();
        using var job = CreateJobObjectW(IntPtr.Zero, null);
        using var process = Process.Start(start) ?? throw new CredentialException();
        // Gắn trước khi cấp stdin. Job còn quản lý GCM kể cả khi tiến trình cha đã thoát.
        bool assigned = !job.IsInvalid && AssignProcessToJobObject(job, process.SafeHandle);
        void Stop()
        {
            if (assigned) StopGit(job, path);
            try { process.Kill(); }
            catch (Exception) { /* Tiến trình có thể đã thoát. */ }
        }

        using var registration = ct.Register(Stop);
        using var stdout = process.StandardOutput;
        using var stderr = process.StandardError;
        var output = stdout.ReadToEndAsync();
        var discard = stderr.BaseStream.CopyToAsync(Stream.Null);
        var finished = Task.WhenAll(output, discard, process.WaitForExitAsync());
        try
        {
            using var input = process.StandardInput;
            await input.WriteAsync("protocol=https\nhost=github.com\n").ConfigureAwait(false);
            if (username != null) await input.WriteAsync($"username={username}\n").ConfigureAwait(false);
            if (password != null) await input.WriteAsync($"password={password}\n").ConfigureAwait(false);
            await input.WriteAsync("\n").ConfigureAwait(false);
        }
        catch
        {
            Stop();
            throw;
        }
        finally
        {
            // Đã tắt git mà ống vẫn mở thì chương trình khác đang giữ nó: không chờ mãi.
            try { await finished.WaitAsync(ct).ConfigureAwait(false); }
            catch (OperationCanceledException)
            {
                try { await finished.WaitAsync(StopGrace).ConfigureAwait(false); }
                catch (Exception) { /* Kết quả bị bỏ vì đã huỷ. */ }
            }
        }
        ct.ThrowIfCancellationRequested();
        if (process.ExitCode != 0) throw new CredentialException();
        return await output.ConfigureAwait(false);
    }

    /// <summary>
    /// Chỉ tắt Git và GCM. Trình duyệt do GCM mở để đăng nhập cũng nằm trong Job, tắt cả Job là đóng luôn
    /// các trang người dùng đang xem.
    /// </summary>
    private static void StopGit(SafeFileHandle job, string gitPath)
    {
        string folder = Path.GetDirectoryName(gitPath)!;
        if (Path.GetFileName(folder) is "cmd" or "bin") folder = Path.GetDirectoryName(folder) ?? folder;
        string root = Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar;

        // Lặp lại để bắt tiến trình con vừa được mở trong lúc đang tắt.
        for (int round = 0; round < 3; round++)
        {
            bool found = false;
            foreach (int id in ProcessesIn(job))
            {
                try
                {
                    using var member = Process.GetProcessById(id);
                    if (!member.ProcessName.StartsWith("git", StringComparison.OrdinalIgnoreCase)
                        && member.MainModule?.FileName.StartsWith(root, StringComparison.OrdinalIgnoreCase) != true) continue;
                    member.Kill();
                    found = true;
                }
                catch (Exception) { /* Vừa thoát, hoặc không có quyền xem. */ }
            }
            if (!found) return;
        }
    }

    private static int[] ProcessesIn(SafeFileHandle job)
    {
        const int basicProcessIdList = 3, capacity = 256;
        int size = 8 + capacity * IntPtr.Size;
        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
            if (!QueryInformationJobObject(job, basicProcessIdList, buffer, (uint)size, IntPtr.Zero)) return [];
            var ids = new int[Math.Min(Marshal.ReadInt32(buffer, 4), capacity)];
            for (int i = 0; i < ids.Length; i++) ids[i] = (int)Marshal.ReadIntPtr(buffer, 8 + i * IntPtr.Size);
            return ids;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static string? FindGit()
    {
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(folder => folder.Trim('"'))
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd"))
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Git", "cmd"))
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Git", "cmd"));
        foreach (string folder in folders)
        {
            if (!Path.IsPathFullyQualified(folder)) continue;
            string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
            if (full.Equals(Path.TrimEndingDirectorySeparator(Environment.CurrentDirectory), StringComparison.OrdinalIgnoreCase))
                continue;
            var path = Path.Combine(full, "git.exe");
            if (File.Exists(path)) return path;
        }
        return null;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateJobObjectW(IntPtr attributes, string? name);

    [DllImport("kernel32.dll")]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);

    [DllImport("kernel32.dll")]
    private static extern bool QueryInformationJobObject(SafeFileHandle job, int kind, IntPtr info, uint size, IntPtr returned);
}
