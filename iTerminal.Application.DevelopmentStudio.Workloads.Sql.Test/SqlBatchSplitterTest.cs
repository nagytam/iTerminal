using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Test;

[TestClass]
public class SqlBatchSplitterTest
{
    [TestMethod]
    public void GoOnItsOwnLineEndsABatch_AndTheBatchesKeepTheirFirstLine()
    {
        var batches = SqlBatchSplitter.Split("SELECT 1;\nGO\n\nSELECT 2;\nSELECT 3;");

        Assert.AreEqual(2, batches.Count);
        Assert.AreEqual(1, batches[0].StartLine);
        Assert.AreEqual("SELECT 1;", batches[0].Text);
        Assert.AreEqual(3, batches[1].StartLine);
        Assert.AreEqual("\nSELECT 2;\nSELECT 3;", batches[1].Text);
    }

    [TestMethod]
    public void GoWithACount_RepeatsTheBatch_AndGoIsCaseInsensitive()
    {
        var batches = SqlBatchSplitter.Split("INSERT INTO t VALUES (1);\ngo 5\nSELECT 1;");

        Assert.AreEqual(5, batches[0].Repeat);
        Assert.AreEqual(1, batches[1].Repeat);
    }

    [TestMethod]
    public void GoInsideAStringOrAName_IsText()
    {
        var batches = SqlBatchSplitter.Split("SELECT 'a\nGO\nb';\nSELECT [x\nGO\ny] FROM t;");

        Assert.AreEqual(1, batches.Count);
    }

    [TestMethod]
    public void GoInsideABlockComment_IsText_AndALineCommentDoesNotHideALaterGo()
    {
        var batches = SqlBatchSplitter.Split("/* start\nGO\nend */\nSELECT 1; -- note\nGO");

        Assert.AreEqual(1, batches.Count);
        Assert.AreEqual("/* start\nGO\nend */\nSELECT 1; -- note", batches[0].Text);
    }

    [TestMethod]
    public void AnEscapedQuoteDoesNotEndTheString()
    {
        var batches = SqlBatchSplitter.Split("SELECT 'it''s\nGO\n';\nGO");

        Assert.AreEqual(1, batches.Count);
    }

    [TestMethod]
    public void WhitespaceOnlyBatchesAreDropped()
    {
        Assert.AreEqual(0, SqlBatchSplitter.Split("   \nGO\n\n").Count);
    }

    [TestMethod]
    public void CrLfLinesSplitLikeLf()
    {
        var batches = SqlBatchSplitter.Split("SELECT 1;\r\nGO\r\nSELECT 2;\r\n");

        Assert.AreEqual(2, batches.Count);
        Assert.AreEqual(3, batches[1].StartLine);
    }
}
