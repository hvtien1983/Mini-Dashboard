using System.IO;
using System.Text;
using System.Windows;

namespace MiniDashboard.Widgets.Launcher;

public sealed record LauncherDrop(string[] Paths, string Url = "", string Title = "");

public static class LauncherDropParser
{
    public const string InternalFormat = "MiniDashboard.Launcher.Move";
    private static readonly string[] Formats =
    [
        DataFormats.FileDrop, "text/x-moz-url", "UniformResourceLocatorW",
        "UniformResourceLocator", "text/uri-list", DataFormats.UnicodeText, DataFormats.Text
    ];

    public static bool CanRead(IDataObject data)
    {
        try
        {
            return !data.GetDataPresent(InternalFormat, false)
                && Formats.Any(f => data.GetDataPresent(f, false));
        }
        catch (Exception) { return false; }
    }

    // Chụp dữ liệu OLE ngay trong Drop. Không giữ stream hay IDataObject qua await.
    public static LauncherDrop? Capture(IDataObject data)
    {
        if (!CanRead(data)) return null;
        if (Read(data, DataFormats.FileDrop) is string[] { Length: > 0 } paths)
            return new LauncherDrop([.. paths]);

        string title = DescriptorTitle(Read(data, "FileGroupDescriptorW"));
        foreach (var format in Formats.Skip(1))
        {
            var raw = Read(data, format);
            var value = raw switch
            {
                string s => s,
                byte[] bytes when format is "text/x-moz-url" or "UniformResourceLocatorW"
                    => Encoding.Unicode.GetString(bytes),
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                _ => ""
            };
            var lines = value.Trim('\0', '\uFEFF').Split(['\r', '\n', '\0'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lines.Length == 0) continue;
            if (format == "text/x-moz-url" && lines.Length > 1) title = lines[1];
            var url = lines.FirstOrDefault(line => !line.StartsWith('#'));
            if (url is null || !LauncherItem.IsLink(url)) continue;
            if ((format == DataFormats.Text || format == DataFormats.UnicodeText)
                && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) continue;
            return new LauncherDrop([], url, title);
        }
        return null;
    }

    private static object? Read(IDataObject data, string format)
    {
        try
        {
            if (!data.GetDataPresent(format, false)) return null;
            var raw = data.GetData(format, false);
            if (raw is not Stream stream) return raw;
            if (stream.CanSeek) stream.Position = 0;
            byte[] bytes = new byte[65536];
            int length = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            return bytes[..length];
        }
        catch (Exception) { return null; }
    }

    private static string DescriptorTitle(object? raw)
    {
        // FILEGROUPDESCRIPTORW: cItems (4), sau đó cFileName ở byte 72 của FILEDESCRIPTORW.
        if (raw is not byte[] { Length: >= 78 } bytes || BitConverter.ToUInt32(bytes) == 0) return "";
        var name = Encoding.Unicode.GetString(bytes, 76, Math.Min(520, bytes.Length - 76)).Split('\0')[0];
        return name.EndsWith(".url", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    public static Task<IReadOnlyList<LauncherItem>> ParseAsync(LauncherDrop drop, ILauncherShell shell,
        CancellationToken token = default)
    {
        // Directory.Exists và cả việc đọc .url cũng có thể phải chờ ổ mạng.
        return Task.Run<IReadOnlyList<LauncherItem>>(async () =>
        {
            List<LauncherItem> result = [];
            if (LauncherItem.IsLink(drop.Url)) result.Add(Link(drop.Url, drop.Title));
            foreach (string path in drop.Paths)
            {
                token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) continue;
                if (await FromPathAsync(path, shell, token).ConfigureAwait(false) is { } item)
                    result.Add(item);
            }
            return result;
        }, token);
    }

    private static LauncherItem Link(string url, string title) => new()
    {
        Kind = LauncherKind.Link, Target = url,
        Name = string.IsNullOrWhiteSpace(title) ? LauncherItem.DefaultName(LauncherKind.Link, url) : title.Trim()
    };

    private static async Task<LauncherItem?> FromPathAsync(string path, ILauncherShell shell, CancellationToken token)
    {
        bool folder = Directory.Exists(path);
        if (!folder && !File.Exists(path)) return null;
        string ext = Path.GetExtension(path);
        if (!folder && ext.Equals(".url", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                foreach (var line in File.ReadLines(path))
                {
                    token.ThrowIfCancellationRequested();
                    int split = line.IndexOf('=');
                    if (split < 0 || !line[..split].Trim().Equals("URL", StringComparison.OrdinalIgnoreCase)) continue;
                    string url = line[(split + 1)..].Trim();
                    if (LauncherItem.IsLink(url)) return Link(url, Path.GetFileNameWithoutExtension(path));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
            return null;
        }

        Shortcut? shortcut = null;
        if (!folder && ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var resolved = await shell.ResolveAsync(path, token).ConfigureAwait(false);
                if (resolved is not null && Path.IsPathFullyQualified(resolved.Target) && Path.Exists(resolved.Target)) shortcut = resolved;
            }
            catch (Exception) when (!token.IsCancellationRequested) { /* Giữ shortcut gốc. */ }
        }

        var kind = folder || shortcut is not null && Directory.Exists(shortcut.Target)
            ? LauncherKind.Folder : LauncherKind.File;
        return new LauncherItem
        {
            Kind = kind, Target = shortcut?.Target ?? path,
            Name = LauncherItem.DefaultName(folder ? LauncherKind.Folder : LauncherKind.File, path),
            Arguments = shortcut?.Arguments ?? "", WorkingDirectory = shortcut?.WorkingDirectory ?? ""
        };
    }
}
