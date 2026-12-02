using iConsole.Helper;

namespace iConsole.Test.Helper;

[TestClass]
public class WordMotionTest
{
    [TestMethod]
    public void NextWordStart_StopsAtEachRunOfLettersAndEachRunOfPunctuation()
    {
        // list.Count()  : l=0..3, '.'=4, Count=5..9, '('=10, ')'=11
        const string line = "list.Count()";
        Assert.AreEqual(4, WordMotion.NextWordStart(line, 0));
        Assert.AreEqual(5, WordMotion.NextWordStart(line, 4));
        Assert.AreEqual(10, WordMotion.NextWordStart(line, 5));
        Assert.AreEqual(12, WordMotion.NextWordStart(line, 10), "the two brackets are one run of punctuation");
        Assert.AreEqual(12, WordMotion.NextWordStart(line, 12), "the end of the line stays the end");
    }

    [TestMethod]
    public void PreviousWordStart_StopsAtEachRunGoingBack()
    {
        const string line = "list.Count()";
        Assert.AreEqual(10, WordMotion.PreviousWordStart(line, 12));
        Assert.AreEqual(5, WordMotion.PreviousWordStart(line, 10));
        Assert.AreEqual(4, WordMotion.PreviousWordStart(line, 5));
        Assert.AreEqual(0, WordMotion.PreviousWordStart(line, 4));
        Assert.AreEqual(0, WordMotion.PreviousWordStart(line, 0));
    }

    [TestMethod]
    public void BlanksAreSkippedBetweenWords()
    {
        const string line = "alpha   beta";
        Assert.AreEqual(8, WordMotion.NextWordStart(line, 0), "the next word starts after the blanks");
        Assert.AreEqual(12, WordMotion.NextWordStart(line, 8));
        Assert.AreEqual(8, WordMotion.PreviousWordStart(line, 12));
        Assert.AreEqual(0, WordMotion.PreviousWordStart(line, 8), "blanks to the left are skipped, then the word");
    }

    [TestMethod]
    public void UnderscoreAndDigitsCountAsPartOfAWord()
    {
        Assert.AreEqual(8, WordMotion.NextWordStart("my_var2 = 1", 0), "the blanks after the word are skipped, so the stop is the '='");
        Assert.AreEqual(0, WordMotion.PreviousWordStart("my_var2", 7));
    }

    [TestMethod]
    public void PositionsOutsideTheLineAreClamped()
    {
        Assert.AreEqual(2, WordMotion.NextWordStart("ab", 10));
        Assert.AreEqual(0, WordMotion.PreviousWordStart("ab", -3));
        Assert.AreEqual(0, WordMotion.NextWordStart(null, 3));
        Assert.AreEqual(0, WordMotion.PreviousWordStart(null, 3));
    }
}
