namespace iConsole.Helper;

public static class TimeZoneHelper
{
    /// <summary>The UTC offset as <c>+hh:mm</c> or <c>-hh:mm</c>.</summary>
    public static string FormatOffset(TimeSpan offset)
    {
        string sign = offset < TimeSpan.Zero ? "-" : "+";
        TimeSpan magnitude = offset.Duration();
        return $"{sign}{(int)magnitude.TotalHours:00}:{magnitude.Minutes:00}";
    }
}
