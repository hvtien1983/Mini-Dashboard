using System.Text.Json.Serialization;

namespace MiniDashboard.Widgets.Weather;

public sealed record CityLocation(string Name, double Latitude, double Longitude);

public sealed class WeatherApiResponse
{
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }

    [JsonPropertyName("current")]
    public WeatherCurrentDto? Current { get; set; }

    [JsonPropertyName("hourly")]
    public WeatherHourlyDto? Hourly { get; set; }

    [JsonPropertyName("daily")]
    public WeatherDailyDto? Daily { get; set; }
}

public sealed class WeatherCurrentDto
{
    [JsonPropertyName("time")]
    public string? Time { get; set; }

    [JsonPropertyName("temperature_2m")]
    public double? Temperature2m { get; set; }

    [JsonPropertyName("relative_humidity_2m")]
    public double? RelativeHumidity2m { get; set; }

    [JsonPropertyName("apparent_temperature")]
    public double? ApparentTemperature { get; set; }

    [JsonPropertyName("weather_code")]
    public int? WeatherCode { get; set; }

    [JsonPropertyName("wind_speed_10m")]
    public double? WindSpeed10m { get; set; }
}

public sealed class WeatherHourlyDto
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = [];

    [JsonPropertyName("temperature_2m")]
    public List<double?> Temperature2m { get; set; } = [];

    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; set; } = [];
}

public sealed class WeatherDailyDto
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = [];

    [JsonPropertyName("weather_code")]
    public List<int?> WeatherCode { get; set; } = [];

    [JsonPropertyName("temperature_2m_max")]
    public List<double?> Temperature2mMax { get; set; } = [];

    [JsonPropertyName("temperature_2m_min")]
    public List<double?> Temperature2mMin { get; set; } = [];
}

public sealed class HourlyForecastItem
{
    public DateTime Time { get; init; }
    public string HourText { get; init; } = "";
    public double? Temperature { get; init; }
    public int? WeatherCode { get; init; }
    public string WeatherDescription { get; init; } = "";
    public string WeatherIcon { get; init; } = "";
}

public sealed class DailyForecastItem
{
    public DateTime Date { get; init; }
    public string DayText { get; init; } = "";
    public string DateText { get; init; } = "";
    public double? TemperatureMax { get; init; }
    public double? TemperatureMin { get; init; }
    public int? WeatherCode { get; init; }
    public string WeatherDescription { get; init; } = "";
    public string WeatherIcon { get; init; } = "";
}
