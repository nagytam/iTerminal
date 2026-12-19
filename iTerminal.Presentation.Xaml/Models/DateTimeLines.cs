using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The text of the date, time and time zone window (Shift+Alt+F1): the local and UTC date and time, the zone with its UTC offset, and a
/// schematic world map with the zone's meridian marked. The labels are kept as they were, so the translations carry over.
/// </summary>
public static class DateTimeLines
{
    private const string TitleKey = "Dialog.DateTimeTimeZone";
    private const string TitleFallback = "Date, Time and TimeZone";
    private const int MapWidth = 72;
    private const int MapHeight = 12;

    // The system gives no latitude for its zone, so the marker sits on the 45th parallel: only the longitude is real.
    private const double MarkerLatitude = 45;

    /// <summary>The window's title.</summary>
    public static string Title => UiText.Get(TitleKey, TitleFallback);

    /// <summary>The rows for the given UTC instant in the given zone: six text rows, a blank one, the map, and a blank one.</summary>
    public static IReadOnlyList<string> Build(DateTime utcNow, TimeZoneInfo zone)
    {
        var offset = zone.GetUtcOffset(utcNow);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
        var summerTime = zone.IsDaylightSavingTime(utcNow);
        var dstState = UiText.Get(
            summerTime ? $"{TitleKey}.SummerTime" : $"{TitleKey}.StandardTime",
            summerTime ? "summer time" : "standard time");

        List<string> lines =
        [
            Label("Date", "Date:") + " " + localNow.ToString("yyyy-MM-dd"),
            Label("Time", "Time:") + " " + localNow.ToString("HH:mm:ss"),
            Label("TimeZone", "Time zone:") + " " + zone.DisplayName,
            string.Format(UiText.Get(TitleKey + ".UtcOffset", "UTC offset: {0} ({1})"), TimeZoneHelper.FormatOffset(offset), dstState),
            Label("DateUtc", "Date (UTC):") + " " + utcNow.ToString("yyyy-MM-dd"),
            Label("TimeUtc", "Time (UTC):") + " " + utcNow.ToString("HH:mm:ss"),
            string.Empty,
        ];
        lines.AddRange(SchematicWorldMap.Render(MapWidth, MapHeight, zone.BaseUtcOffset.TotalHours * 15, MarkerLatitude));
        lines.Add(string.Empty);
        return lines;
    }

    private static string Label(string name, string english) => UiText.Get(TitleKey + "." + name, english);
}
