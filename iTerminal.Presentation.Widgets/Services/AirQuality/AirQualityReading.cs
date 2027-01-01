using System.Globalization;
using System.Text.Json;

namespace iTerminal.Presentation.Widgets.Services.AirQuality;

/// <summary>The air and the UV index at one place, now and at the day's peak UV.</summary>
public sealed record AirQualityReading(
    double EuropeanAqi,
    double UsAqi,
    double Pm25,
    double Pm10,
    double Ozone,
    double NitrogenDioxide,
    double UvIndexNow,
    double UvIndexPeakToday);

/// <summary>The European air-quality band of an index value, from the European Environment Agency's scale.</summary>
public enum AqiBand
{
    Good,
    Fair,
    Moderate,
    Poor,
    VeryPoor,
    ExtremelyPoor,
}

/// <summary>The UV index band, from the WHO scale.</summary>
public enum UvBand
{
    Low,
    Moderate,
    High,
    VeryHigh,
    Extreme,
}

/// <summary>Where the air quality and UV index come from. Async: each call is a network round trip.</summary>
public interface IAirQualityProvider
{
    Task<AirQualityReading> FetchAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}

/// <summary>The band of the readings, and the parsing of Open-Meteo's air-quality and forecast responses.</summary>
public static class AirQualityScale
{
    public static AqiBand AqiBandOf(double europeanAqi) => europeanAqi switch
    {
        <= 20 => AqiBand.Good,
        <= 40 => AqiBand.Fair,
        <= 60 => AqiBand.Moderate,
        <= 80 => AqiBand.Poor,
        <= 100 => AqiBand.VeryPoor,
        _ => AqiBand.ExtremelyPoor,
    };

    public static UvBand UvBandOf(double uvIndex) => uvIndex switch
    {
        < 3 => UvBand.Low,
        < 6 => UvBand.Moderate,
        < 8 => UvBand.High,
        < 11 => UvBand.VeryHigh,
        _ => UvBand.Extreme,
    };

    /// <summary>The air-quality response's current values.</summary>
    internal static (double EuropeanAqi, double UsAqi, double Pm25, double Pm10, double Ozone, double NitrogenDioxide, double UvNow) ParseCurrent(string json)
    {
        using var document = JsonDocument.Parse(json);
        var current = document.RootElement.GetProperty("current");
        return (
            Number(current, "european_aqi"),
            Number(current, "us_aqi"),
            Number(current, "pm2_5"),
            Number(current, "pm10"),
            Number(current, "ozone"),
            Number(current, "nitrogen_dioxide"),
            Number(current, "uv_index"));
    }

    /// <summary>The forecast response's peak UV index of today, the first day it lists.</summary>
    internal static double ParsePeakUv(string json)
    {
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement.GetProperty("daily").GetProperty("uv_index_max");
        return values.GetArrayLength() > 0 && values[0].ValueKind == JsonValueKind.Number ? values[0].GetDouble() : 0;
    }

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0;
}
