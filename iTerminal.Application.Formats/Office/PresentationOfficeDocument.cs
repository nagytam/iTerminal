using DocumentFormat.OpenXml;
using A = DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Packaging;
using P = DocumentFormat.OpenXml.Presentation;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// A PowerPoint presentation: each slide is a section, and its text paragraphs (in shapes and table cells, in reading order) are its rows.
/// Editing a paragraph changes only the
/// characters that differ, so the formatting of the rest stays. A slide with no text has no row; it shows nothing to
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

    public string GetText(int section, int row, int column) => string.Concat(Atoms(_slides[section][row]).Select(atom => atom.Value));

    public void SetText(int section, int row, int column, string text)
    {
        A.Paragraph paragraph = _slides[section][row];
        List<(OpenXmlElement Element, string Value)> atoms = Atoms(paragraph);

        // A line break of a slide is an element between runs, so a typed one becomes a space; the ones already there are kept.
        string wanted = TextSplicer.Printable(text);
        if (wanted.Count(character => character == '\n') > atoms.Count(atom => atom.Element is A.Break))
        {
            wanted = wanted.Replace('\n', ' ');
        }

        TextSplicer.Replace(atoms, wanted, (anchor, before) =>
        {
            A.Text added = new(string.Empty);
            A.Run run = new(added);
            A.EndParagraphRunProperties? end = paragraph.GetFirstChild<A.EndParagraphRunProperties>();
            if (anchor is null && end is not null)
            {
                // The empty paragraph's font and size are on its end mark; the typed text takes them.
                A.RunProperties properties = new();
                properties.SetAttributes(end.GetAttributes());
                properties.Append(end.ChildElements.Select(child => child.CloneNode(true)));
                run.RunProperties = properties;
            }

            if (anchor is not null && before)
            {
                anchor.InsertBeforeSelf(run);
            }
            else if (anchor is not null)
            {
                anchor.InsertAfterSelf(run);
            }
            else if (end is not null)
            {
                end.InsertBeforeSelf(run);
            }
            else
            {
                paragraph.AppendChild(run);
            }

            return added;
        });
    }

    public void InsertRowAfter(int section, int row)
    {
        // The new paragraph keeps the bullet, the level and the font of the one before it.
        A.Paragraph source = _slides[section][row];
        A.Paragraph added = new();
        if (source.ParagraphProperties?.CloneNode(true) is A.ParagraphProperties properties)
        {
            added.ParagraphProperties = properties;
        }
        if (source.GetFirstChild<A.EndParagraphRunProperties>()?.CloneNode(true) is A.EndParagraphRunProperties end)
        {
            added.AppendChild(end);
        }

        source.InsertAfterSelf(added);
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

    private static List<(OpenXmlElement Element, string Value)> Atoms(A.Paragraph paragraph)
    {
        List<(OpenXmlElement, string)> atoms = [];
        foreach (OpenXmlElement element in paragraph.Descendants())
        {
            if (element is A.Text text)
            {
                atoms.Add((text, text.Text));
            }
            else if (element is A.Break)
            {
                atoms.Add((element, "\n"));
            }
        }

        return atoms;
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
