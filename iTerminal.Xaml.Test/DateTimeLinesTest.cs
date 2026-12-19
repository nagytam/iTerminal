using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Xaml.Test;

[TestClass]
public class DateTimeLinesTest
{
    [TestMethod]
    public void Build_ShowsTheDatesTheZoneAndTheOffset_ThenTheMap()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
        var utc = new DateTime(2026, 7, 1, 10, 30, 15, DateTimeKind.Utc);

        var lines = DateTimeLines.Build(utc, zone);

        Assert.AreEqual("Date (UTC): 2026-07-01", lines[4]);
        Assert.AreEqual("Time (UTC): 10:30:15", lines[5]);
        StringAssert.Contains(lines[3], "UTC offset: +02:00");
        StringAssert.Contains(lines[3], "summer time");
        Assert.AreEqual("Date: 2026-07-01", lines[0]);
        Assert.AreEqual("Time: 12:30:15", lines[1]);
        Assert.AreEqual(string.Empty, lines[6]);
        Assert.AreEqual(20, lines.Count, "six text rows, a blank, the 12 map rows and a blank");
        Assert.AreEqual(string.Empty, lines[^1]);
    }
}
