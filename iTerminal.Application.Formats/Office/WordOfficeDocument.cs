using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace iTerminal.Application.Formats.Office;

/// <summary>
/// A Word document's body as its paragraphs, one per row, those in tables and content controls included. Text boxes are not shown.
/// Editing a paragraph changes only the characters that differ, so its other formatting, pictures, links and notes stay.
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
        _paragraphs = [.. body.Descendants<Paragraph>().Where(paragraph => !paragraph.Ancestors<Paragraph>().Any())];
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

    public string GetText(int section, int row, int column) => string.Concat(Atoms(_paragraphs[row]).Select(atom => atom.Value));

    public void SetText(int section, int row, int column, string text)
    {
        Paragraph paragraph = _paragraphs[row];
        TextSplicer.Replace(Atoms(paragraph), TextSplicer.Printable(text), (anchor, before) =>
        {
            Text added = new(string.Empty);
            if (anchor is null)
            {
                paragraph.AppendChild(new Run(added));
            }
            else if (before)
            {
                anchor.InsertBeforeSelf(added);
            }
            else
            {
                anchor.InsertAfterSelf(added);
            }

            return added;
        });

        // A tab or a line break typed into the text is an element of its own in the run.
        foreach (Text node in Atoms(paragraph).Select(atom => atom.Element).OfType<Text>().Where(node => node.Text.AsSpan().IndexOfAny('\t', '\n') >= 0).ToList())
        {
            SplitControls(node);
        }
    }

    public void InsertRowAfter(int section, int row)
    {
        // As Enter in Word: the new paragraph keeps the style, the list level and the alignment, not the section break.
        Paragraph added = new();
        if (_paragraphs[row].ParagraphProperties?.CloneNode(true) is ParagraphProperties properties)
        {
            properties.SectionProperties = null;
            added.ParagraphProperties = properties;
        }

        _paragraphs[row].InsertAfterSelf(added);
        _paragraphs.Insert(row + 1, added);
    }

    public void DeleteRow(int section, int row)
    {
        Paragraph paragraph = _paragraphs[row];
        // Cleared, not removed: the last paragraph, one that holds a section's page layout, and one a table cell cannot do without.
        bool needed = _paragraphs.Count == 1
            || paragraph.ParagraphProperties?.SectionProperties is not null
            || (paragraph.Parent is not Body and { } parent && parent.Elements<Paragraph>().Count() == 1)
            || (paragraph.Parent is TableCell && paragraph.NextSibling() is null && paragraph.PreviousSibling() is not Paragraph);
        if (needed)
        {
            SetText(section, row, 0, string.Empty);
            return;
        }

        paragraph.Remove();
        _paragraphs.RemoveAt(row);
    }

    /// <summary>The paragraph's own visible characters in reading order; a text box's paragraphs and moved-away text are not its own.</summary>
    private static List<(OpenXmlElement Element, string Value)> Atoms(Paragraph paragraph)
    {
        List<(OpenXmlElement, string)> atoms = [];
        foreach (OpenXmlElement element in paragraph.Descendants())
        {
            string? value = element switch
            {
                Text text => text.Text,
                TabChar => "\t",
                Break or CarriageReturn => "\n",
                NoBreakHyphen => "\u2011",
                _ => null,
            };
            if (value is not null && element.Ancestors<Paragraph>().First() == paragraph && !element.Ancestors<MoveFromRun>().Any())
            {
                atoms.Add((element, value));
            }
        }

        return atoms;
    }

    private static void SplitControls(Text node)
    {
        string value = node.Text;
        int start = 0;
        for (int index = 0; index <= value.Length; index++)
        {
            if (index < value.Length && value[index] is not ('\t' or '\n'))
            {
                continue;
            }

            if (index > start)
            {
                node.InsertBeforeSelf(new Text(value[start..index]) { Space = SpaceProcessingModeValues.Preserve });
            }
            if (index < value.Length)
            {
                node.InsertBeforeSelf<OpenXmlElement>(value[index] == '\t' ? new TabChar() : new Break());
            }
            start = index + 1;
        }

        node.Remove();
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
