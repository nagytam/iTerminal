using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iConsole.Test.Core;
using Moq;

namespace iConsole.Test.Controls;

[TestClass]
public class MetricTileTest
{
    private static IThemeService Theme()
    {
        var themeService = new Mock<IThemeService>();
        themeService.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return themeService.Object;
    }

    private static string[] Draw(MetricTile tile)
    {
        var screen = new ScreenBuffer((int)tile.ViewSize.Width, (int)tile.ViewSize.Height);
        tile.Draw(screen);
        return [.. Enumerable.Range(0, (int)tile.ViewSize.Height).Select(screen.Line)];
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Draw_ShowsTitleValueChangeAndTrend()
    {
        var tile = new MetricTile(Theme()) { ViewSize = new Size(16, 3), Title = "Price", Value = "12", Delta = -1.5, DeltaFormat = "0.0", Values = [1, 2, 8] };

        var rows = Draw(tile);

        Assert.AreEqual("Price", rows[0].TrimEnd());
        Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert.StartsWith(rows[1], "12  ▼ 1");
        Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert.StartsWith(rows[2], "▁▂█");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DeltaText_SaysTheDirectionWithoutColour()
    {
        Assert.AreEqual("▲ 2", MetricTile.DeltaText(2, "0"));
        Assert.AreEqual("▼ 2", MetricTile.DeltaText(-2, "0"));
        Assert.AreEqual("= 0", MetricTile.DeltaText(0, "0"));
        Assert.AreEqual(string.Empty, MetricTile.DeltaText(null, "0"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Draw_AShorterValueLeavesNothingBehind_AndAChangeThatDoesNotFitIsLeftOut()
    {
        var tile = new MetricTile(Theme()) { ViewSize = new Size(8, 2), Value = "1234567", Delta = 100 };
        var screen = new ScreenBuffer(8, 2);
        tile.Draw(screen);
        Assert.AreEqual("1234567 ", screen.Line(1), "No half of a change.");

        tile.Value = "9";
        tile.Delta = null;
        tile.Draw(screen);

        Assert.AreEqual("9       ", screen.Line(1));
    }
}
