using DocumentFormat.OpenXml;
using A = DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Packaging;
using P = DocumentFormat.OpenXml.Presentation;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// A PowerPoint presentation: each slide is a section, and its text paragraphs (in shapes and table cells, in reading order) are its rows.
/// Editing a paragraph keeps its paragraph properties and the first run's formatting. A slide with no text has no row; it shows nothing to
/// edit.
/// </summary>
internal sealed class PresentationOfficeDocument : IOfficeDocument
{
    private readonly MemoryStream _stream;
    private readonly PresentationDocument _document;
    private readonly List<List<A.Paragraph>> _slides = [];

    /// <summary>Takes ownership of the stream, which holds the package.</summary>
    public PresentationOfficeDocument(MemoryStream stream)
    {
        _stream = stream;
        _document = PresentationDocument.Open(stream, true);
        PresentationPart presentation = _document.PresentationPart ?? throw new InvalidDataException("The presentation has no presentation part.");
        foreach (P.SlideId slideId in presentation.Presentation?.SlideIdList?.Elements<P.SlideId>() ?? [])
        {
            if (slideId.RelationshipId?.Value is { } relationship && presentation.GetPartById(relationship) is SlidePart slide)
            {
                _slides.Add([.. slide.Slide?.Descendants<A.Paragraph>() ?? []]);
            }
        }

        SectionNames = [.. Enumerable.Range(1, _slides.Count).Select(number => $"Slide {number}")];
    }

    public OfficeKind Kind => OfficeKind.Presentation;

    public IReadOnlyList<string> SectionNames { get; }

    public bool CanInsertRows => true;

    public int RowCount(int section) => _slides[section].Count;

    public int ColumnCount(int section) => 1;

    public string GetText(int section, int row, int column) => _slides[section][row].InnerText;

    public void SetText(int section, int row, int column, string text)
    {
        A.Paragraph paragraph = _slides[section][row];
        A.RunProperties? formatting = paragraph.Elements<A.Run>().FirstOrDefault()?.RunProperties?.CloneNode(true) as A.RunProperties;
        foreach (OpenXmlElement child in paragraph.ChildElements.Where(child => child is not A.ParagraphProperties and not A.EndParagraphRunProperties).ToList())
        {
            child.Remove();
        }

        if (text.Length == 0)
        {
            return;
        }

        A.Run run = new();
        if (formatting is not null)
        {
            run.AppendChild(formatting);
        }
        run.AppendChild(new A.Text(text));

        // The end-of-paragraph properties close the paragraph, so the run goes before them.
        if (paragraph.GetFirstChild<A.EndParagraphRunProperties>() is { } end)
        {
            end.InsertBeforeSelf(run);
        }
        else
        {
            paragraph.AppendChild(run);
        }
    }

    public void InsertRowAfter(int section, int row)
    {
        A.Paragraph added = new();
        _slides[section][row].InsertAfterSelf(added);
        _slides[section].Insert(row + 1, added);
    }

    public void DeleteRow(int section, int row)
    {
        A.Paragraph paragraph = _slides[section][row];

        // A text body keeps at least one paragraph, so the last one of a body is cleared rather than removed.
        if (paragraph.Parent is not { } parent || parent.Elements<A.Paragraph>().Count() == 1)
        {
            SetText(section, row, 0, string.Empty);
            return;
        }

        paragraph.Remove();
        _slides[section].RemoveAt(row);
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
