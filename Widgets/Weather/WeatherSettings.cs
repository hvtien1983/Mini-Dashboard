namespace MiniDashboard.Widgets.Weather;

public sealed class WeatherSettings
{
    public double Latitude { get; set; } = 21.0285;
    public double Longitude { get; set; } = 105.8542;
    public string LocationName { get; set; } = "Hà Nội";
    public DateTime? LastFetchedUtc { get; set; }
}
