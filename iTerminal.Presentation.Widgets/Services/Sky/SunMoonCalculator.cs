namespace iTerminal.Presentation.Widgets.Services.Sky;

/// <summary>The sun's rising and setting on one day at one place. A null time means the sun does not rise or does not set that day.</summary>
public sealed record SunTimes(DateTimeOffset? Sunrise, DateTimeOffset? Sunset, bool PolarDay, bool PolarNight);

/// <summary>The eight named phases of the moon, from new to waning crescent.</summary>
public enum MoonPhaseName
{
    New,
    WaxingCrescent,
    FirstQuarter,
    WaxingGibbous,
    Full,
    WaningGibbous,
    LastQuarter,
    WaningCrescent,
}

/// <summary>The moon at one instant: its phase, how much of its disc is lit, and the next new and full moon.</summary>
public sealed record MoonState(MoonPhaseName Phase, double Illumination, DateTime NextNewUtc, DateTime NextFullUtc);

/// <summary>
/// Sunrise and sunset from the sunrise equation (the NOAA/Meeus approximation, good to a minute or two), and the moon's phase from the
/// mean synodic month. The moon's phase is a mean, not the true position: it is right to within about half a day. Both are pure
/// arithmetic, so the widget needs no network.
/// </summary>
public static class SunMoonCalculator
{
    /// <summary>The Julian date of 2000-01-01 12:00 UTC.</summary>
    private const double J2000 = 2451545.0;

    /// <summary>The mean length of a lunation, in days.</summary>
    public const double SynodicMonthDays = 29.530588853;

    /// <summary>A reference new moon, 2000-01-06 18:14 UTC.</summary>
    private static readonly DateTime ReferenceNewMoonUtc = new(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);

    private static readonly DateTime J2000Utc = new(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>The sunrise and sunset of <paramref name="date"/> at the place, the way the sun stands for the place's own solar noon on that date.</summary>
    public static SunTimes Sun(DateOnly date, double latitude, double longitude)
    {
        // Days since J2000 at noon UTC of the date: the solar noon of the place falls on this date, shifted by its longitude.
        var noonUtc = new DateTime(date.Year, date.Month, date.Day, 12, 0, 0, DateTimeKind.Utc);
        var n = Math.Round((noonUtc - J2000Utc).TotalDays);

        // Mean solar time, the sun's mean anomaly and its true longitude.
        var meanSolarTime = n - longitude / 360.0;
        var meanAnomaly = DegreesToRadians(Normalize(357.5291 + 0.98560028 * meanSolarTime));
        var center = 1.9148 * Math.Sin(meanAnomaly) + 0.02 * Math.Sin(2 * meanAnomaly) + 0.0003 * Math.Sin(3 * meanAnomaly);
        var eclipticLongitude = DegreesToRadians(Normalize(Normalize(357.5291 + 0.98560028 * meanSolarTime) + center + 180 + 102.9372));

        // Transit (solar noon), and the hour angle at which the sun's upper edge reaches the refracted horizon of -0.833°.
        var transit = J2000 + meanSolarTime + 0.0053 * Math.Sin(meanAnomaly) - 0.0069 * Math.Sin(2 * eclipticLongitude);
        var declinationSine = Math.Sin(eclipticLongitude) * Math.Sin(DegreesToRadians(23.4397));
        var declinationCosine = Math.Cos(Math.Asin(declinationSine));
        var latitudeRadians = DegreesToRadians(latitude);
        var cosineHourAngle = (Math.Sin(DegreesToRadians(-0.833)) - Math.Sin(latitudeRadians) * declinationSine)
            / (Math.Cos(latitudeRadians) * declinationCosine);

        if (cosineHourAngle > 1)
        {
            return new SunTimes(null, null, PolarDay: false, PolarNight: true);
        }

        if (cosineHourAngle < -1)
        {
            return new SunTimes(null, null, PolarDay: true, PolarNight: false);
        }

        var halfArc = Math.Acos(cosineHourAngle) * 180 / Math.PI / 360.0;
        return new SunTimes(FromJulianDay(transit - halfArc), FromJulianDay(transit + halfArc), PolarDay: false, PolarNight: false);
    }

    /// <summary>The moon at <paramref name="utc"/>: its phase, the lit share of its disc, and the next new and full moon.</summary>
    public static MoonState Moon(DateTime utc)
    {
        var age = Age(utc);
        var fraction = age / SynodicMonthDays;
        var phase = (MoonPhaseName)((int)Math.Floor(fraction * 8 + 0.5) % 8);
        var illumination = (1 - Math.Cos(2 * Math.PI * fraction)) / 2;
        var nextNew = utc.AddDays(UntilAge(age, 0));
        var nextFull = utc.AddDays(UntilAge(age, SynodicMonthDays / 2));
        return new MoonState(phase, illumination, nextNew, nextFull);
    }

    /// <summary>Days since the reference new moon, within one lunation.</summary>
    private static double Age(DateTime utc)
    {
        var days = (utc - ReferenceNewMoonUtc).TotalDays;
        return ((days % SynodicMonthDays) + SynodicMonthDays) % SynodicMonthDays;
    }

    /// <summary>Days from an age to the next time the moon is at <paramref name="targetAge"/>; a full lunation when it is already there.</summary>
    private static double UntilAge(double age, double targetAge)
    {
        var days = targetAge - age;
        if (days <= 0)
        {
            days += SynodicMonthDays;
        }

        return days;
    }

    private static DateTimeOffset FromJulianDay(double julianDay)
    {
        var unixMilliseconds = (julianDay - 2440587.5) * 86400000.0;
        return DateTimeOffset.FromUnixTimeMilliseconds((long)Math.Round(unixMilliseconds));
    }

    private static double Normalize(double degrees) => ((degrees % 360) + 360) % 360;

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
