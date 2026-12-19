using iTerminal.Presentation.Widgets.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Test;

[TestClass]
public class StockFormattingTest
{
    [TestMethod]
    public void FitParts_JoinsWholePartsOnly()
    {
        // Thirty-one columns of the first two parts fit in forty; "delayed" would need forty-one, so it is left out.
        var text = StockFormatting.FitParts(["updated 19:04", "last trade 19:03", "delayed"], 40);
        Assert.AreEqual("updated 19:04   last trade 19:03", text);
    }

    [TestMethod]
    public void FitParts_DropsThePartsThatDoNotFitWholeAtTheEnd()
    {
        // A part is shown whole or not at all: a line never ends in half a figure.
        var text = StockFormatting.FitParts(["updated 19:04", "last trade 19:03"], 20);
        Assert.AreEqual("updated 19:04", text);
    }

    [TestMethod]
    public void FitParts_CutsAFirstPartWiderThanTheLineWithAnEllipsis()
    {
        var text = StockFormatting.FitParts(["a very long first part"], 10);
        Assert.AreEqual(10, text.Length);
        Assert.IsTrue(text.EndsWith('…'));
    }

    [TestMethod]
    public void FitParts_IsEmptyWithoutParts_OrRoom()
    {
        Assert.AreEqual(string.Empty, StockFormatting.FitParts([], 20));
        Assert.AreEqual(string.Empty, StockFormatting.FitParts(["x"], 0));
    }

    [TestMethod]
    public void FormatChange_SignsAPositiveChange()
    {
        Assert.AreEqual("+1.50", StockFormatting.FormatChange(1.5m));
        Assert.AreEqual("-1.50", StockFormatting.FormatChange(-1.5m));
    }

    [TestMethod]
    public void FormatPercent_SignsAPositiveChangeAndKeepsTwoDecimals()
    {
        Assert.AreEqual("+2.00%", StockFormatting.FormatPercent(2m));
        Assert.AreEqual("-0.50%", StockFormatting.FormatPercent(-0.5m));
    }

    [TestMethod]
    public void FormatPrice_GroupsLargePricesAndKeepsSmallOnes()
    {
        Assert.AreEqual("1,234.50", StockFormatting.FormatPrice(1234.5m));
        Assert.AreEqual("0.50", StockFormatting.FormatPrice(0.5m));
    }
}

[TestClass]
public class MarketFormattingTest
{
    [TestMethod]
    public void Cut_ShortensToTheWidthAndLeavesShortTextAlone()
    {
        Assert.AreEqual("abc", MarketFormatting.Cut("abcdef", 3));
        Assert.AreEqual("ab", MarketFormatting.Cut("ab", 5));
        Assert.AreEqual(string.Empty, MarketFormatting.Cut("abc", 0));
    }

    [TestMethod]
    public void RangeLabel_IsDifferentForEveryRange()
    {
        var labels = Enum.GetValues<iTerminal.Presentation.Widgets.Services.Stocks.StockHistoryRange>()
            .Select(MarketFormatting.RangeLabel).ToList();
        Assert.AreEqual(labels.Count, labels.Distinct().Count());
        Assert.IsTrue(labels.All(label => !string.IsNullOrWhiteSpace(label)));
    }
}
