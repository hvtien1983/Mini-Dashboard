using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MiniDashboard.Widgets.GitHubWatch;

public abstract partial class TimedRow : ObservableObject
{
    [ObservableProperty] private string _age = "";

    protected abstract DateTimeOffset? Timestamp { get; }

    public void UpdateAge(DateTimeOffset now)
    {
        if (Timestamp is not { } at) return;
        var span = now - at;
        Age = span.TotalMinutes switch
        {
            < 1 => "vừa xong",
            < 60 => $"{(int)span.TotalMinutes} phút trước",
            < 1440 => $"{(int)span.TotalHours} giờ trước",
            _ => $"{(int)span.TotalDays} ngày trước"
        };
    }
}

public sealed class PullRow(string name, PullRequest pull, Action<string> open) : TimedRow
{
    public string Title => $"#{pull.Number} {pull.Title}";
    public string Name => name;
    public string Description => $"{name} · {Title}";
    public IRelayCommand OpenCommand { get; } = new RelayCommand(() => open(pull.Url));
    protected override DateTimeOffset? Timestamp => pull.CreatedAt;
}

public sealed class RepoRow(Repository repo, Action<string> open) : TimedRow
{
    public string Name => repo.Name;
    public bool Failed => repo.Build?.Failed == true;
    public int FailedPulls { get; } = repo.Pulls.Count(p => p.Build?.Failed == true);
    public bool HasFailedPulls => FailedPulls > 0;
    public string PullWarning => $"{FailedPulls} PR lỗi build";
    public bool HasError => repo.Error != null;
    public string Summary => repo.Error ?? $"{repo.TotalCount} PR đang mở";
    public string Description => $"{Name} · {Summary}" + (HasFailedPulls ? $" · {PullWarning}" : "");
    public string Symbol => repo.Build?.State switch
    {
        null => "–", "SUCCESS" => "✓", "FAILURE" or "ERROR" => "✕", _ => "●"
    };
    public string BuildLabel => HasError ? "Không đọc được build" : Symbol switch
    {
        "–" => "Chưa có build", "✓" => "Build đạt", "✕" => "Build lỗi", _ => "Build đang chạy"
    };
    public string BuildDescription => $"{Name} · {BuildLabel} · Mở chi tiết build";
    public IRelayCommand OpenCommand { get; } = new RelayCommand(() => open($"{repo.Url}/pulls"));
    public IRelayCommand OpenBuildCommand { get; } = new RelayCommand(() => open(repo.Build?.Url ?? $"{repo.Url}/actions"));
    protected override DateTimeOffset? Timestamp => repo.Build?.CommittedAt;
}

public sealed partial class RepoChoice(string name, Action<string> toggle) : ObservableObject
{
    public string Name => name;
    public IRelayCommand ToggleCommand { get; } = new RelayCommand(() => toggle(name));

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Description))]
    private bool _selected;
    [ObservableProperty] private bool _available;

    public string Description => (Selected ? "Bỏ chọn " : "Chọn ") + Name;
}
