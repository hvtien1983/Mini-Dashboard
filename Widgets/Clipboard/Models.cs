using System.Globalization;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace MiniDashboard.Widgets.ClipboardHistory;

public sealed class ClipImage
{
    public required string Hash { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int Bytes { get; init; }

    [JsonIgnore] public BitmapSource? Thumbnail { get; internal set; }
    // Chỉ hàng đợi của kho thay đổi sau khi công bố ảnh.
    [JsonIgnore] public byte[]? Png { get; internal set; }
}

public sealed record Clip(Guid Id, DateTime Utc, string? Text, ClipImage? Image, string Name = "")
{
    public const int MaxText = 1_000_000;
    public static Clip FromText(string text, DateTime utc) => new(Guid.NewGuid(), utc, text, null);

    public bool Same(Clip other) => Image is null ? Text == other.Text : Image.Hash == other.Image?.Hash;

    public bool Matches(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        static string Map(string s) => s.Replace('đ', 'd').Replace('Đ', 'D');
        string key = Map(query.Trim());
        bool Contains(string s) => CultureInfo.InvariantCulture.CompareInfo.IndexOf(Map(s), key,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        return Contains(Name) || Contains(Text ?? "ảnh");
    }
}

public sealed record Capture(long Generation, Clip? Item, string? Error = null);

public interface IClipboardMonitor
{
    event Action<Capture>? Received;
    void Start(bool paused, bool images);
    long SetPaused(bool paused);
    bool SaveImages { set; }
    Task<bool> WriteAsync(string? text, byte[]? png);
    void Stop();
}

public sealed record Snapshot(Clip[] Pinned, Clip[] Recent, Clip[] Retained, bool Keep);
public sealed record LoadedClips(Clip[] Pinned, Clip[] Recent, string? Warning = null, bool Unsaved = false);

public interface IClipboardStore
{
    Task<LoadedClips> LoadAsync();
    Task<byte[]> ReadAsync(Clip item);
    Task SaveAsync(Snapshot state, bool immediately);
}
