using iTerminal.Application.Services;
using iTerminal.Core.Test.Helper;
﻿using iConsole.Display;
using iConsole.Services;
using iTerminal.Presentation.Widgets.Dialogs.Stocks;
using iTerminal.Core.Services;
using iTerminal.Presentation.Widgets.Services.Stocks;
using Moq;
using System.Linq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Presentation.Widgets.Test.Dialogs.Stocks;

/// <summary>Alt+F7: the list is live, and stocks are added from a search and removed with a confirmation.</summary>
[TestClass]
public class StockBrowserDialogTest
{
    private sealed class MemorySettings : ISettingsService
    {
        private readonly Dictionary<string, string> _values = [];
        public bool IsDirty => false;
        public string? Get(string key) => _values.GetValueOrDefault(key);
        public bool? GetAsBool(string key, bool? defaultValue = false) => defaultValue;
        public void Set(string key, string value) => _values[key] = value;
        public void Write() { }
    }

    private sealed class FakeProvider : IStockQuoteProvider
    {
        public decimal Price { get; set; } = 110m;
        public List<StockSearchHit> Hits { get; } = [];

        public Task<IReadOnlyDictionary<string, StockQuote>> GetQuotesAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<string, StockQuote>>(symbols
                .Where(s => s != "NOPE")
                .ToDictionary(s => s, s => new StockQuote(s, s + " Corp", s == "TSLA" ? 90m : Price, 100m, "USD", "NASDAQ", DateTime.Now,
                    DayLow: 95m, DayHigh: 115m, YearLow: 50m, YearHigh: 200m, Volume: 1234567), StringComparer.OrdinalIgnoreCase));

        public Exception? SearchFailure { get; set; }

        public Task<IReadOnlyList<StockSearchHit>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            SearchFailure is { } failure
                ? Task.FromException<IReadOnlyList<StockSearchHit>>(failure)
                : Task.FromResult<IReadOnlyList<StockSearchHit>>([.. Hits]);
    }

