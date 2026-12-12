using iTerminal.Presentation.Dialogs.Viewers;
using System.Text;
using iTerminal.Application.Formats.Csv;
using iConsole.Tabular;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Model;
using iConsole.Services;
using iConsole.Test.Tabular;
using Moq;

namespace iTerminal.Presentation.Dialogs.Test.Viewers;

[TestClass]
public class CsvViewerDialogTest
{
    private static CsvViewerDialog CreateDialog(string path, string text) => CreateDialog(path, Encoding.UTF8.GetBytes(text));

    private static CsvViewerDialog CreateDialog(string path, byte[] content, IGridQueryAssistant? assistant = null)
    {
        var document = new Url(path);
        Mock<IMemoryFile> file = new();
        file.SetupGet(f => f.Content).Returns(content);
        Mock<IContentModel> fileSystem = new();
        fileSystem.Setup(f => f.ReadFileAsync(document, It.IsAny<CancellationToken>())).ReturnsAsync(file.Object);
        Mock<IContentModelService> models = new();
        models.Setup(m => m.GetFocusedModel()).Returns(fileSystem.Object);
        return new CsvViewerDialog(models.Object, Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.Csv.CsvDocumentParser(), new iTerminal.Application.Formats.Csv.TableExporter(), Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(), new ThemeService(), Mock.Of<IPromptService>(), assistant) { Url = document };
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpensWithEveryRowAndTheCounts()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,1\nB,2\n");

        await dialog.OnInitializeAsync();

        Assert.AreEqual(2, dialog.Grid.RowCount);
        Assert.AreEqual(2, dialog.Grid.ColumnCount);
        Assert.AreEqual("2 of 2 row(s), 2 column(s)", dialog.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpensWithTheDefaultQueryEnteredAndEveryRowShown()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,1\nB,2\n");

        await dialog.OnInitializeAsync();
        dialog.StartQuery(dialog.QueryText);
        await dialog.QueryTask!;
        dialog.OnIdle();

        Assert.AreEqual("SELECT * FROM file", dialog.QueryText);
        Assert.AreEqual(2, dialog.Grid.RowCount);
        Assert.AreEqual(2, dialog.Grid.ColumnCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SortingDescendingAndFilteringTogetherShowTheRightRowsInOrder()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,5\nB,20\nC,\nD,100\n");
        await dialog.OnInitializeAsync();

        dialog.StartQuery("SELECT name WHERE amount < 50 ORDER BY amount DESC");
        await dialog.QueryTask!;
        dialog.OnIdle();

        Assert.AreEqual(2, dialog.Grid.RowCount, "the blank amount is not smaller than 50");
        Assert.AreEqual("B", dialog.Grid.CellAt(0, 0));
        Assert.AreEqual("A", dialog.Grid.CellAt(1, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATsvFileIsReadWithTabsEvenWhenItsValuesHaveCommas()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/notes.tsv", "name\tnote\nA\tone, two\n");

        await dialog.OnInitializeAsync();

        Assert.AreEqual('\t', dialog.Document!.Delimiter);
        Assert.AreEqual(2, dialog.Grid.ColumnCount);
        Assert.AreEqual("one, two", dialog.Grid.CellAt(0, 1));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AQueryLandsOnTheNextIdlePassAndTheStatusSaysHowManyMatched()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,1\nB,20\nC,30\n");
        await dialog.OnInitializeAsync();

        dialog.StartQuery("SELECT name WHERE amount > 10");
        await Task.WhenAny(dialog.QueryTask!);
        dialog.OnIdle();

        Assert.AreEqual(2, dialog.Grid.RowCount);
        Assert.AreEqual(1, dialog.Grid.ColumnCount);
        Assert.AreEqual("2 of 3 row(s), 1 column(s)", dialog.Status);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AQueryWithAnErrorKeepsTheRowsAndSaysWhy()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,1\n");
        await dialog.OnInitializeAsync();

        dialog.StartQuery("SELECT colour");
        await Task.WhenAny(dialog.QueryTask!);
        dialog.OnIdle();

        Assert.AreEqual(1, dialog.Grid.RowCount, "the grid keeps what it showed");
        StringAssert.Contains(dialog.Status, "'colour'");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnEmptyFileSaysSo()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/empty.csv", string.Empty);

        await dialog.OnInitializeAsync();

        Assert.AreEqual("The file is empty", dialog.Status);
    }

    // Windows-1250 bytes that are not valid UTF-8, so the first reading falls to the machine's ANSI page: what that page is differs
    // from machine to machine, which is why no test below asserts the cells of the first reading.
    private static byte[] Windows1250File() =>
        TextEncodings.Available.First(e => e.CodePage == 1250).GetBytes("t\u0171r\u0151,n\u00e9v\nalma,3");

    private static async Task<bool> PressAsync(CsvViewerDialog dialog, ConsoleKey key, bool shift = false)
    {
        bool handled = await dialog.HandleKeyEventAsync(new KeyEvent('\0', key, shift, false, false));
        if (dialog.SwitchTask is { } reread)
        {
            await reread;
            dialog.OnIdle();
        }

        return handled;
    }

    private static async Task SwitchToAsync(CsvViewerDialog dialog, int codePage)
    {
        for (int i = 0; i <= TextEncodings.Available.Count && dialog.Encoding!.CodePage != codePage; i++)
        {
            await PressAsync(dialog, ConsoleKey.F8);
        }

        Assert.AreEqual(codePage, dialog.Encoding!.CodePage);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileInALegacyCodePageOpensAndF8ReachesTheRightOne()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/hu.csv", Windows1250File());
        Assert.IsNull(dialog.Encoding, "nothing is read yet");

        await dialog.OnInitializeAsync();

        Assert.IsNotNull(dialog.Encoding);
        Assert.AreEqual(1, dialog.Grid.RowCount);
        Assert.AreEqual(2, dialog.Grid.ColumnCount);

        await SwitchToAsync(dialog, 1250);

        Assert.AreEqual("t\u0171r\u0151", dialog.Document!.Headers[0]);
        Assert.AreEqual("n\u00e9v", dialog.Document.Headers[1]);
        Assert.IsFalse(dialog.Document.Headers.Any(h => h.Contains('\uFFFD')));
        Assert.AreEqual("alma", dialog.Grid.CellAt(0, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF8GoesBackAndF8ComesBackToTheSameReading()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/hu.csv", Windows1250File());
        await dialog.OnInitializeAsync();
        await SwitchToAsync(dialog, 1250);

        await PressAsync(dialog, ConsoleKey.F8, shift: true);
        Assert.AreNotEqual(1250, dialog.Encoding!.CodePage);

        await PressAsync(dialog, ConsoleKey.F8);
        Assert.AreEqual(1250, dialog.Encoding.CodePage);
        Assert.AreEqual("t\u0171r\u0151", dialog.Document!.Headers[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheTitleNamesTheCurrentCodePage()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/hu.csv", Windows1250File());
        await dialog.OnInitializeAsync();
        StringAssert.Contains(dialog.Title, TextEncodings.DisplayName(dialog.Encoding!), "named as soon as the file is read");

        await PressAsync(dialog, ConsoleKey.F8);

        StringAssert.Contains(dialog.Title, TextEncodings.DisplayName(dialog.Encoding!));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AByteOrderMarkNeverReachesTheFirstHeaderUnderAnyCodePage()
    {
        byte[] file = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("name,amount\nA,1\n")];
        CsvViewerDialog dialog = CreateDialog("file:///data/bom.csv", file);
        await dialog.OnInitializeAsync();

        for (int i = 0; i < TextEncodings.Available.Count; i++)
        {
            string first = dialog.Document!.Headers.FirstOrDefault() ?? string.Empty;
            Assert.IsFalse(first.Contains('﻿') || first.Contains("ï»¿"), TextEncodings.DisplayName(dialog.Encoding!));
            await PressAsync(dialog, ConsoleKey.F8);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASwitchDropsTheResultOfAQueryThatWasRunning()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,1\nB,20\nC,30\n");
        await dialog.OnInitializeAsync();
        dialog.StartQuery("SELECT name WHERE amount > 10");
        Task<GridQueryResult> query = dialog.QueryTask!;

        await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.F8, false, false, false));
        // The switch cancels the query that was running, so it may end cancelled or, if it was already done, with its rows.
        try
        {
            await query;
        }
        catch (OperationCanceledException)
        {
        }

        CsvDocument reread = await dialog.SwitchTask!;
        dialog.OnIdle();

        // The next code page reads this UTF-8 file as UTF-16, so the rows differ from the query's two.
        Assert.AreSame(reread, dialog.Document);
        Assert.AreEqual(reread.Rows.Count, dialog.Grid.RowCount, "the new reading's rows, not the query's");
        Assert.AreNotEqual(2, dialog.Grid.RowCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F8InTheTextViewIsHandledAndChangesNothing()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/hu.csv", Windows1250File());
        await dialog.OnInitializeAsync();
        await dialog.ToggleTextModeAsync();
        Encoding? before = dialog.Encoding;

        bool handled = await PressAsync(dialog, ConsoleKey.F8);

        Assert.IsTrue(handled, "never falls through to the panel's Delete");
        Assert.AreSame(before, dialog.Encoding);
        Assert.IsNull(dialog.SwitchTask);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F8BeforeTheFileIsReadIsHandledAndChangesNothing()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/hu.csv", Windows1250File());

        bool handled = await PressAsync(dialog, ConsoleKey.F8, shift: true);

        Assert.IsTrue(handled);
        Assert.IsNull(dialog.Encoding);
        Assert.IsNull(dialog.SwitchTask);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void F8IsListedInTheKeyHints()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/a.csv", "a\n1\n");

        Assert.IsTrue(dialog.GetKeyHints().Any(h => h.Key == "F8"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DecodeNoLongerTurnsALegacyCodePageIntoReplacementCharacters()
    {
        Assert.AreNotEqual("\uFFFD", CsvViewerDialog.Decode([0xE9]));
        Assert.IsFalse(CsvViewerDialog.Decode(Windows1250File()).Contains('\uFFFD'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePathDecidesWhichFilesAreCsvAndWhichAreTsv()
    {
        Assert.IsTrue(CsvFileTypes.IsCsvFile("/x/a.csv"));
        Assert.IsTrue(CsvFileTypes.IsCsvFile("/x/a.TSV"));
        Assert.IsFalse(CsvFileTypes.IsCsvFile("/x/a.txt"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadsTheFileFromTheLastPanelWhenNoModelHasFocus()
    {
        // Inside a dialog the focused model is null; the file lives on the panel that was focused before the dialog opened.
        var document = new Url("file:///data/sales.csv");
        Mock<IMemoryFile> file = new();
        file.SetupGet(f => f.Content).Returns(Encoding.UTF8.GetBytes("name,amount\nA,1\nB,2\n"));
        Mock<IContentModel> panel = new();
        panel.Setup(f => f.ReadFileAsync(document, It.IsAny<CancellationToken>())).ReturnsAsync(file.Object);
        Mock<IContentModelService> models = new();
        models.Setup(m => m.GetFocusedModel()).Returns((IContentModel?)null);
        models.Setup(m => m.GetLastContentModel()).Returns(panel.Object);
        var dialog = new CsvViewerDialog(models.Object, Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.Csv.CsvDocumentParser(), new iTerminal.Application.Formats.Csv.TableExporter(), Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(), new ThemeService(), Mock.Of<IPromptService>()) { Url = document };

        await dialog.OnInitializeAsync();

        Assert.AreEqual(2, dialog.Grid.RowCount);
        Assert.AreEqual(2, dialog.Grid.ColumnCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AQuestionDraftsAQueryIntoTheLineAndRunsOnlyOnEnter()
    {
        FakeGridQueryAssistant assistant = new("SELECT name WHERE amount > 10");
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", Encoding.UTF8.GetBytes("name,amount\nA,5\nB,20\nC,30\nD,1\n"), assistant);
        await dialog.OnInitializeAsync();

        dialog.SetQueryText("? names of the big sales");
        await dialog.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));
        await dialog.DraftTask!;
        dialog.OnIdle();

        Assert.AreEqual("names of the big sales", assistant.Question);
        Assert.AreEqual("SELECT name WHERE amount > 10", dialog.QueryText, "the draft is in the query line");
        Assert.AreEqual(4, dialog.Grid.RowCount, "nothing ran yet: the grid still shows every row");
        StringAssert.Contains(dialog.Status, "press Enter");

        await dialog.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));
        await dialog.QueryTask!;
        dialog.OnIdle();

        Assert.AreEqual(2, dialog.Grid.RowCount, "Enter runs the draft like any query");
        Assert.AreEqual(1, assistant.Calls);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ADraftNamingAColumnTheFileLacksIsNotPutInTheLine()
    {
        FakeGridQueryAssistant assistant = new("SELECT salary WHERE amount > 10");
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", Encoding.UTF8.GetBytes("name,amount\nA,5\n"), assistant);
        await dialog.OnInitializeAsync();

        dialog.SetQueryText("? salaries");
        await dialog.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));
        await dialog.DraftTask!;
        dialog.OnIdle();

        Assert.AreEqual("? salaries", dialog.QueryText, "the question stays, so it can be edited");
        StringAssert.Contains(dialog.Status, "salary");
        Assert.AreEqual(1, dialog.Grid.RowCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithoutAiTheQuestionSaysSoAndAsksNothing()
    {
        CsvViewerDialog dialog = CreateDialog("file:///data/sales.csv", "name,amount\nA,5\n");
        await dialog.OnInitializeAsync();

        dialog.SetQueryText("? anything");
        await dialog.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));
        dialog.OnIdle();

        Assert.AreEqual("? anything", dialog.QueryText);
        StringAssert.Contains(dialog.Status, "AI is not set up");
    }
}
