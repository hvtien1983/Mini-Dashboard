using System.Text.Json;
using MiniDashboard.Services;

namespace MiniDashboard.Widgets.GitHubWatch;

public interface IGitHubWatchStore
{
    WatchState Load();
    void Save(WatchState state);
}

public sealed class NewerWatchVersionException() : Exception("Dữ liệu GitHub cần phiên bản ứng dụng mới hơn.");

public sealed class GitHubWatchStore(IAppSettingsStore settings) : IGitHubWatchStore
{
    private const string Key = "github.watch";
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };
    private string? _lastSaved;

    public WatchState Load()
    {
        _lastSaved = null;
        var raw = settings.Get(Key); // Lỗi SQLite phải truyền lên, không coi là chưa từng lưu.
        WatchState state = new();
        if (raw is not null)
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException();
                foreach (var field in doc.RootElement.EnumerateObject())
                {
                    if (field.Name.Equals("Version", StringComparison.OrdinalIgnoreCase)
                        && field.Value.ValueKind == JsonValueKind.Number && field.Value.GetDouble() > 1)
                    {
                        Backup(raw);
                        throw new NewerWatchVersionException();
                    }
                }
                state = doc.RootElement.Deserialize<WatchState>(Options) ?? throw new JsonException();
                if (!Valid(state)) throw new JsonException();
            }
            catch (JsonException)
            {
                Backup(raw);
                state = new();
            }
        }
        _lastSaved = JsonSerializer.Serialize(state);
        return state;
    }

    private void Backup(string raw)
    {
        if (settings.Get(Key + ".bak") != raw) settings.Set(Key + ".bak", raw);
    }

    private static bool Valid(WatchState state) => state.Version == 1
        && (state.Username is null || GitCredential.ValidField(state.Username))
        && state.Repositories is { Length: <= 30 } names && names.All(GitHubLinks.IsRepository)
        && names.Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Length
        && state.Marks is not null && state.Marks.All(pair => names.Contains(pair.Key)
            && pair.Value is { HighestNumber: >= 0, BranchFailures: not null, PrFailures: not null } mark
            && mark.PrFailures.All(p => p.Key > 0 && p.Value is not null));

    public void Save(WatchState state)
    {
        if (_lastSaved is null || !Valid(state)) throw new InvalidOperationException();
        var json = JsonSerializer.Serialize(state);
        if (json == _lastSaved) return;
        settings.Set(Key, json);
        _lastSaved = json;
    }
}
