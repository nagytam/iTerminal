using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using iTerminal.Application.Formats.Office;
using iTerminal.Application.Formats.Services;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;
using S = DocumentFormat.OpenXml.Spreadsheet;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace iTerminal.Application.Formats.Test.Office;

[TestClass]
public class OfficeDocumentsTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void KindOf_ChoosesTheFamilyByExtension()
    {
        Assert.AreEqual(OfficeKind.Word, OfficeDocuments.KindOf("letter.DOCX"));
        Assert.AreEqual(OfficeKind.Word, OfficeDocuments.KindOf("template.dotm"));
        Assert.AreEqual(OfficeKind.Spreadsheet, OfficeDocuments.KindOf("book.xlsm"));
        Assert.AreEqual(OfficeKind.Presentation, OfficeDocuments.KindOf("deck.pptx"));
        Assert.IsNull(OfficeDocuments.KindOf("notes.txt"));
        Assert.IsNull(OfficeDocuments.KindOf("old.doc"), "The binary Word format is read, not edited.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Word_RowsAreTheBodyParagraphs()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWord("First", "Second"), OfficeKind.Word);

        Assert.AreEqual(1, document.SectionNames.Count);
        Assert.AreEqual(2, document.RowCount(0));
        Assert.AreEqual(1, document.ColumnCount(0));
        Assert.AreEqual("Second", document.GetText(0, 1, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Word_EditsAreWrittenBackAndRead()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWord("First", "Second"), OfficeKind.Word);
        document.SetText(0, 0, 0, "Changed");
        document.InsertRowAfter(0, 0);
        document.SetText(0, 1, 0, "Inserted");
        document.DeleteRow(0, 2);
        byte[] saved = document.Save();

        List<string> lines = [.. OfficeTextRenderer.RenderWord(saved).Where(line => line.Length > 0)];
        CollectionAssert.AreEqual(new[] { "Changed", "Inserted" }, lines);
        using IOfficeDocument reopened = OfficeDocuments.Open(saved, OfficeKind.Word);
        Assert.AreEqual(2, reopened.RowCount(0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Word_DeletingTheLastParagraphClearsIt()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWord("Only"), OfficeKind.Word);

        document.DeleteRow(0, 0);

        Assert.AreEqual(1, document.RowCount(0), "A body keeps one paragraph to type into.");
        Assert.AreEqual(string.Empty, document.GetText(0, 0, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_ReadsCellsByAddress()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWorkbook(), OfficeKind.Spreadsheet);

        Assert.AreEqual("Data", document.SectionNames[0]);
        Assert.AreEqual(3, document.RowCount(0), "Two used rows and one empty row to type into.");
        Assert.AreEqual(4, document.ColumnCount(0), "Three used columns and one empty column.");
        Assert.AreEqual("Name", document.GetText(0, 0, 0));
        Assert.AreEqual("42", document.GetText(0, 1, 1));
        Assert.AreEqual("Shared", document.GetText(0, 0, 2), "A cell that points into the shared string table reads its text.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_WritesNumbersTextsFormulasAndNewCells()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWorkbook(), OfficeKind.Spreadsheet);
        document.SetText(0, 1, 1, "43.5");
        document.SetText(0, 2, 0, "=B2*2");
        document.SetText(0, 4, 0, "TRUE");
        document.SetText(0, 6, 3, "new");
        byte[] saved = document.Save();

        Assert.AreEqual("43.5", document.GetText(0, 1, 1));
        Assert.AreEqual("=B2*2", document.GetText(0, 2, 0), "A formula that was never calculated shows itself.");
        Assert.AreEqual("TRUE", document.GetText(0, 4, 0));
        Assert.IsTrue(OfficeTextRenderer.RenderSpreadsheet(saved).Any(line => line.Contains("new", StringComparison.Ordinal)));

        using SpreadsheetDocument package = SpreadsheetDocument.Open(new MemoryStream(saved), false);
        S.Cell formula = package.WorkbookPart!.WorksheetParts.First().Worksheet.Descendants<S.Cell>().First(cell => cell.CellReference?.Value == "A3");
        Assert.AreEqual("B2*2", formula.CellFormula?.Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Spreadsheet_CannotInsertRows()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreateWorkbook(), OfficeKind.Spreadsheet);

        Assert.IsFalse(document.CanInsertRows);
        Assert.ThrowsExactly<NotSupportedException>(() => document.InsertRowAfter(0, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Presentation_RowsAreTheTextParagraphsOfEachSlide()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreatePresentation("Hello", "World"), OfficeKind.Presentation);

        CollectionAssert.AreEqual(new[] { "Slide 1" }, document.SectionNames.ToList());
        Assert.AreEqual(2, document.RowCount(0));
        Assert.AreEqual("World", document.GetText(0, 1, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Presentation_EditsAreWrittenBackAndRead()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreatePresentation("Hello", "World"), OfficeKind.Presentation);
        document.SetText(0, 0, 0, "Hi");
        document.InsertRowAfter(0, 1);
        document.SetText(0, 2, 0, "Last");
        document.DeleteRow(0, 0);
        byte[] saved = document.Save();

        using IOfficeDocument reopened = OfficeDocuments.Open(saved, OfficeKind.Presentation);
        Assert.AreEqual(2, reopened.RowCount(0));
        Assert.AreEqual("World", reopened.GetText(0, 0, 0));
        Assert.AreEqual("Last", reopened.GetText(0, 1, 0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Presentation_DeletingTheLastParagraphOfAShapeClearsIt()
    {
        using IOfficeDocument document = OfficeDocuments.Open(CreatePresentation("Only"), OfficeKind.Presentation);

        document.DeleteRow(0, 0);

        Assert.AreEqual(1, document.RowCount(0));
        Assert.AreEqual(string.Empty, document.GetText(0, 0, 0));
    }

    private static byte[] CreateWord(params string[] paragraphs)
    {
        using MemoryStream stream = new();
        using (WordprocessingDocument document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            MainDocumentPart main = document.AddMainDocumentPart();
            main.Document = new W.Document(new W.Body());
            foreach (string text in paragraphs)
            {
                main.Document.Body!.AppendChild(new W.Paragraph(new W.Run(new W.Text(text))));
            }
        }

        return stream.ToArray();
    }

    /// <summary>Sheet "Data": A1 "Name", B1 "Qty", A2 "Apples", B2 42, and C1 from the shared string table.</summary>
    private static byte[] CreateWorkbook()
    {
        using MemoryStream stream = new();
        using (SpreadsheetDocument document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            WorkbookPart workbook = document.AddWorkbookPart();
            workbook.Workbook = new S.Workbook();
            SharedStringTablePart strings = workbook.AddNewPart<SharedStringTablePart>();
            strings.SharedStringTable = new S.SharedStringTable(new S.SharedStringItem(new S.Text("Shared")));

            WorksheetPart sheet = workbook.AddNewPart<WorksheetPart>();
            S.SheetData data = new();
            data.AppendChild(new S.Row(
                InlineCell("A1", "Name"),
                InlineCell("B1", "Qty"),
                new S.Cell { CellReference = "C1", DataType = S.CellValues.SharedString, CellValue = new S.CellValue("0") }) { RowIndex = 1U });
            data.AppendChild(new S.Row(
                InlineCell("A2", "Apples"),
                new S.Cell { CellReference = "B2", CellValue = new S.CellValue("42") }) { RowIndex = 2U });
            sheet.Worksheet = new S.Worksheet(data);

            workbook.Workbook.AppendChild(new S.Sheets(new S.Sheet { Name = "Data", SheetId = 1U, Id = workbook.GetIdOfPart(sheet) }));
        }

        return stream.ToArray();
    }

    private static S.Cell InlineCell(string reference, string text)
    {
        S.InlineString inline = new();
        inline.AppendChild(new S.Text(text));
        return new S.Cell { CellReference = reference, DataType = S.CellValues.InlineString, InlineString = inline };
    }

    /// <summary>One slide whose single shape holds one paragraph per text.</summary>
    private static byte[] CreatePresentation(params string[] paragraphs)
    {
        using MemoryStream stream = new();
        using (PresentationDocument document = PresentationDocument.Create(stream, PresentationDocumentType.Presentation))
        {
            PresentationPart presentation = document.AddPresentationPart();
            presentation.Presentation = new P.Presentation(new P.SlideIdList());

            SlidePart slide = presentation.AddNewPart<SlidePart>();
            P.TextBody body = new(new A.BodyProperties(), new A.ListStyle());
            foreach (string text in paragraphs)
            {
                body.AppendChild(new A.Paragraph(new A.Run(new A.Text(text))));
            }

            P.Shape shape = new(
                new P.NonVisualShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 2U, Name = "Text" },
                    new P.NonVisualShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.ShapeProperties(),
                body);
            P.ShapeTree tree = new(
                new P.NonVisualGroupShapeProperties(
                    new P.NonVisualDrawingProperties { Id = 1U, Name = string.Empty },
                    new P.NonVisualGroupShapeDrawingProperties(),
                    new P.ApplicationNonVisualDrawingProperties()),
                new P.GroupShapeProperties(),
                shape);
            slide.Slide = new P.Slide(new P.CommonSlideData(tree));

            presentation.Presentation.SlideIdList!.AppendChild(new P.SlideId { Id = 256U, RelationshipId = presentation.GetIdOfPart(slide) });
        }

        return stream.ToArray();
    }
}
