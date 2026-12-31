using System.Text;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Test;

[TestClass]
public class ReaderTextTest
{
    [TestMethod]
    public void Failed_ShowsWhatWasReadAndTheMessage_ButKeepsThemApart()
    {
        ReaderText read = ReaderText.Failed("Could not read the book: broken", ["First line"]);

        CollectionAssert.AreEqual(new[] { "First line", "[Could not read the book: broken]" }, read.ToArray());
        CollectionAssert.AreEqual(new[] { "First line" }, read.Content.ToArray());
        Assert.AreEqual(ReaderOutcome.Failed, read.Outcome);
        Assert.AreEqual("Could not read the book: broken", read.Error);
    }

    [TestMethod]
    public void Mbox_WithNothingInIt_IsEmpty()
    {
        ReaderText read = MboxTextReader.Read(Encoding.UTF8.GetBytes("no messages here"));

        Assert.AreEqual(ReaderOutcome.Empty, read.Outcome);
        Assert.AreEqual(0, read.Content.Count);
        Assert.AreEqual(1, read.Count);
    }

    [TestMethod]
    public void Mbox_WithAMessage_ShowsAndKeepsTheSameLines()
    {
        ReaderText read = MboxTextReader.Read(Encoding.UTF8.GetBytes("From a@b\nSubject: one\n\nbody\n"));

        Assert.AreEqual(ReaderOutcome.Read, read.Outcome);
        CollectionAssert.AreEqual(read.ToArray(), read.Content.ToArray());
    }
}
