using iConsole.Test.Common;
using iTerminal.Application.Formats.Qif;

namespace iTerminal.Application.Formats.Test.Qif;

[TestClass]
public class QifDocumentReaderTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Read_SplitsTheFileIntoSectionsInOrder()
    {
        QifDocument document = QifDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.qif")));

        CollectionAssert.AreEqual(
            new[] { "Option:AutoSwitch", "Account", "Option:AutoSwitch", "Type:Bank", "Type:Cat" },
            document.Sections.Select(s => s.Header).ToArray());
        Assert.HasCount(1, document.Sections[1].Records);
        Assert.HasCount(4, document.Sections[3].Records);
        Assert.HasCount(2, document.Sections[4].Records);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_KeepsDatesAndAmountsAsWritten()
    {
        QifRecord record = QifDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.qif"))).Sections[3].Records[0];

        Assert.AreEqual("1/2/2026", record.First('D'));
        Assert.AreEqual("-42.50", record.First('T'));
        Assert.AreEqual("Grocery Mart", record.First('P'));
        Assert.AreEqual("Food:Groceries", record.First('L'));
        Assert.AreEqual("1042", record.First('N'));
        Assert.AreEqual("X", record.First('C'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ASplitTransactionKeepsEachSplitLineInOrder()
    {
        QifRecord record = QifDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.qif"))).Sections[3].Records[2];

        CollectionAssert.AreEqual(new[] { "Housing:Rent", "Utilities:Electricity" }, record.All('S').ToArray());
        CollectionAssert.AreEqual(new[] { "-900.00", "-300.00" }, record.All('$').ToArray());
        Assert.IsNull(record.First('X'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_AnAccountBlockKeepsItsNameTypeAndDescription()
    {
        QifRecord record = QifDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.qif"))).Sections[1].Records.Single();

        Assert.AreEqual("Checking", record.First('N'));
        Assert.AreEqual("Bank", record.First('T'));
        Assert.AreEqual("Example checking account", record.First('D'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_AHeaderWithoutRecordsIsASectionWithNoRecords()
    {
        QifDocument document = QifDocumentReader.Read("!Option:AutoSwitch\n!Type:Bank\nD1/1/26\nT5.00\n^\n");

        Assert.HasCount(2, document.Sections);
        Assert.AreEqual("Option:AutoSwitch", document.Sections[0].Header);
        Assert.IsEmpty(document.Sections[0].Records);
        Assert.AreEqual("Bank", document.Sections[1].Type);
        Assert.IsTrue(document.Sections[1].IsTransactionList);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IsTransactionList_IsFalseForCategoryAndSecurityLists()
    {
        QifDocument document = QifDocumentReader.Read("!Type:Cat\nNFood\n^\n!Type:Security\nNACME\n^\n!Type:Invst\nNBuy\n^\n");

        CollectionAssert.AreEqual(new[] { false, false, true }, document.Sections.Select(s => s.IsTransactionList).ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ARecordWithoutItsTerminatorAtTheEndOfTheFileIsKept()
    {
        QifDocument document = QifDocumentReader.Read("!Type:Bank\nD1/1/26\nT-3.00");

        Assert.HasCount(1, document.Sections[0].Records);
        Assert.AreEqual("-3.00", document.Sections[0].Records[0].First('T'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_AnEmptyFileThrows()
    {
        Assert.ThrowsExactly<FormatException>(() => QifDocumentReader.Read("\n  \n"));
    }
}
