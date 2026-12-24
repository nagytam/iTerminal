using iConsole.Test.Common;
using iTerminal.Application.Formats.Ofx;

namespace iTerminal.Application.Formats.Test.Ofx;

[TestClass]
public class OfxDocumentReaderTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Read_ReadsAnSgmlBankStatementWithUnclosedLeaves()
    {
        OfxDocument document = OfxDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.ofx")));

        Assert.AreEqual("102", document.Version);
        Assert.AreEqual("Example Bank", document.Institution);
        Assert.AreEqual("1000", document.InstitutionId);
        Assert.HasCount(1, document.Statements);

        OfxStatement statement = document.Statements[0];
        Assert.AreEqual("Bank", statement.Kind);
        Assert.AreEqual("USD", statement.Currency);
        Assert.AreEqual("123456789", statement.AccountId);
        Assert.AreEqual("121000358", statement.BankId);
        Assert.AreEqual("CHECKING", statement.AccountType);
        Assert.AreEqual(new DateOnly(2026, 1, 1), statement.Start);
        Assert.AreEqual(new DateOnly(2026, 1, 31), statement.End);
        Assert.AreEqual(1157.50m, statement.LedgerBalance);
        Assert.AreEqual(new DateOnly(2026, 1, 31), statement.LedgerBalanceDate);
        Assert.AreEqual(1157.50m, statement.AvailableBalance);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ReadsEachTransactionWithItsSignedAmountAndDecodedText()
    {
        IReadOnlyList<OfxTransaction> transactions = OfxDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.ofx"))).Statements[0].Transactions;

        Assert.HasCount(4, transactions);
        Assert.AreEqual("DEBIT", transactions[0].Type);
        Assert.AreEqual(new DateOnly(2026, 1, 2), transactions[0].Posted);
        Assert.AreEqual(-42.50m, transactions[0].Amount);
        Assert.AreEqual("1042", transactions[0].CheckNumber);
        Assert.AreEqual("Grocery Mart", transactions[0].Name);
        Assert.AreEqual("Weekly shopping", transactions[0].Memo);
        Assert.AreEqual("20260115001", transactions[1].Id);
        Assert.AreEqual(2500.00m, transactions[1].Amount);
        Assert.AreEqual("Rent & Utilities", transactions[2].Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ReadsAnXmlQfxCreditCardStatement()
    {
        OfxDocument document = OfxDocumentReader.Read(File.ReadAllText(SampleFiles.Path("example.qfx")));

        Assert.AreEqual("220", document.Version);
        Assert.AreEqual("Example Card Services", document.Institution);
        OfxStatement statement = document.Statements.Single();
        Assert.AreEqual("Credit card", statement.Kind);
        Assert.AreEqual("EUR", statement.Currency);
        Assert.AreEqual("4111XXXXXXXX1111", statement.AccountId);
        Assert.IsNull(statement.BankId);
        Assert.AreEqual(-103.89m, statement.LedgerBalance);
        Assert.AreEqual(1896.11m, statement.AvailableBalance);
        Assert.HasCount(3, statement.Transactions);
        Assert.AreEqual("Latte & croissant", statement.Transactions[0].Memo);
        Assert.AreEqual(45.00m, statement.Transactions[2].Amount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ReadsSeveralStatementsInFileOrder()
    {
        const string text = """
            <OFX><BANKMSGSRSV1><STMTTRNRS><STMTRS><CURDEF>USD<BANKACCTFROM><ACCTID>1</BANKACCTFROM>
            <BANKTRANLIST><STMTTRN><DTPOSTED>20260105<TRNAMT>1.00<NAME>A</STMTTRN></BANKTRANLIST>
            </STMTRS></STMTTRNRS></BANKMSGSRSV1>
            <CREDITCARDMSGSRSV1><CCSTMTTRNRS><CCSTMTRS><CURDEF>USD<CCACCTFROM><ACCTID>2</CCACCTFROM>
            <BANKTRANLIST><STMTTRN><DTPOSTED>20260106<TRNAMT>-2.00<NAME>B</STMTTRN></BANKTRANLIST>
            </CCSTMTRS></CCSTMTTRNRS></CREDITCARDMSGSRSV1></OFX>
            """;

        OfxDocument document = OfxDocumentReader.Read(text);

        Assert.AreEqual("unknown", document.Version);
        Assert.HasCount(2, document.Statements);
        Assert.AreEqual("1", document.Statements[0].AccountId);
        Assert.AreEqual("Credit card", document.Statements[1].Kind);
        Assert.AreEqual(-2.00m, document.Statements[1].Transactions.Single().Amount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_ADatelessOrAmountlessTransactionKeepsNullFields()
    {
        const string text = "<OFX><STMTRS><ACCTID>3<BANKTRANLIST><STMTTRN><TRNTYPE>OTHER<DTPOSTED>soon<TRNAMT>n/a</STMTTRN></BANKTRANLIST></STMTRS></OFX>";

        OfxTransaction transaction = OfxDocumentReader.Read(text).Statements.Single().Transactions.Single();

        Assert.IsNull(transaction.Posted);
        Assert.IsNull(transaction.Amount);
        Assert.AreEqual("OTHER", transaction.Type);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Read_AFileWithoutAnOfxElementThrows()
    {
        Assert.ThrowsExactly<FormatException>(() => OfxDocumentReader.Read("just some text"));
    }
}
