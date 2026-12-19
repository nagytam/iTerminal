using System.Globalization;
using iTerminal.Presentation.Widgets.Services.Travel;
using iTerminal.Presentation.Widgets.Services.Weather;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iConsole.Localization;
namespace iTerminal.Presentation.Widgets.Xaml.Models;

public static class TravelFormatting
{
    public static string KeyHints => UiText.Get("Travel.Hints", "F5:home  F6:place  F7:stop  Enter:search/departures  F8:update  Esc:close");

    /// <summary>How many stops a lookup lists, and how many departures are shown.</summary>
    public const int StopLimit = 40;

    public const int DepartureLimit = 20;

    /// <summary>One departure line: the time, the line, the destination and how long to wait.</summary>
    public static string DepartureText(Departure departure, DateTimeOffset now)
    {
        TimeSpan wait = departure.Instant - now;
        string when = wait.TotalMinutes < 1
            ? UiText.Get("Travel.Now", "now")
            : string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Minutes", "in {0} min"), (int)Math.Round(wait.TotalMinutes, MidpointRounding.AwayFromZero));
        return $"{departure.Time:HH:mm}  {departure.Line,-8} {departure.Headsign}  ({when})";
    }

    /// <summary>The status line of an import: its progress while it runs, then its summary, or the error that stopped it.</summary>
    public static (string Text, bool IsError) ImportStatusText(TravelImportStatus status)
    {
        string name = status.Feed.Name;
        if (status.Error is { } error)
        {
            return (string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.ImportFailed", "{0} could not be imported: {1}"), name, error), true);
        }

        if (status.Summary is { } summary)
        {
            return (string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Imported", "{0}: {1} stops, {2} trips imported."), name, summary.Stops, summary.Trips), false);
        }

        GtfsImportProgress progress = status.Progress ?? new GtfsImportProgress(TravelImportPhase.Downloading, string.Empty, 0, 0);
        int percent = progress.Total > 0 ? (int)Math.Min(100, progress.Done * 100 / progress.Total) : 0;
        string text = progress.Phase switch
        {
            TravelImportPhase.Downloading when progress.Total > 0 => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportDownloading", "{0}: downloading {1}% ({2} of {3} MB)"), name, percent, Megabytes(progress.Done), Megabytes(progress.Total)),
            TravelImportPhase.Downloading => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportDownloadingUnknown", "{0}: downloading, {1} MB so far"), name, Megabytes(progress.Done)),
            TravelImportPhase.Reading => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportReading", "{0}: reading {1}, {2}%"), name, progress.Table, percent),
            _ => string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.ImportIndexing", "{0}: building the indexes…"), name),
        };
        return (text, false);
    }

    public static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture);

    /// <summary>"350 m" below a kilometre, "1.2 km" from there on.</summary>
    public static string FormatDistance(double metres) =>
        metres < 1000
            ? string.Format(CultureInfo.CurrentCulture, "{0:0} m", metres)
            : string.Format(CultureInfo.CurrentCulture, "{0:0.0} km", metres / 1000);
}
