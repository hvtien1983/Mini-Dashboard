using System.Collections.ObjectModel;
using System.Text.Json;
using MiniDashboard.Services;

namespace MiniDashboard.Widgets.Launcher;

public sealed record LauncherData(ObservableCollection<LauncherGroup> Groups, string Warning = "");

public interface ILauncherStore
{
    LauncherData Load();
    void Save(IEnumerable<LauncherGroup> groups);
}

/// <summary>Chỉ cho ghi sau khi đã đọc thành công, kể cả bước sao lưu nếu có.</summary>
public sealed class LauncherStore(IAppSettingsStore settings) : ILauncherStore
{
    public const string Key = "launcher.data";
    public const string BackupKey = Key + ".bak";
    private string? _original;
    private bool _canWrite;

    public LauncherData Load()
    {
        _canWrite = false;
        _original = settings.Get(Key);
        var data = _original is null ? new LauncherData([new()]) : Parse(_original);
        if (data.Warning.Length > 0)
        {
            var previous = settings.Get(BackupKey);
            if (previous != _original)
            {
                if (previous is not null) settings.Set($"{BackupKey}.{Guid.NewGuid():N}", previous);
                settings.Set(BackupKey, _original!);
            }
        }
        _canWrite = true;
        return data;
    }

    public void Save(IEnumerable<LauncherGroup> groups)
    {
        if (!_canWrite || settings.Get(Key) != _original)
            throw new InvalidOperationException("Dữ liệu Mở nhanh chưa đọc được hoặc đã thay đổi.");
        var json = JsonSerializer.Serialize(new { Version = 1, Groups = groups });
        settings.Set(Key, json);
        _original = json;
    }

    // JsonStringEnumConverter cũng nhận số và ghép nhiều tên bằng phép OR.
    private static bool IsName<T>(JsonElement value) where T : struct, Enum =>
        value.ValueKind == JsonValueKind.String && Enum.IsDefined(typeof(T), value.GetString()!);

    private static LauncherData Parse(string raw)
    {
        const string warning = "Đã sao lưu dữ liệu lỗi vào launcher.data.bak.";
        ObservableCollection<LauncherGroup> groups = [];
        var ids = new HashSet<Guid> { Guid.Empty };
        bool damaged = false;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Version", out var version))
                throw new JsonException();
            if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var number) || number != 1)
                throw new NotSupportedException("Phiên bản dữ liệu Mở nhanh chưa được hỗ trợ.");
            if (!root.TryGetProperty("Groups", out var list) || list.ValueKind != JsonValueKind.Array)
                throw new JsonException();

            foreach (var entry in list.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("Items", out var items)
                    || items.ValueKind != JsonValueKind.Array)
                {
                    damaged = true;
                    continue;
                }
                var group = new LauncherGroup();
                try
                {
                    if (entry.TryGetProperty("Name", out var label))
                    {
                        if (label.ValueKind == JsonValueKind.String) group.Name = label.GetString()!.Trim();
                        else damaged = true;
                    }
                }
                catch (InvalidOperationException) { damaged = true; }
                try
                {
                    if (entry.TryGetProperty("Id", out var id) && id.ValueKind == JsonValueKind.String
                        && id.TryGetGuid(out var guid)) group.Id = guid;
                }
                catch (InvalidOperationException) { damaged = true; }
                group.Id = Unique(group.Id);
                foreach (var element in items.EnumerateArray())
                {
                    try
                    {
                        if (element.ValueKind != JsonValueKind.Object ||
                            !element.TryGetProperty("Kind", out var kind) || !IsName<LauncherKind>(kind) ||
                            element.TryGetProperty("Mode", out var mode) && !IsName<CommandMode>(mode))
                            throw new JsonException();
                        var item = element.Deserialize<LauncherItem>();
                        if (item is null || !Enum.IsDefined(item.Kind) || !Enum.IsDefined(item.Mode)
                            || string.IsNullOrWhiteSpace(item.Target) || item.Arguments is null
                            || item.WorkingDirectory is null || item.Symbol is null
                            || item.Kind == LauncherKind.Link && !LauncherItem.IsLink(item.Target))
                            throw new JsonException();
                        item.Id = Unique(item.Id);
                        if (string.IsNullOrWhiteSpace(item.Name))
                            item.Name = LauncherItem.DefaultName(item.Kind, item.Target);
                        group.Items.Add(item);
                    }
                    catch (Exception ex) when (ex is JsonException or InvalidOperationException) { damaged = true; }
                }
                if (group.Named) groups.Add(group);
                else if (groups.Count == 0 || groups[0].Named) groups.Insert(0, group);
                else foreach (var item in group.Items) groups[0].Items.Add(item);
            }
        }
        catch (JsonException) { damaged = true; }

        if (groups.Count == 0 || groups[0].Named) groups.Insert(0, new LauncherGroup());
        return new LauncherData(groups, damaged ? warning : "");

        Guid Unique(Guid id)
        {
            while (!ids.Add(id)) id = Guid.NewGuid();
            return id;
        }
    }
}
