using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// A Word document's body as its top-level paragraphs, one per row. Tables are kept as they are and are not shown. Editing a paragraph
/// keeps its paragraph properties and the first run's formatting, and drops the other runs.
/// </summary>
internal sealed class WordOfficeDocument : IOfficeDocument
{
    private readonly MemoryStream _stream;
    private readonly WordprocessingDocument _document;
    private readonly List<Paragraph> _paragraphs;

    /// <summary>Takes ownership of the stream, which holds the package.</summary>
    public WordOfficeDocument(MemoryStream stream)
    {
        _stream = stream;
        _document = WordprocessingDocument.Open(stream, true);
        MainDocumentPart main = _document.MainDocumentPart ?? throw new InvalidDataException("The document has no main part.");
        Body body = main.Document?.Body ?? throw new InvalidDataException("The document has no body.");
        _paragraphs = [.. body.Elements<Paragraph>()];
        if (_paragraphs.Count == 0)
        {
            // A body with no paragraph has no row to type into; one empty paragraph gives it one.
            Paragraph first = new();
            body.PrependChild(first);
            _paragraphs.Add(first);
        }
    }

    public OfficeKind Kind => OfficeKind.Word;

    public IReadOnlyList<string> SectionNames { get; } = ["Document"];

    public bool CanInsertRows => true;

    public int RowCount(int section) => section == 0 ? _paragraphs.Count : 0;

    public int ColumnCount(int section) => 1;

    public string GetText(int section, int row, int column) => _paragraphs[row].InnerText;

    public void SetText(int section, int row, int column, string text)
    {
        Paragraph paragraph = _paragraphs[row];
        RunProperties? formatting = paragraph.Elements<Run>().FirstOrDefault()?.RunProperties?.CloneNode(true) as RunProperties;
        foreach (OpenXmlElement child in paragraph.ChildElements.Where(child => child is not ParagraphProperties).ToList())
        {
            child.Remove();
        }

        if (text.Length == 0)
        {
            return;
        }

        Run run = new();
        if (formatting is not null)
        {
            run.AppendChild(formatting);
        }
        run.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        paragraph.AppendChild(run);
    }

    public void InsertRowAfter(int section, int row)
    {
        Paragraph added = new();
        _paragraphs[row].InsertAfterSelf(added);
        _paragraphs.Insert(row + 1, added);
    }

    public void DeleteRow(int section, int row)
    {
        Paragraph paragraph = _paragraphs[row];
        // A paragraph that ends a section holds its page layout: it is cleared, not removed, so the layout stays.
        if (_paragraphs.Count == 1 || paragraph.ParagraphProperties?.SectionProperties is not null)
        {
            SetText(section, row, 0, string.Empty);
            return;
        }

        paragraph.Remove();
        _paragraphs.RemoveAt(row);
    }

    public byte[] Save()
    {
        using MemoryStream output = new();
        _document.Clone(output);
        return output.ToArray();
    }

    public void Dispose()
    {
        _document.Dispose();
        _stream.Dispose();
    }
}
