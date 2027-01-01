using iTerminal.Presentation.Widgets.Services.AirQuality;
using iTerminal.Presentation.Widgets.Services.Alerts;
using iTerminal.Presentation.Widgets.Services.Quakes;

namespace iTerminal.Xaml.Test;

/// <summary>
/// Stand-ins for the feeds of the sun-and-moon, quake, Swiss warning and air-quality widgets. Their alarms and reports would otherwise read
/// the USGS, MeteoAlarm and Open-Meteo, so the suite's home place is empty and these feeds report nothing.
/// </summary>
public sealed class FakeEarthquakes : IEarthquakeProvider
{
    public Task<IReadOnlyList<Earthquake>> FetchDayAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Earthquake>>([]);
}

/// <summary>The Swiss warnings: none.</summary>
public sealed class FakeSwissWarnings : ISwissWarningProvider
{
    public Task<IReadOnlyList<SwissWarning>> FetchAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SwissWarning>>([]);
}

/// <summary>The air quality and UV index: zeros.</summary>
public sealed class FakeAirQuality : IAirQualityProvider
{
    public Task<AirQualityReading> FetchAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AirQualityReading(0, 0, 0, 0, 0, 0, 0, 0));
}
