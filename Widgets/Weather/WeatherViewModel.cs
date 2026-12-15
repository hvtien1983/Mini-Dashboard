using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Weather;

public sealed partial class WeatherViewModel : WidgetViewModelBase
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly HttpClient Http = CreateHttpClient();

    private static readonly IReadOnlyList<CityLocation> Cities = new[]
    {
        new CityLocation("Hà Nội", 21.0285, 105.8542),
        new CityLocation("TP.HCM", 10.8231, 106.6297),
        new CityLocation("Đà Nẵng", 16.0544, 108.2022),
        new CityLocation("Huế", 16.4637, 107.5909),
        new CityLocation("Cần Thơ", 10.0452, 105.7469),
        new CityLocation("Nha Trang", 12.2388, 109.1967),
        new CityLocation("Vũng Tàu", 10.3460, 107.0843),
        new CityLocation("Hà Giang", 22.8233, 104.9836),
        new CityLocation("Phú Quốc", 10.2167, 104.0000),
        new CityLocation("Buôn Ma Thuột", 12.6686, 108.0453),
    };

    private readonly WeatherSettings _settings;
    private readonly Dispatcher _dispatcher;
    private CancellationTokenSource? _cts;
    private DateTime? _lastFetchedUtc;
    private bool _isShown;

    public WeatherViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<WeatherSettings>();
        _dispatcher = System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        _lastFetchedUtc = _settings.LastFetchedUtc;

        var city = Cities.FirstOrDefault(c => c.Name == _settings.LocationName)
                   ?? Cities.First(c => Math.Abs(c.Latitude - _settings.Latitude) < 0.001 && Math.Abs(c.Longitude - _settings.Longitude) < 0.001);
        LocationName = city.Name;
        _settings.Latitude = city.Latitude;
        _settings.Longitude = city.Longitude;
        _settings.LocationName = city.Name;
        SelectedCity = city;
    }

    public IReadOnlyList<CityLocation> CitiesList => Cities;

    [ObservableProperty]
    private CityLocation _selectedCity;

    partial void OnSelectedCityChanged(CityLocation value)
    {
        if (value is null) return;
        _settings.Latitude = value.Latitude;
        _settings.Longitude = value.Longitude;
        _settings.LocationName = value.Name;
        LocationName = value.Name;
        SaveSettings(_settings);
        _ = FetchWeatherAsync();
    }

    public ObservableCollection<HourlyForecastItem> HourlyItems { get; } = [];

    public ObservableCollection<DailyForecastItem> DailyItems { get; } = [];

    [ObservableProperty]
    private string _locationName = "Hà Nội";

    [ObservableProperty]
    private double? _currentTemp;

    [ObservableProperty]
    private double? _feelsLike;

    [ObservableProperty]
    private double? _humidity;

    [ObservableProperty]
    private double? _windSpeed;

    [ObservableProperty]
    private int? _weatherCode;

    [ObservableProperty]
    private string _weatherDescription = "";

    [ObservableProperty]
    private string _weatherIcon = "";

    [ObservableProperty]
    private DateTime? _lastUpdated;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = "";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public override void OnShown()
    {
        _isShown = true;
        if (IsStale(DateTime.UtcNow))
            _ = FetchWeatherAsync();
    }

    public override void OnHidden()
    {
        _isShown = false;
        _cts?.Cancel();
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (!_isShown || IsLoading) return;
        if (IsStale(nowUtc))
            _ = FetchWeatherAsync();
    }

    [RelayCommand]
    private async Task Refresh() => await FetchWeatherAsync();

    private async Task FetchWeatherAsync()
    {
        if (IsLoading) return;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var myCts = _cts;
        var ct = myCts.Token;

        try
        {
            IsLoading = true;
            ErrorMessage = "";

            string url = string.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}" +
                "&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m" +
                "&hourly=temperature_2m,weather_code" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min" +
                "&timezone=auto&forecast_days=7",
                _settings.Latitude, _settings.Longitude);

            string json = await Http.GetStringAsync(url, ct).ConfigureAwait(false);
            if (ct.IsCancellationRequested) return;

            var dto = JsonSerializer.Deserialize<WeatherApiResponse>(json, JsonOptions);
            if (dto?.Current is null)
                throw new InvalidDataException("Dữ liệu thời tiết không hợp lệ.");

            await _dispatcher.InvokeAsync(() =>
            {
                if (!ct.IsCancellationRequested)
                    Apply(dto);
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            try
            {
                await _dispatcher.InvokeAsync(() =>
                {
                    if (!ct.IsCancellationRequested)
                        ErrorMessage = $"Không tải được thời tiết: {ex.Message}";
                });
            }
            catch
            {
            }
        }
        finally
        {
            try
            {
                await _dispatcher.InvokeAsync(() =>
                {
                    if (ReferenceEquals(_cts, myCts))
                        IsLoading = false;
                });
            }
            catch
            {
            }
        }
    }

    private void Apply(WeatherApiResponse dto)
    {
        var current = dto.Current!;
        var (description, icon) = Describe(current.WeatherCode ?? -1);

        WeatherCode = current.WeatherCode;
        WeatherDescription = description;
        WeatherIcon = icon;
        CurrentTemp = current.Temperature2m;
        FeelsLike = current.ApparentTemperature;
        Humidity = current.RelativeHumidity2m;
        WindSpeed = current.WindSpeed10m;

        HourlyItems.Clear();
        foreach (var item in BuildHourlyItems(dto))
            HourlyItems.Add(item);

        DailyItems.Clear();
        foreach (var item in BuildDailyItems(dto))
            DailyItems.Add(item);

        _lastFetchedUtc = DateTime.UtcNow;
        _settings.LastFetchedUtc = _lastFetchedUtc;
        LastUpdated = DateTime.Now;
        ErrorMessage = "";
        SaveSettings(_settings);
    }

    private bool IsStale(DateTime nowUtc)
    {
        if (HourlyItems.Count == 0 && DailyItems.Count == 0) return true;
        if (_lastFetchedUtc is null) return true;
        return nowUtc - _lastFetchedUtc.Value >= RefreshInterval;
    }

    private static List<HourlyForecastItem> BuildHourlyItems(WeatherApiResponse dto)
    {
        var items = new List<HourlyForecastItem>();
        var hourly = dto.Hourly;
        if (hourly is null || hourly.Time.Count == 0) return items;

        int startIndex = 0;
        if (TryParseApiTime(dto.Current?.Time, out var currentTime))
        {
            var currentHour = new DateTime(currentTime.Year, currentTime.Month, currentTime.Day, currentTime.Hour, 0, 0);
            int found = hourly.Time.FindIndex(t => TryParseApiTime(t, out var time) && time >= currentHour);
            if (found >= 0) startIndex = found;
        }

        int end = Math.Min(hourly.Time.Count, startIndex + 24);
        for (int i = startIndex; i < end; i++)
        {
            if (!TryParseApiTime(hourly.Time[i], out var time)) continue;

            int? code = i < hourly.WeatherCode.Count ? hourly.WeatherCode[i] : null;
            var (description, icon) = Describe(code ?? -1);
            items.Add(new HourlyForecastItem
            {
                Time = time,
                HourText = time.ToString("HH:mm", CultureInfo.InvariantCulture),
                Temperature = i < hourly.Temperature2m.Count ? hourly.Temperature2m[i] : null,
                WeatherCode = code,
                WeatherDescription = description,
                WeatherIcon = icon
            });
        }

        return items;
    }

    private static List<DailyForecastItem> BuildDailyItems(WeatherApiResponse dto)
    {
        var items = new List<DailyForecastItem>();
        var daily = dto.Daily;
        if (daily is null) return items;

        for (int i = 0; i < daily.Time.Count; i++)
        {
            if (!TryParseApiTime(daily.Time[i], out var date)) continue;

            int? code = i < daily.WeatherCode.Count ? daily.WeatherCode[i] : null;
            var (description, icon) = Describe(code ?? -1);
            string dayText = date.ToString("dddd", Vi);
            if (dayText.Length > 0)
                dayText = char.ToUpperInvariant(dayText[0]) + dayText[1..];

            items.Add(new DailyForecastItem
            {
                Date = date,
                DayText = dayText,
                DateText = date.ToString("dd/MM", CultureInfo.InvariantCulture),
                TemperatureMax = i < daily.Temperature2mMax.Count ? daily.Temperature2mMax[i] : null,
                TemperatureMin = i < daily.Temperature2mMin.Count ? daily.Temperature2mMin[i] : null,
                WeatherCode = code,
                WeatherDescription = description,
                WeatherIcon = icon
            });
        }

        return items;
    }

    private static bool TryParseApiTime(string? value, out DateTime result)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }

    private static (string Description, string Icon) Describe(int weatherCode) => weatherCode switch
    {
        0 => ("Trời nắng", "☀️"),
        1 => ("Ít mây", "🌤️"),
        2 => ("Có mây", "⛅"),
        3 => ("Nhiều mây", "☁️"),
        45 => ("Sương mù", "🌫️"),
        48 => ("Sương mù", "🌫️"),
        51 => ("Mưa phùn nhẹ", "🌧️"),
        53 => ("Mưa phùn", "🌧️"),
        55 => ("Mưa phùn dày", "🌧️"),
        56 => ("Mưa băng nhẹ", "🌧️"),
        57 => ("Mưa băng", "🌧️"),
        61 => ("Mưa nhẹ", "🌧️"),
        63 => ("Mưa vừa", "🌧️"),
        65 => ("Mưa to", "🌧️"),
        66 => ("Mưa băng nhẹ", "🌧️"),
        67 => ("Mưa băng", "🌧️"),
        71 => ("Tuyết nhẹ", "❄️"),
        73 => ("Tuyết vừa", "❄️"),
        75 => ("Tuyết dày", "❄️"),
        77 => ("Hạt tuyết", "❄️"),
        80 => ("Mưa rào nhẹ", "🌦️"),
        81 => ("Mưa rào", "🌦️"),
        82 => ("Mưa rào lớn", "🌦️"),
        85 => ("Mưa tuyết nhẹ", "🌨️"),
        86 => ("Mưa tuyết", "🌨️"),
        95 => ("Dông", "⛈️"),
        96 => ("Dông, mưa đá nhẹ", "⛈️"),
        99 => ("Dông, mưa đá", "⛈️"),
        _ => ("Không rõ", "🌡️")
    };

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MiniDashboard/1.0");
        return client;
    }

    public override void Dispose()
    {
        _isShown = false;
        _cts?.Cancel();
        _cts?.Dispose();
        base.Dispose();
    }
}
