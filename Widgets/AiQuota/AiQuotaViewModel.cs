using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.AiQuota;

public sealed partial class AiQuotaViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private bool _isShown;

    public AiQuotaViewModel(WidgetInstance instance, ClaudeQuotaSource claude, CodexQuotaSource codex) : base(instance)
    {
        Claude = new QuotaProviderViewModel(claude) { IsVisible = Settings.GetBool(AiQuotaDefinition.ShowClaude) };
        Codex = new QuotaProviderViewModel(codex) { IsVisible = Settings.GetBool(AiQuotaDefinition.ShowCodex) };
        Providers = [Claude, Codex];
    }

    private QuotaProviderViewModel Claude { get; }
    private QuotaProviderViewModel Codex { get; }

    public IReadOnlyList<QuotaProviderViewModel> Providers { get; }

    public bool HasNoProvider => Providers.All(p => !p.IsVisible);

    public override void OnShown()
    {
        _isShown = true;
        Update(DateTime.UtcNow);
    }

    public override void OnHidden()
    {
        _isShown = false;
        foreach (var provider in Providers) provider.Cancel();
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (_isShown) Update(nowUtc);
    }

    protected override void OnSettingChanged(string name)
    {
        Claude.IsVisible = Settings.GetBool(AiQuotaDefinition.ShowClaude);
        Codex.IsVisible = Settings.GetBool(AiQuotaDefinition.ShowCodex);
        OnPropertyChanged(nameof(HasNoProvider));
        if (_isShown) Update(DateTime.UtcNow);
    }

    [RelayCommand]
    private void Refresh()
    {
        foreach (var provider in Providers.Where(p => p.IsVisible)) _ = FetchAsync(provider);
    }

    private void Update(DateTime nowUtc)
    {
        var period = TimeSpan.FromMinutes(Settings.GetNumber(AiQuotaDefinition.RefreshMinutes));
        bool showLeft = Settings.GetText(AiQuotaDefinition.Display) == AiQuotaDefinition.DisplayLeft;
        double warnPercent = Settings.GetNumber(AiQuotaDefinition.WarnPercent);
        foreach (var provider in Providers)
        {
            if (!provider.IsVisible) { provider.Cancel(); continue; }
            foreach (var window in provider.Windows) window.Update(nowUtc, showLeft, warnPercent);
            if (provider.IsStale(nowUtc, period)) _ = FetchAsync(provider);
        }
    }

    private async Task FetchAsync(QuotaProviderViewModel provider)
    {
        await provider.FetchAsync();
        if (_isShown) Update(DateTime.UtcNow);   // điền số ngay, không chờ nhịp tick sau
    }

    protected override void OnDispose() => OnHidden();
}

/// <summary>Một AI trên widget. Mỗi AI tải riêng: một bên lỗi thì bên kia vẫn hiện. Chỉ dùng trên luồng giao diện.</summary>
public sealed partial class QuotaProviderViewModel(IQuotaSource source) : ObservableObject
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);

    private CancellationTokenSource? _cts;
    private DateTime? _fetchedUtc;
    private DateTime? _retryAfterUtc;

    public string Name => source.Name;

    public ObservableCollection<QuotaWindowViewModel> Windows { get; } = [];

    [ObservableProperty] private bool _isVisible;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _updatedText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = "";

    public bool HasError => ErrorMessage.Length > 0;

    public bool IsStale(DateTime nowUtc, TimeSpan period)
    {
        if (IsLoading || nowUtc < _retryAfterUtc) return false;
        if (_fetchedUtc is not { } fetched || nowUtc - fetched >= period) return true;
        // Có khung vừa mở lại sau lần tải trước: số đang hiện đã cũ
        return nowUtc - fetched >= RetryDelay && Windows.Any(w => w.ResetsAtUtc is { } reset && reset > fetched && reset <= nowUtc);
    }

    public void Cancel()
    {
        _cts?.Cancel();
        _cts = null;
        IsLoading = false;
    }

    public async Task FetchAsync()
    {
        if (IsLoading) return;
        using var cts = new CancellationTokenSource();
        _cts = cts;
        IsLoading = true;
        try
        {
            var windows = await source.ReadAsync(cts.Token);
            if (cts.IsCancellationRequested) return;

            Windows.Clear();
            foreach (var window in windows) Windows.Add(new QuotaWindowViewModel(window));
            _fetchedUtc = DateTime.UtcNow;
            _retryAfterUtc = null;
            UpdatedText = $"Cập nhật {DateTime.Now:HH:mm}";
            ErrorMessage = "";
        }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested) return;
            ErrorMessage = ex is QuotaException ? ex.Message : "Không đọc được hạn mức.";
            _retryAfterUtc = DateTime.UtcNow + RetryDelay;
        }
        finally
        {
            // Đã bị huỷ thì _cts có thể là của lần tải mới hơn
            if (ReferenceEquals(_cts, cts))
            {
                _cts = null;
                IsLoading = false;
            }
        }
    }
}

public sealed partial class QuotaWindowViewModel(QuotaWindow window) : ObservableObject
{
    public string Label => window.Label;
    public DateTime? ResetsAtUtc => window.ResetsAt?.UtcDateTime;

    [ObservableProperty] private double _percent;
    [ObservableProperty] private string _percentText = "";
    [ObservableProperty] private string _resetText = "";
    [ObservableProperty] private string _resetTip = "";
    [ObservableProperty] private bool _isWarning;

    /// <summary>Gọi mỗi giây; giá trị không đổi thì giao diện không vẽ lại.</summary>
    public void Update(DateTime nowUtc, bool showLeft, double warnPercent)
    {
        double used = Math.Clamp(window.UsedPercent, 0, 100);
        Percent = showLeft ? 100 - used : used;
        PercentText = showLeft ? $"còn {Percent:0}%" : $"{Percent:0}%";
        IsWarning = used >= warnPercent;
        ResetText = ResetsAtUtc is { } reset ? DescribeReset(reset - nowUtc) : "";
        ResetTip = ResetsAtUtc is { } at ? $"Làm mới lúc {at.ToLocalTime():HH:mm dd/MM}" : "";
    }

    private static string DescribeReset(TimeSpan left)
    {
        if (left <= TimeSpan.Zero) return "đã làm mới";
        var minutes = (int)Math.Ceiling(left.TotalMinutes);
        return "làm mới sau " + minutes switch
        {
            >= 1440 => $"{minutes / 1440} ngày {minutes % 1440 / 60} giờ",
            >= 60 => $"{minutes / 60} giờ {minutes % 60} phút",
            _ => $"{minutes} phút",
        };
    }
}
