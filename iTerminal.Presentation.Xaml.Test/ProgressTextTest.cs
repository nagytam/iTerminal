using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class ProgressTextTest
{
    [TestMethod]
    public void Line_FillsTheWidthInProportion()
    {
        var line = ProgressText.Line(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60), 32);

        Assert.AreEqual("00:30 ██████████░░░░░░░░░░ 01:00", line);
    }

    [TestMethod]
    public void Line_UnknownLengthShowsOnlyTheElapsedTime() =>
        Assert.AreEqual("00:05", ProgressText.Line(TimeSpan.FromSeconds(5), TimeSpan.Zero, 40));

    [TestMethod]
    public void Line_NarrowRoomDropsTheBar() =>
        Assert.AreEqual("1:00:00 / 2:00:00", ProgressText.Line(TimeSpan.FromHours(1), TimeSpan.FromHours(2), 10));
}
