using System.Diagnostics;
using System.Globalization;
using iConsole.Jobs;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Jobs;
using iTerminal.Presentation.Widgets.Services.Alarms;
using iTerminal.Presentation.Widgets.Services.Alerts;
using iTerminal.Presentation.Widgets.Services.Geo;
using iTerminal.Presentation.Widgets.Services.Weather;

namespace iTerminal.Presentation.Widgets.Jobs;

/// <summary>
/// The Swiss warning alarm: polls the MeteoAlarm feed for Switzerland and posts a notification for each new severe or extreme warning whose
/// area covers the home place. As with the quakes, the warnings already standing when the job starts, or when the home place changes,
/// are remembered without a notification.
/// </summary>
public class SwissWarningAlarmJob(
    ISettingsService settings,
    IForecastService forecasts,
    ISwissWarningProvider provider,
    INotificationService notifications,
    TimeProvider? time = null) : Job
{
    private readonly HashSet<string> _seen = [];
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private string? _seenForHome;

    /// <summary>How long after start the first check goes out.</summary>
    public TimeSpan FirstRefreshDelay { get; init; } = StartupDelays.FirstNetworkRefresh;

    /// <summary>How long between two checks. The feed is a few megabytes, so the check is not more frequent than the weather's.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(15);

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
                Debug.WriteLine($"{nameof(SwissWarningAlarmJob)}.{nameof(RunAsync)} failed: {exception}");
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

    /// <summary>One check of the feed: announces the new severe warnings over the home place. Public for the tests.</summary>
    internal async Task CheckAsync(CancellationToken cancellationToken)
    {
        var home = forecasts.Home;
        if (home is null || !AlarmSettings.IsOn(settings, AlarmSettings.SwissWarningKey))
        {
            return;
        }

        var warnings = await provider.FetchAsync(cancellationToken);
        var seeding = _seenForHome != home.Key;
        _seenForHome = home.Key;
        var now = _time.GetUtcNow();
        var place = new GeoPoint(home.Latitude, home.Longitude);
        var zone = PlaceTime.Zone(home.Timezone);
        var severeOverHome = warnings.Where(warning => warning.IsActive(now) && warning.IsSevere && warning.Covers(place));
        foreach (var warning in severeOverHome)
        {
            var isNew = _seen.Add(warning.Id);
            if (isNew && !seeding)
            {
                Announce(warning, zone);
            }
        }

        _seen.IntersectWith(warnings.Select(warning => warning.Id));
    }

    private void Announce(SwissWarning warning, TimeZoneInfo zone)
    {
        var until = warning.Expires is { } expires
            ? TimeZoneInfo.ConvertTime(expires, zone).ToString("g", CultureInfo.CurrentCulture)
            : "-";
        notifications.Notify(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Alarm.Alert.Title", "{0} warning: {1}"), warning.Severity, warning.Event),
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Alarm.Alert.Message", "{0}, until {1}"), warning.Area, until),
            NotificationSeverity.Warning);
    }
}
