using System.Diagnostics;
using System.Globalization;
using iConsole.Jobs;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Jobs;
using iTerminal.Presentation.Widgets.Services.Alarms;
using iTerminal.Presentation.Widgets.Services.Geo;
using iTerminal.Presentation.Widgets.Services.Quakes;
using iTerminal.Presentation.Widgets.Services.Weather;

namespace iTerminal.Presentation.Widgets.Jobs;

/// <summary>
/// The earthquake alarm: polls the USGS feed and posts a notification for each new quake at least the minimum magnitude within the radius
/// of the home place. The quakes already in the feed when the job starts, or when the home place changes, are remembered without a
/// notification, so starting the app does not announce the day's earlier quakes.
/// </summary>
public class EarthquakeAlarmJob(
    ISettingsService settings,
    IForecastService forecasts,
    IEarthquakeProvider provider,
    INotificationService notifications) : Job
{
    private readonly HashSet<string> _seen = [];
    private string? _seenForHome;

    /// <summary>How long after start the first check goes out.</summary>
    public TimeSpan FirstRefreshDelay { get; init; } = StartupDelays.FirstNetworkRefresh;

    /// <summary>How long between two checks. The USGS feed is updated about once a minute.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(5);

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(FirstRefreshDelay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await CheckAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"{nameof(EarthquakeAlarmJob)}.{nameof(RunAsync)} failed: {exception}");
            }

            try
            {
                await Task.Delay(Interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>One check of the feed: announces the new quakes near the home place. Public for the tests.</summary>
    internal async Task CheckAsync(CancellationToken cancellationToken)
    {
        var home = forecasts.Home;
        if (home is null || !AlarmSettings.IsOn(settings, AlarmSettings.EarthquakeKey))
        {
            return;
        }

        var events = await provider.FetchDayAsync(cancellationToken);
        var seeding = _seenForHome != home.Key;
        _seenForHome = home.Key;
        var place = new GeoPoint(home.Latitude, home.Longitude);
        var near = UsgsEarthquakeProvider.Near(
            events,
            place,
            AlarmSettings.Number(settings, AlarmSettings.EarthquakeRadiusKey, AlarmSettings.DefaultRadiusKm),
            AlarmSettings.Number(settings, AlarmSettings.EarthquakeMinMagnitudeKey, AlarmSettings.DefaultMinMagnitude));
        foreach (var quake in near)
        {
            if (_seen.Add(quake.Id) && !seeding)
            {
                Announce(quake, place);
            }
        }

        // Forget the quakes the feed no longer lists, so the set stays the size of one day.
        _seen.IntersectWith(events.Select(quake => quake.Id));
    }

    private void Announce(Earthquake quake, GeoPoint place)
    {
        var distance = Math.Round(GeoMath.DistanceKm(place, quake.Location)).ToString("0", CultureInfo.InvariantCulture);
        notifications.Notify(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Alarm.Quake.Title", "Earthquake M {0}"), quake.Magnitude.ToString("0.0", CultureInfo.InvariantCulture)),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Alarm.Quake.Message", "{0} km from your home place: {1}"), distance, quake.Place),
            quake.Magnitude >= 6 ? NotificationSeverity.Error : NotificationSeverity.Warning);
    }
}
