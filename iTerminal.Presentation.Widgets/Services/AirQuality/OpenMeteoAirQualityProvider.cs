namespace iTerminal.Presentation.Widgets.Services.AirQuality;

/// <summary>
/// Open-Meteo's air-quality API for the current readings, and its forecast API for the day's peak UV index. Both need no key, and the
/// place's own time zone decides which day is "today".
/// </summary>
public sealed class OpenMeteoAirQualityProvider : IAirQualityProvider
{
    private const string AirUrl = "https://air-quality-api.open-meteo.com/v1/air-quality";
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";

    private static readonly HttpClient SharedClient = CreateClient();

    private readonly HttpClient _client;

    public OpenMeteoAirQualityProvider()
        : this(SharedClient)
    {
    }

    internal OpenMeteoAirQualityProvider(HttpClient client)
    {
        _client = client;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("iTerminal");
        return client;
    }

    public async Task<AirQualityReading> FetchAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var coordinates = FormattableString.Invariant($"latitude={latitude}&longitude={longitude}");
        var air = await GetAsync($"{AirUrl}?{coordinates}&current=european_aqi,us_aqi,pm2_5,pm10,ozone,nitrogen_dioxide,uv_index&timezone=auto", cancellationToken);
        var uv = await GetAsync($"{ForecastUrl}?{coordinates}&daily=uv_index_max&forecast_days=1&timezone=auto", cancellationToken);
        var current = AirQualityScale.ParseCurrent(air);
        return new AirQualityReading(
            current.EuropeanAqi,
            current.UsAqi,
            current.Pm25,
            current.Pm10,
            current.Ozone,
            current.NitrogenDioxide,
            current.UvNow,
            AirQualityScale.ParsePeakUv(uv));
    }

    private async Task<string> GetAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await _client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
}
