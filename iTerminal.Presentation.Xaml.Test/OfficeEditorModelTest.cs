using DocumentFormat.OpenXml.Packaging;
using iTerminal.Application.Formats.Services;
using iTerminal.Presentation.Xaml.Models;
using S = DocumentFormat.OpenXml.Spreadsheet;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class OfficeEditorModelTest
{
    private string _directory = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _directory = Path.Combine(Path.GetTempPath(), "office-editor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try { Directory.Delete(_directory, true); } catch { /* best effort */ }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Word_TheCursorMovesThroughParagraphsAndStopsAtTheEnds()
    {
        using OfficeEditorModel model = Open(WriteWord("report.docx", "First", "Second"));

        Assert.AreEqual("Paragraph 1", model.Address);
        Assert.AreEqual("First", model.CurrentText);
        Assert.IsTrue(model.Heading.StartsWith("report.docx", StringComparison.Ordinal));

        model.Move(1, 0);
        Assert.AreEqual("Second", model.CurrentText);
        model.Move(5, 0);
        Assert.AreEqual("Second", model.CurrentText, "The cursor stops at the last paragraph.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Save_WritesTheEditedTextBackToTheFile()
    {
        string path = WriteWord("letter.docx", "First");
        using OfficeEditorModel model = Open(path);

        Assert.IsTrue(model.SetCurrent("Changed"));
        Assert.IsTrue(model.IsDirty);
        model.Save();
        WaitUntil(() => { model.Tick(); return !model.IsDirty; });

        CollectionAssert.Contains(OfficeTextRenderer.RenderWord(path).ToList(), "Changed");
        Assert.AreEqual("Saved.", model.Status);
        Assert.IsEmpty(Directory.GetFiles(_directory, "*.tmp"), "The write goes through a temporary file, which is gone afterwards.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Delete_AsksFirstAndOnlyAYesRemovesTheParagraph()
    {
        using OfficeEditorModel model = Open(WriteWord("notes.docx", "First", "Second"));
        model.Move(1, 0);

        model.AskDelete();
        Assert.AreEqual(OfficePending.DeleteRow, model.Pending);
        StringAssert.Contains(model.Status, "y/n");

        Assert.AreEqual(OfficePending.DeleteRow, model.Answer(false));
        Assert.AreEqual(OfficePending.None, model.Pending);
        Assert.AreEqual("Second", model.CurrentText);
        Assert.IsFalse(model.IsDirty);

        model.AskDelete();
        model.Answer(true);
        Assert.AreEqual("First", model.CurrentText, "The cursor moves back onto the paragraph before the deleted one.");
        Assert.IsTrue(model.IsDirty);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Discard_IsAskedAndAnsweredLikeDelete()
    {
        using OfficeEditorModel model = Open(WriteWord("draft.docx", "Text"));

        model.AskDiscard();

        Assert.AreEqual(OfficePending.Discard, model.Pending);
        Assert.AreEqual(OfficePending.Discard, model.Answer(true));
        Assert.AreEqual(OfficePending.None, model.Pending);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Insert_AddsAParagraphAfterTheCursorAndMovesOntoIt()
    {
        using OfficeEditorModel model = Open(WriteWord("list.docx", "One"));

        model.InsertRow();

        Assert.AreEqual("Paragraph 2", model.Address);
        Assert.AreEqual(string.Empty, model.CurrentText);
        Assert.IsTrue(model.IsDirty);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_TheHeadingNamesTheCellAndTheGridShowsColumnLetters()
    {
        using OfficeEditorModel model = Open(WriteWorkbook(Path.Combine(_directory, "sheet.xlsx")));
        model.Resize(10);

        Assert.AreEqual("A1", model.Address);
        Assert.AreEqual("Name", model.CurrentText);
        StringAssert.StartsWith(model.Lines[0].TrimStart(), "A");
        StringAssert.Contains(model.Lines[0], "B");

        model.Move(1, 1);
        Assert.AreEqual("B2", model.Address);
        Assert.AreEqual("42", model.CurrentText);
        Assert.IsTrue(model.Lines.Any(line => line.StartsWith('>')), "The row under the cursor is marked.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_HasNoRowsToInsert()
    {
        using OfficeEditorModel model = Open(WriteWorkbook(Path.Combine(_directory, "grid.xlsx")));

        model.InsertRow();

        Assert.IsFalse(model.IsDirty);
        StringAssert.Contains(model.Status, "grid");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFileThatCannotBeOpenedSaysSo()
    {
        string missing = Path.Combine(_directory, "missing.docx");
        using OfficeEditorModel model = new(missing);

        WaitUntil(() => { model.Tick(); return model.Heading.Contains("could not be opened", StringComparison.Ordinal); });

        Assert.IsFalse(model.IsReady);
        Assert.IsFalse(model.CanEdit);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Save_AsksBeforeItOverwritesAFileChangedOnDisk()
    {
        string path = WriteWord("shared.docx", "Mine");
        using OfficeEditorModel model = Open(path);
        model.SetCurrent("Changed");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));

        model.Save();

        Assert.AreEqual(OfficePending.Overwrite, model.Pending);
        Assert.IsFalse(model.Saving);
        model.Answer(true);
        WaitUntil(() => { model.Tick(); return !model.IsDirty; });
        CollectionAssert.Contains(OfficeTextRenderer.RenderWord(path).ToList(), "Changed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_TheCellUnderTheCursorIsBracketedAndColumnsFitTheWidth()
    {
        using OfficeEditorModel model = Open(WriteWorkbook(Path.Combine(_directory, "narrow.xlsx")));

        model.Resize(10, 40);
        model.Move(1, 1);

        Assert.IsTrue(model.Lines.All(line => line.Length <= 40));
        StringAssert.Contains(model.Lines.Single(line => line.StartsWith('>')), "[42");
    }

    private static OfficeEditorModel Open(string path)
    {
        OfficeEditorModel model = new(path);
        WaitUntil(() => { model.Tick(); return model.IsReady; });
        return model;
    }

    /// <summary>The model reads on a background task; this waits for it, with a limit, so a stuck read fails the test rather than hanging it.</summary>
    private static void WaitUntil(Func<bool> done)
    {
        for (int attempt = 0; attempt < 1000 && !done(); attempt++)
        {
            Thread.Sleep(10);
        }
    }

    private string WriteWord(string name, params string[] paragraphs)
    {
        string path = Path.Combine(_directory, name);
        using WordprocessingDocument document = WordprocessingDocument.Create(path, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        MainDocumentPart main = document.AddMainDocumentPart();
        main.Document = new W.Document(new W.Body());
        foreach (string text in paragraphs)
        {
            main.Document.Body!.AppendChild(new W.Paragraph(new W.Run(new W.Text(text))));
        }
        return path;
    }

    /// <summary>Sheet "Data" with A1 "Name" and B2 42.</summary>
    private static string WriteWorkbook(string path)
    {
        using SpreadsheetDocument document = SpreadsheetDocument.Create(path, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook);
        WorkbookPart workbook = document.AddWorkbookPart();
        workbook.Workbook = new S.Workbook();
        WorksheetPart sheet = workbook.AddNewPart<WorksheetPart>();
        S.InlineString inline = new();
        inline.AppendChild(new S.Text("Name"));
        S.SheetData data = new();
        data.AppendChild(new S.Row(new S.Cell { CellReference = "A1", DataType = S.CellValues.InlineString, InlineString = inline }) { RowIndex = 1U });
        data.AppendChild(new S.Row(new S.Cell { CellReference = "B2", CellValue = new S.CellValue("42") }) { RowIndex = 2U });
        sheet.Worksheet = new S.Worksheet(data);
        workbook.Workbook.AppendChild(new S.Sheets(new S.Sheet { Name = "Data", SheetId = 1U, Id = workbook.GetIdOfPart(sheet) }));
        return path;
    }
}
