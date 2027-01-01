namespace iTerminal.Presentation.Widgets.Services.Geo;

/// <summary>The time zone of a saved place, so its times read as the place's own, not this machine's.</summary>
public static class PlaceTime
{
    /// <summary>The place's zone by its IANA name; UTC when the name is unknown or empty.</summary>
    public static TimeZoneInfo Zone(string? timezone)
    {
        if (!string.IsNullOrEmpty(timezone)
            && TimeZoneInfo.TryFindSystemTimeZoneById(timezone, out var zone))
        {
            return zone;
        }

        return TimeZoneInfo.Utc;
    }
}