    private static (StockBrowserDialog Dialog, StockService Service, FakeProvider Provider) Create()
    {
        var provider = new FakeProvider();
        var service = new StockService(new MemorySettings(), provider, null, TimeSpan.FromMilliseconds(40));
        var dialog = new StockBrowserDialog(service, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        return (dialog, service, provider);
    }

    /// <summary>
    /// Whether a render of the dialog shows no "…" price placeholder. The quotes arrive on a worker that is still
    /// changing the lists it is drawn from, so a render that lands in the middle of an update throws; that is "not
    /// yet", and the wait tries again.
    /// </summary>
    private static bool IsDrawnWithPrices(StockBrowserDialog dialog)
    {
        try
        {
            return !Render(dialog).Contains("…");
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <remarks>
    /// Also waits for the drawn rows to lose their "…" price placeholder: the model's rows can all hold a quote
    /// while the list box has still to redraw from them, and a test that rendered in that gap saw an unpriced list.
    /// </remarks>
    private static Task QuotesLandedAsync(StockBrowserDialog dialog) =>
        WaitUntilAsync(
            () => dialog.RowsForTest.Count > 0
                && dialog.RowsForTest.All(r => r.Quote is not null)
                && dialog.StockRowsShownForTest == dialog.RowsForTest.Count
                && IsDrawnWithPrices(dialog),
            "every stock to be quoted, listed and drawn with its price");

    [Timeout(60_000)]
    [TestMethod]
    public async Task ItListsTheDefaultStocksWithLivePrices()
    {
        var (dialog, _, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        var screen = Render(dialog);

        AssertScreenContains(screen, "Symbol");
        AssertScreenContains(screen, "Exchange");
        foreach (var name in new[] { "AAPL", "MSFT", "TSLA", "GOOGL", "NVDA", "INTC", "SPCX", "ETH-USD", "BTC-USD" })
        {
            AssertScreenContains(screen, name);
        }

        AssertScreenContains(screen, "+10.00%");
        AssertScreenContains(screen, "-10.00%");
        AssertScreenContains(screen, "live, updated");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheWatchlistTable_ColoursARiseGreenAndAFallRed_ButNotTheCursorRow()
    {
        var (dialog, _, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        var screen = Render(dialog);

        // MSFT rose by 10 and TSLA fell by 10 in the fake quotes; the first row is under the cursor and keeps the selection colours.
        Assert.AreEqual(Color.Green, screen.CellOf("MSFT").ForegroundColor);
        Assert.AreEqual(Color.Red, screen.CellOf("TSLA").ForegroundColor);
        Assert.AreNotEqual(Color.Green, screen.CellOf("AAPL").ForegroundColor);
        dialog.Close();
    }

    [TestMethod]
    public void TheWatchlistColumns_DropTheExchangeFirstOnANarrowLine()
    {
        var wide = StockBrowserDialog.WatchlistColumns(110).Select(column => column.Header).ToList();
        var narrow = StockBrowserDialog.WatchlistColumns(45).Select(column => column.Header).ToList();

        CollectionAssert.Contains(wide, "Exchange");
        CollectionAssert.DoesNotContain(narrow, "Exchange");
        CollectionAssert.Contains(narrow, "Name");
        CollectionAssert.Contains(narrow, "Price");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePricesFollowTheQuotesWithoutAKeyPress()
    {
        var (dialog, service, provider) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        provider.Price = 120m;

        await WaitUntilAsync(() => service.GetQuote("AAPL")?.Price == 120m && dialog.RowsForTest[0].Quote?.Price == 120m, "the new price to reach the list");
        AssertScreenContains(Render(dialog), "+20.00%");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClosingStopsTheRefreshing()
    {
        var (dialog, service, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        dialog.Close();
        await service.LoopTask;
        var updated = service.LastUpdated;
        await Task.Delay(150);

        Assert.AreEqual(updated, service.LastUpdated);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheCursorStockIsDescribedBelowTheList()
    {
        var (dialog, _, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        var screen = Render(dialog);

        AssertScreenContains(screen, "day 95.00–115.00");
        AssertScreenContains(screen, "52w 50.00 ▕███▎    ▏ 200.00");
        AssertScreenContains(screen, "vol 1,234,567");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RemovingAsksFirstAndOnlyYesRemoves()
    {
        var (dialog, service, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('d'));
        Assert.IsTrue(dialog.IsConfirmingForTest);
        AssertScreenContains(Render(dialog), "Remove AAPL from the list?");
        await dialog.HandleKeyEventAsync(Char('n'));
        Assert.AreEqual(9, service.Watchlist.Count);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete));
        await dialog.HandleKeyEventAsync(Char('y'));

        await WaitUntilAsync(() => service.Watchlist.Count == 8 && dialog.RowsForTest.Count == 8, "AAPL to leave the list");
        Assert.IsFalse(dialog.RowsForTest.Any(r => r.Stock.Symbol == "AAPL"));
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASearchThatFailsWithAnUnexpectedError_SaysWhy_NotLeftSearching()
    {
        var (dialog, _, provider) = Create();
        provider.SearchFailure = new FormatException("reply was not JSON");
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('a'));
        dialog.InputBoxForTest.Text = "vodafone";
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        await WaitUntilAsync(() => dialog.MessageForTest.Contains("reply was not JSON"), "the failure to be said");
        Assert.IsFalse(dialog.MessageForTest.Contains("Searching"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AddingSearchesAcrossExchangesAndAddsTheChosenHit()
    {
        var (dialog, service, provider) = Create();
        provider.Hits.Add(new StockSearchHit("VOD", "Vodafone Group", "NASDAQ", "EQUITY"));
        provider.Hits.Add(new StockSearchHit("VOD.L", "Vodafone Group", "London", "EQUITY"));
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('a'));
        Assert.IsTrue(dialog.IsAddingForTest);
        dialog.InputBoxForTest.Text = "vodafone";
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        await WaitUntilAsync(() => dialog.HitsForTest.Count == 2 && dialog.HitRowsShownForTest == 2, "the hits to be listed");

        var screen = Render(dialog);
        AssertScreenContains(screen, "London");
        AssertScreenContains(screen, "NASDAQ");

        await WaitUntilAsync(() => dialog.MessageForTest.Contains("2 found"), "the search to be reported");
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        await WaitUntilAsync(() => service.Watchlist.Any(s => s.Symbol == "VOD.L"), "VOD.L to be added");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASearchWithNoHitsAddsTheTextAsASymbolOnTheSecondEnter()
    {
        var (dialog, service, _) = Create();
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('a'));
        dialog.InputBoxForTest.Text = "sap.de";
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        await WaitUntilAsync(() => dialog.MessageForTest.Contains("adds it as a symbol"), "the empty search to be reported");
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        await WaitUntilAsync(() => service.Watchlist.Any(s => s.Symbol == "SAP.DE"), "SAP.DE to be added");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASymbolNoOneQuotesIsRefusedInWords()
    {
        var (dialog, service, _) = Create();
        await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('a'));
        dialog.InputBoxForTest.Text = "nope";
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
        await WaitUntilAsync(() => dialog.MessageForTest.Contains("adds it as a symbol"), "the empty search to be reported");
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));

        await WaitUntilAsync(() => dialog.MessageForTest.StartsWith("Error: No quote for NOPE"), "the refusal");
        Assert.AreEqual(9, service.Watchlist.Count);
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeLeavesTheAddFlowBeforeItLeavesTheDialog()
    {
        var (dialog, _, _) = Create();
        await ShowAsync(dialog);
        await QuotesLandedAsync(dialog);

        await dialog.HandleKeyEventAsync(Char('a'));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(dialog.IsAddingForTest);
        AssertScreenContains(Render(dialog), "a:add");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnEmptyListSaysHowToStart()
    {
        var (dialog, service, _) = Create();
        foreach (var stock in service.Watchlist)
        {
            service.Remove(stock.Symbol);
        }

        await ShowAsync(dialog);

        AssertScreenContains(Render(dialog), "The watchlist is empty — press a to add a stock.");
        dialog.Close();
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(110, true, true, true)]
    [DataRow(65, true, true, false)]
    [DataRow(50, true, false, false)]
    [DataRow(45, false, false, false)]
    public void FormatColumns_DropsColumnsFromTheRight_SoTheCompanyNameKeepsRoom(int width, bool change, bool percent, bool exchange)
    {
        string row = StockBrowserDialog.FormatColumns("AAPL", "Apple Incorporated", "100.00", "+1.00", "+1.0%", "NASDAQ", width);

        Assert.IsTrue(row.Length <= width, row);
        Assert.AreEqual(change, row.Contains("+1.00"), row);
        Assert.AreEqual(percent, row.Contains("+1.0%"), row);
        Assert.AreEqual(exchange, row.Contains("NASDAQ"), row);
        Assert.IsTrue(row.Contains("100.00"), row);
        Assert.IsTrue(row.Contains("Apple Inc"), "the name keeps at least 13 characters: " + row);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FitParts_ShowsWholePartsFromTheFirstAndStopsBeforeOneThatDoesNotFit()
    {
        string[] parts = ["Stocks — 9 on the list", "live, updated 19:08:00"];

        Assert.AreEqual("Stocks — 9 on the list   live, updated 19:08:00", StockBrowserDialog.FitParts(parts, 60));
        Assert.AreEqual("Stocks — 9 on the list", StockBrowserDialog.FitParts(parts, 43), "the second part would not fit whole, so it is left out, not cut");
        Assert.AreEqual("Stocks — 9 on the list", StockBrowserDialog.FitParts(parts, 22));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FitParts_CutsTheFirstPartOnlyWhenItAloneIsWiderThanTheLine()
    {
        Assert.AreEqual("Apple Inc…", StockBrowserDialog.FitParts(["Apple Inc. common stock", "prev close 99"], 10));
        Assert.AreEqual(string.Empty, StockBrowserDialog.FitParts([], 10));
        Assert.AreEqual(string.Empty, StockBrowserDialog.FitParts(["a"], 0));
    }
}
