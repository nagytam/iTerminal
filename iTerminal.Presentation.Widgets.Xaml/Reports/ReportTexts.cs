using System.Globalization;
using iConsole.Localization;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.AirQuality;
using iTerminal.Presentation.Widgets.Services.Alarms;
using iTerminal.Presentation.Widgets.Services.Alerts;
using iTerminal.Presentation.Widgets.Services.Geo;
using iTerminal.Presentation.Widgets.Services.Quakes;
using iTerminal.Presentation.Widgets.Services.Sky;
using iTerminal.Presentation.Widgets.Services.Weather;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Reports;

/// <summary>
/// The text of each report, built on the home place: the sun and moon, the earthquakes, the Swiss warnings and the air quality.
/// Each returns a load function for a <see cref="Dialogs.ReportDialog"/>. A report needs a home place, so with none it says how to set one.
/// </summary>
internal static class ReportTexts
{
    /// <summary>The smallest magnitude the earthquake list shows; the alarm's own threshold is separate.</summary>
    private const double ListMinMagnitude = 2.5;

    private const int MaxListedQuakes = 25;

    public static Func<CancellationToken, Task<string>> SunAndMoon(IServiceProvider services) => _ =>
    {
        var home = services.GetRequiredService<IForecastService>().Home;
        return Task.FromResult(home is null ? NoHome() : SunAndMoonText(home, DateTimeOffset.UtcNow));
    };

    public static Func<CancellationToken, Task<string>> Earthquakes(IServiceProvider services) => async cancellationToken =>
    {
        var home = services.GetRequiredService<IForecastService>().Home;
        if (home is null)
        {
            return NoHome();
        }

        var events = await services.GetRequiredService<IEarthquakeProvider>().FetchDayAsync(cancellationToken);
        var place = new GeoPoint(home.Latitude, home.Longitude);
        var radius = AlarmSettings.DefaultRadiusKm;
        var near = UsgsEarthquakeProvider.Near(events, place, radius, ListMinMagnitude);
        return QuakeText(home, radius, near);
    };

    public static Func<CancellationToken, Task<string>> SwissWarnings(IServiceProvider services) => async cancellationToken =>
    {
        var home = services.GetRequiredService<IForecastService>().Home;
        if (home is null)
        {
            return NoHome();
        }

        var warnings = await services.GetRequiredService<ISwissWarningProvider>().FetchAsync(cancellationToken);
        var place = new GeoPoint(home.Latitude, home.Longitude);
        var now = DateTimeOffset.UtcNow;
        var over = warnings.Where(warning => warning.IsActive(now) && warning.Covers(place))
            .OrderByDescending(warning => warning.IsSevere)
            .ThenBy(warning => warning.Expires)
            .ToList();
        return WarningsText(home, over);
    };

    public static Func<CancellationToken, Task<string>> AirQuality(IServiceProvider services) => async cancellationToken =>
    {
        var home = services.GetRequiredService<IForecastService>().Home;
        if (home is null)
        {
            return NoHome();
        }

        var reading = await services.GetRequiredService<IAirQualityProvider>().FetchAsync(home.Latitude, home.Longitude, cancellationToken);
        return AirText(home, reading);
    };

