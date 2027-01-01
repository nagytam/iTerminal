using iTerminal.Presentation.Widgets.Services.Sky;

namespace iTerminal.Presentation.Widgets.Test.Services.Sky;

[TestClass]
public class SunMoonCalculatorTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Sun_MatchesPublishedTimes_InLondonAtMidsummer()
    {
        // London at the June solstice: about 03:43 UTC sunrise and 20:21 UTC sunset (BST is UTC+1).
        var sun = SunMoonCalculator.Sun(new DateOnly(2027, 6, 21), 51.5074, -0.1278);

        Assert.IsNotNull(sun.Sunrise);
        Assert.IsNotNull(sun.Sunset);
        Assert.AreEqual(3 * 60 + 43, sun.Sunrise.Value.UtcDateTime.TimeOfDay.TotalMinutes, 6);
        Assert.AreEqual(20 * 60 + 21, sun.Sunset.Value.UtcDateTime.TimeOfDay.TotalMinutes, 6);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Sun_RisesAndSetsAboutTwelveHours_OnTheEquinox()
    {
        var sun = SunMoonCalculator.Sun(new DateOnly(2027, 3, 20), 0, 0);

        Assert.IsNotNull(sun.Sunrise);
        Assert.IsNotNull(sun.Sunset);
        var dayHours = (sun.Sunset.Value - sun.Sunrise.Value).TotalHours;
        Assert.AreEqual(12.1, dayHours, 0.2);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Sun_ReportsPolarNight_InTromsoInDecember()
    {
        var sun = SunMoonCalculator.Sun(new DateOnly(2027, 12, 21), 69.6492, 18.9553);

        Assert.IsTrue(sun.PolarNight);
        Assert.IsNull(sun.Sunrise);
        Assert.IsNull(sun.Sunset);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Sun_ReportsPolarDay_InTromsoInJune()
    {
        var sun = SunMoonCalculator.Sun(new DateOnly(2027, 6, 21), 69.6492, 18.9553);

        Assert.IsTrue(sun.PolarDay);
        Assert.IsNull(sun.Sunrise);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Moon_IsNewAndDark_AtTheReferenceNewMoon()
    {
        var moon = SunMoonCalculator.Moon(new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc));

        Assert.AreEqual(MoonPhaseName.New, moon.Phase);
        Assert.AreEqual(0, moon.Illumination, 0.001);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Moon_IsFullAndLit_AtTheJanuary2000FullMoon()
    {
        var moon = SunMoonCalculator.Moon(new DateTime(2000, 1, 21, 4, 40, 0, DateTimeKind.Utc));

        Assert.AreEqual(MoonPhaseName.Full, moon.Phase);
        Assert.IsGreaterThan(0.98, moon.Illumination);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Moon_NextFull_IsAboutHalfALunationAhead()
    {
        var now = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);

        var moon = SunMoonCalculator.Moon(now);

        // The full moon of January 2000 was on the 21st at about 04:40 UTC.
        Assert.IsLessThan(12, Math.Abs((moon.NextFullUtc - new DateTime(2000, 1, 21, 4, 40, 0, DateTimeKind.Utc)).TotalHours));
        Assert.IsGreaterThan(now, moon.NextNewUtc);
    }
}
