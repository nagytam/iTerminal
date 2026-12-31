using iTerminal.Presentation.Helper;

namespace iTerminal.Core.Test.Helper;

[TestClass]
public class KeyTitleBudgetTest
{
    /// <summary>
    /// Too narrow for the full labels, the long words are cut to a common length and the short ones
    /// kept: every button used to be scaled alike — "[F1-Hel][F2-Termi][F3-Vie]".
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public void ShorteningCutsTheLongWordsAndKeepsTheShortOnes()
    {
        // Keys that may be left out (F2, F4, F9, F11, F12) are not used here: dropping one of those is tried first.
        string[] titles = ["F1-Help", "F8-Terminal", "F3-View", "F10-Screens"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, naturals.Sum() - 4);

        CollectionAssert.AreEqual(new[] { 9, 10, 9, 11 }, widths, "[F1-Help][F8-Termi][F3-View][F10-Scree]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void BelowReadableWordsTheExpendableButtonsAreLeftOutFirst()
    {
        string[] titles = ["F1-Help", "F2-Terminal", "F8-Delete", "F9-Tasks", "F10-Quit", "F12-Screens"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        // With four-letter words the row is 9 + 9 + 9 + 9 + 10 + 10 = 56 wide.
        var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, 36);

        Assert.AreEqual(0, widths[5], "F12 goes first");
        Assert.AreEqual(0, widths[3], "then F9");
        Assert.AreEqual(0, widths[1], "then F2 — Ctrl+O reaches the terminal too");
        Assert.AreNotEqual(0, widths[2], "Delete stays");
        Assert.AreNotEqual(0, widths[4], "Quit stays");
        Assert.IsTrue(widths.Sum() <= 36);
        Assert.AreEqual(9, widths[0], "the words that remain are readable");
    }

    /// <summary>The first cut of this left F10-Quit out at 80 columns while F7 and F8 stayed.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public void HelpAndQuitAreTheLastToGo()
    {
        string[] titles = ["F1-Help", "F5-Copy", "F6-Rename", "F7-Create", "F10-Quit"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, 30);

        Assert.AreNotEqual(0, widths[0]);
        Assert.AreNotEqual(0, widths[4]);
        Assert.AreEqual(0, widths[3], "F7, the rightmost of the rest, gives way instead");
    }

    /// <summary>On a narrow row a button goes before a word is cut below readable: four keys with whole words, not seven with "Co" and "Re".</summary>
    [Timeout(60_000)]
    [TestMethod]
    public void OnANarrowRowAButtonGoesBeforeItsWordIsCutBelowReadable()
    {
        string[] titles = ["F1-Help", "F2-Terminal", "F3-View", "F4-Edit", "F5-Copy", "F6-Rename", "F7-Find", "F8-Delete", "F9-Tasks", "F10-Quit", "F12-Screens"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        for (int budget = 40; budget <= 60; budget++)
        {
            var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, budget);

            Assert.IsTrue(widths.Sum() <= budget, $"budget {budget}: {string.Join(",", widths)}");
            for (int i = 0; i < titles.Length; i++)
            {
                if (widths[i] == 0)
                {
                    continue;
                }
                int key = titles[i].IndexOf('-') + 1;
                int word = titles[i].Length - key;
                int shown = widths[i] - 2 - key;
                Assert.IsTrue(shown >= Math.Min(4, word), $"budget {budget}: {titles[i]} keeps a readable word, was {widths[i]}");
            }
            Assert.IsTrue(widths.Count(w => w > 0) >= 2, $"budget {budget}: at least two buttons stay");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OnATinyScreenTheKeysThatAreLeftAreKeptDownToALetter()
    {
        string[] titles = ["F1-Help", "F2-Terminal", "F3-View", "F10-Quit"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, 13);

        CollectionAssert.AreEqual(new[] { 6, 0, 0, 7 }, widths, "[F1-H][F10-Q]: half the buttons, Help and Quit kept, never a cut key");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WhenEvenOneLetterEachDoesNotFitTheButtonsAreDropped_NotTheirKeysCut()
    {
        string[] titles = ["F1-Help", "F2-Terminal", "F3-View", "F4-Edit", "F5-Copy", "F6-Rename", "F7-Find", "F8-Delete", "F9-Tasks", "F10-Quit", "F12-Screens"];
        var naturals = titles.Select(t => t.Length + 2).ToList();

        // 36 columns, the bar of a 40-column terminal: it used to come out as "[F][F][F][F][F][F6][F][F8]…".
        var widths = KeyTitleBudget.FitTitlesToBudget(titles, naturals, 36);

        Assert.IsTrue(widths.Sum() <= 36, string.Join(",", widths));
        for (int i = 0; i < titles.Length; i++)
        {
            int key = titles[i].IndexOf('-') + 1;
            Assert.IsTrue(widths[i] == 0 || widths[i] >= 2 + key + 1, $"{titles[i]} keeps its whole key or is left out, was {widths[i]}");
        }

        Assert.AreNotEqual(0, widths[0], "Help stays");
        Assert.AreNotEqual(0, widths[9], "Quit stays");
    }
}