    /// <summary>Today's sunrise and sunset at the home place, the phase of the moon, and its next new and full moon.</summary>
    internal static string SunAndMoonText(SavedPlace home, DateTimeOffset nowUtc)
    {
        var zone = PlaceTime.Zone(home.Timezone);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, zone).DateTime);
        var sun = SunMoonCalculator.Sun(today, home.Latitude, home.Longitude);
        var moon = SunMoonCalculator.Moon(nowUtc.UtcDateTime);
        var lines = new List<string>
        {
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.Today", "Today in {0}"), home.Name),
            string.Empty,
        };

        if (sun.Sunrise is { } sunrise && sun.Sunset is { } sunset)
        {
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.Sunrise", "Sunrise {0}"), LocalTime(sunrise, zone)));
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.Sunset", "Sunset {0}"), LocalTime(sunset, zone)));
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.DayLength", "Day length {0}"), (sunset - sunrise).ToString(@"h\:mm", CultureInfo.CurrentCulture)));
        }
        else
        {
            lines.Add(UiText.Get(sun.PolarNight ? "Sky.NoSunrise" : "Sky.NoSunset", sun.PolarNight ? "The sun does not rise today." : "The sun does not set today."));
        }

        lines.Add(string.Empty);
        lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.Moon", "Moon: {0}, {1}% lit"), PhaseName(moon.Phase), Math.Round(moon.Illumination * 100).ToString("0", CultureInfo.InvariantCulture)));
        lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.NextNew", "Next new moon {0}"), LocalDate(moon.NextNewUtc, zone)));
        lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.NextFull", "Next full moon {0}"), LocalDate(moon.NextFullUtc, zone)));
        lines.Add(string.Empty);
        lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Sky.Approximate", "Times are local to {0}. Moon dates are accurate to about half a day."), zone.Id));
        return string.Join(Environment.NewLine, lines);
    }

    internal static string QuakeText(SavedPlace home, double radiusKm, IReadOnlyList<Earthquake> quakes)
    {
        var zone = PlaceTime.Zone(home.Timezone);
        var lines = new List<string>
        {
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Quake.Summary", "Earthquakes of the last 24 hours within {0} km of {1}"), radiusKm.ToString("0", CultureInfo.InvariantCulture), home.Name),
            string.Empty,
        };
        if (quakes.Count == 0)
        {
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Quake.None", "No earthquake in the last 24 hours within {0} km of {1}."), radiusKm.ToString("0", CultureInfo.InvariantCulture), home.Name));
        }

        var place = new GeoPoint(home.Latitude, home.Longitude);
        foreach (var quake in quakes.Take(MaxListedQuakes))
        {
            var distance = GeoMath.DistanceKm(place, quake.Location).ToString("0", CultureInfo.InvariantCulture);
            lines.Add($"M {quake.Magnitude.ToString("0.0", CultureInfo.InvariantCulture),-4} {distance,5} km  {LocalTime(quake.Time, zone),-16}  {quake.Place}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    internal static string WarningsText(SavedPlace home, IReadOnlyList<SwissWarning> warnings)
    {
        var zone = PlaceTime.Zone(home.Timezone);
        var lines = new List<string>
        {
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Alerts.Summary", "Official warnings over {0}"), home.Name),
            string.Empty,
        };
        if (warnings.Count == 0)
        {
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Alerts.None", "No warning covers {0} now."), home.Name));
        }

        foreach (var warning in warnings)
        {
            var until = warning.Expires is { } expires ? LocalTime(expires, zone) : "-";
            lines.Add(string.Format(CultureInfo.CurrentCulture, UiText.Get("Alerts.Line", "{0}: {1}, until {2}"), warning.Severity, warning.Event, until));
            lines.Add($"    {warning.Area}");
        }

        lines.Add(string.Empty);
        lines.Add(UiText.Get("Alerts.Source", "Source: MeteoAlarm, with MeteoSwiss's warnings. The feed is in English."));
        return string.Join(Environment.NewLine, lines);
    }

    internal static string AirText(SavedPlace home, AirQualityReading reading)
    {
        var aqi = AirQualityScale.AqiBandOf(reading.EuropeanAqi);
        var uvNow = AirQualityScale.UvBandOf(reading.UvIndexNow);
        var uvPeak = AirQualityScale.UvBandOf(reading.UvIndexPeakToday);
        return string.Join(Environment.NewLine,
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.Summary", "Air quality and UV at {0}"), home.Name),
            string.Empty,
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.European", "European AQI {0}: {1}"), Round(reading.EuropeanAqi), AqiName(aqi)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.Us", "US AQI {0}"), Round(reading.UsAqi)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.Particles", "PM2.5 {0} µg/m³, PM10 {1} µg/m³"), Round(reading.Pm25), Round(reading.Pm10)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.Gases", "Ozone {0} µg/m³, nitrogen dioxide {1} µg/m³"), Round(reading.Ozone), Round(reading.NitrogenDioxide)),
            string.Empty,
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.UvNow", "UV index now {0}: {1}"), Round(reading.UvIndexNow), UvName(uvNow)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("AirQuality.UvPeak", "UV index peak today {0}: {1}"), Round(reading.UvIndexPeakToday), UvName(uvPeak)));
    }

    private static string NoHome() => UiText.Get("Report.NoHome", "Set a home place first: open Tools > Weather, find a place and press H.");

    private static string Round(double value) => value.ToString("0", CultureInfo.InvariantCulture);

    private static string LocalTime(DateTimeOffset time, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(time, zone).ToString("HH:mm", CultureInfo.CurrentCulture);

    private static string LocalDate(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)), zone).ToString("d MMM", CultureInfo.CurrentCulture);

    private static string PhaseName(MoonPhaseName phase) => phase switch
    {
        MoonPhaseName.New => UiText.Get("Moon.New", "New moon"),
        MoonPhaseName.WaxingCrescent => UiText.Get("Moon.WaxingCrescent", "Waxing crescent"),
        MoonPhaseName.FirstQuarter => UiText.Get("Moon.FirstQuarter", "First quarter"),
        MoonPhaseName.WaxingGibbous => UiText.Get("Moon.WaxingGibbous", "Waxing gibbous"),
        MoonPhaseName.Full => UiText.Get("Moon.Full", "Full moon"),
        MoonPhaseName.WaningGibbous => UiText.Get("Moon.WaningGibbous", "Waning gibbous"),
        MoonPhaseName.LastQuarter => UiText.Get("Moon.LastQuarter", "Last quarter"),
        _ => UiText.Get("Moon.WaningCrescent", "Waning crescent"),
    };

    private static string AqiName(AqiBand band) => band switch
    {
        AqiBand.Good => UiText.Get("Aqi.Good", "good"),
        AqiBand.Fair => UiText.Get("Aqi.Fair", "fair"),
        AqiBand.Moderate => UiText.Get("Aqi.Moderate", "moderate"),
        AqiBand.Poor => UiText.Get("Aqi.Poor", "poor"),
        AqiBand.VeryPoor => UiText.Get("Aqi.VeryPoor", "very poor"),
        _ => UiText.Get("Aqi.ExtremelyPoor", "extremely poor"),
    };

    private static string UvName(UvBand band) => band switch
    {
        UvBand.Low => UiText.Get("Uv.Low", "low"),
        UvBand.Moderate => UiText.Get("Uv.Moderate", "moderate"),
        UvBand.High => UiText.Get("Uv.High", "high"),
        UvBand.VeryHigh => UiText.Get("Uv.VeryHigh", "very high"),
        _ => UiText.Get("Uv.Extreme", "extreme"),
    };
}
