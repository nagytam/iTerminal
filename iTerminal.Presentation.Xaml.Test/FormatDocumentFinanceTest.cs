using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class FormatDocumentFinanceTest
{
    private static string Sample(string name) => Path.Combine(AppContext.BaseDirectory, "FileTypes", name);

    private static async Task<IReadOnlyList<FormatSection>> SectionsOf(string path) =>
        await FormatDocument.For(new ServiceCollection().BuildServiceProvider(), path)!();

    [Timeout(60_000)]
    [TestMethod]
    public async Task Ofx_ShowsASummaryAndATransactionTable()
    {
        IReadOnlyList<FormatSection> sections = await SectionsOf(Sample("example.ofx"));

        CollectionAssert.AreEqual(new[] { "Summary", "Transactions" }, sections.Select(s => s.Name).ToArray());
        IReadOnlyList<string> summary = await sections[0].Load();
        Assert.IsTrue(summary.Any(line => line.Contains("Example Bank (FID 1000)")));
        Assert.IsTrue(summary.Any(line => line.Contains("Ledger balance: 1157.50 as of 2026-01-31")));
        IReadOnlyList<string> table = await sections[1].Load();
        Assert.IsTrue(table.Any(line => line.Contains("Grocery Mart")));
        Assert.IsTrue(table.Any(line => line.Contains("-42.50")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Qfx_ShowsTheCreditCardStatement()
    {
        IReadOnlyList<FormatSection> sections = await SectionsOf(Sample("example.qfx"));

        IReadOnlyList<string> summary = await sections[0].Load();
        Assert.IsTrue(summary.Any(line => line.Contains("Credit card account 4111XXXXXXXX1111")));
        Assert.IsTrue(summary.Any(line => line.Contains("Transactions: 3")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Qif_ShowsAccountsAndTransactionsWithSplitCounts()
    {
        IReadOnlyList<FormatSection> sections = await SectionsOf(Sample("example.qif"));

        CollectionAssert.AreEqual(new[] { "Summary", "Accounts", "Transactions" }, sections.Select(s => s.Name).ToArray());
        IReadOnlyList<string> accounts = await sections[1].Load();
        Assert.IsTrue(accounts.Any(line => line.Contains("Checking") && line.Contains("Bank")));
        IReadOnlyList<string> transactions = await sections[2].Load();
        Assert.HasCount(6, transactions);
        Assert.IsTrue(transactions.Any(line => line.Contains("2 splits")));
        Assert.IsTrue(transactions.Any(line => line.Contains("Food:Groceries")));
    }
}
