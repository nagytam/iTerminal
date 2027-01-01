using System.Globalization;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Widgets.Services.Alarms;

/// <summary>
/// The alarms' switches and thresholds, kept in the settings. An alarm is on until its switch says "off", so a fresh install warns about
/// quakes and severe warnings for the home place without a setting.
/// </summary>
public static class AlarmSettings
{
    public const string EarthquakeKey = "Alarm.Earthquake";
    public const string EarthquakeMinMagnitudeKey = "Alarm.Earthquake.MinMagnitude";
    public const string EarthquakeRadiusKey = "Alarm.Earthquake.RadiusKm";
    public const string SwissWarningKey = "Alarm.SwissWarnings";

    /// <summary>The magnitude from which a quake sounds the alarm.</summary>
    public const double DefaultMinMagnitude = 4.5;

    /// <summary>The radius around the home place within which a quake sounds the alarm, in kilometres.</summary>
    public const double DefaultRadiusKm = 500;

    public static bool IsOn(ISettingsService settings, string key) => settings.Get(key) != "off";

    public static void SetOn(ISettingsService settings, string key, bool on)
    {
        settings.Set(key, on ? "on" : "off");
        settings.Write();
    }

    public static double Number(ISettingsService settings, string key, double fallback) =>
        double.TryParse(settings.Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
}
