using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.KoiPond;

public sealed partial class KoiPondViewModel : WidgetViewModelBase
{
    private const double PondWidth = 298;
    private const double PondHeight = 156;
    private const double FishDisplaySize = 54;
    private const double FrameIntervalSeconds = 0.14;
    private const double TurnDurationSeconds = 0.56;

    private readonly KoiPondSettings _settings;
    private readonly DispatcherTimer _timer;
    private bool _isShown;
    private DateTime _lastUtc;
    private double _boostSeconds;

    public KoiPondViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<KoiPondSettings>();
        _fishCount = Math.Clamp(_settings.FishCount, 1, 3);
        _moodHappiness = Math.Clamp(_settings.MoodHappiness, 0, 100);

        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Background, OnTimerTick, Dispatcher.CurrentDispatcher);
        _timer.Stop();

        RebuildFishes();
    }

    public ObservableCollection<KoiFishItem> Fishes { get; } = [];

    [ObservableProperty]
    private int _fishCount;

    [ObservableProperty]
    private int _moodHappiness;

    [ObservableProperty]
    private string _statusText = "Hồ yên tĩnh";

    public override void OnShown()
    {
        _isShown = true;
        _lastUtc = DateTime.UtcNow;
        StatusText = _boostSeconds > 0 ? "Cá đang bơi hào hứng" : "Đang bơi";
        if (!_timer.IsEnabled)
            _timer.Start();
    }

    public override void OnHidden()
    {
        _isShown = false;
        _timer.Stop();
        _boostSeconds = 0;
        StatusText = "Đã tạm dừng";
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (!_isShown) return;
        Step(0.25);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!_isShown) return;

        var now = DateTime.UtcNow;
        double dt = _lastUtc == default ? 0.033 : (now - _lastUtc).TotalSeconds;
        _lastUtc = now;
        Step(Math.Clamp(dt, 0.005, 0.1));
    }

    public void Step(double deltaSeconds)
    {
        if (deltaSeconds <= 0) return;

        if (_boostSeconds > 0)
        {
            _boostSeconds = Math.Max(0, _boostSeconds - deltaSeconds);
            if (_boostSeconds == 0)
                StatusText = "Đang bơi";
        }

        double speedMul = _boostSeconds > 0 ? 1.55 : 1.0;
        double minX = 6;
        double maxX = Math.Max(minX + 10, PondWidth - FishDisplaySize - 6);
        double minY = 6;
        double maxY = Math.Max(minY + 10, PondHeight - FishDisplaySize - 6);

        int swimStart = Math.Max(0, _settings.SwimStartIndex);
        int swimCount = Math.Max(1, _settings.SwimFrameCount);
        int turnStart = Math.Max(0, _settings.TurnStartIndex);
        int turnCount = Math.Max(1, _settings.TurnFrameCount);

        foreach (var fish in Fishes)
        {
            fish.SwimPhase += deltaSeconds * 5.0 * speedMul;

            if (!fish.IsTurning)
            {
                fish.X = Math.Clamp(fish.X + fish.DirectionX * fish.Speed * speedMul * deltaSeconds, minX, maxX);
                fish.Y = Math.Clamp(fish.Y + Math.Sin(fish.SwimPhase) * 7.0 * deltaSeconds, minY, maxY);

                if ((fish.DirectionX > 0 && fish.X >= maxX) ||
                    (fish.DirectionX < 0 && fish.X <= minX))
                {
                    fish.IsTurning = true;
                    fish.TurnTimer = 0;
                    fish.FrameTimer = 0;
                    fish.FrameIndex = turnStart;
                }
                else
                {
                    fish.FrameTimer += deltaSeconds * speedMul;
                    if (fish.FrameTimer >= FrameIntervalSeconds)
                    {
                        fish.FrameTimer -= FrameIntervalSeconds;
                        int offset = ((fish.FrameIndex - swimStart) + 1) % swimCount;
                        fish.FrameIndex = swimStart + Math.Max(0, offset);
                    }
                }
            }
            else
            {
                fish.TurnTimer += deltaSeconds * speedMul;
                fish.FrameTimer += deltaSeconds * speedMul;

                if (fish.FrameTimer >= FrameIntervalSeconds)
                {
                    fish.FrameTimer -= FrameIntervalSeconds;
                    int nextOffset = Math.Min(turnCount - 1, (fish.FrameIndex - turnStart) + 1);
                    fish.FrameIndex = turnStart + Math.Max(0, nextOffset);
                }

                if (fish.TurnTimer >= TurnDurationSeconds)
                {
                    fish.IsTurning = false;
                    fish.DirectionX *= -1;
                    fish.TurnTimer = 0;
                    fish.FrameTimer = 0;
                    fish.FrameIndex = swimStart;
                }
            }
        }
    }

    [RelayCommand]
    private void FeedFish()
    {
        MoodHappiness = Math.Clamp(MoodHappiness + 10, 0, 100);
        _boostSeconds = 6.0;
        StatusText = "Vừa thả mồi · Cá bơi nhanh";

        _settings.MoodHappiness = MoodHappiness;
        SaveSettings(_settings);
    }

    [RelayCommand]
    private void CycleFishCount()
    {
        FishCount = FishCount >= 3 ? 1 : FishCount + 1;
        _settings.FishCount = FishCount;
        SaveSettings(_settings);
        RebuildFishes();
    }

    private void RebuildFishes()
    {
        Fishes.Clear();

        int swimStart = Math.Max(0, _settings.SwimStartIndex);
        int cols = Math.Max(1, _settings.Columns);
        int rows = Math.Max(1, _settings.Rows);

        var red = TryLoad(_settings.RedKoiSheetUri);
        var gold = TryLoad(_settings.GoldKoiSheetUri);
        var black = TryLoad(_settings.BlackKoiSheetUri);

        KoiFishItem[] all =
        [
            new KoiFishItem("Kohaku", red, cols, rows, 18, 12, _settings.SwimSpeed, 1, swimStart),
            new KoiFishItem("Yamabuki", gold, cols, rows, 132, 52, _settings.SwimSpeed * 0.88, -1, swimStart),
            new KoiFishItem("Showa", black, cols, rows, 68, 92, _settings.SwimSpeed * 0.95, 1, swimStart)
        ];

        int count = Math.Clamp(FishCount, 1, all.Length);
        for (int i = 0; i < count; i++)
            Fishes.Add(all[i]);
    }

    private static BitmapImage? TryLoad(string uriText)
    {
        if (string.IsNullOrWhiteSpace(uriText) || !Uri.TryCreate(uriText, UriKind.RelativeOrAbsolute, out var uri))
            return null;

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = uri;
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public override void Dispose()
    {
        _timer.Stop();
        base.Dispose();
    }
}