using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using A = DocumentFormat.OpenXml.Drawing;
using P = DocumentFormat.OpenXml.Presentation;
using W = DocumentFormat.OpenXml.Wordprocessing;

using iConsole.Services;
namespace iTerminal.Application.Formats.Services;

/// <summary>
/// Turns Office Open XML documents into lines a terminal can show: Word as headings, bullets and
/// box-drawn tables, Excel as one grid per sheet with column letters and row numbers, PowerPoint as
/// one framed section per slide with its title, outline and speaker notes.
///
/// <para>Everything is read through the Open XML SDK the converter already uses, so there is no Office
/// interop and no process to start. The renderers never throw for a damaged document: they return what
/// they could read, with a final line saying the rest was unreadable.</para>
/// </summary>
public static class OfficeTextRenderer
{
    /// <summary>Rows and columns past these are left out of a sheet, with a line saying so.</summary>
    internal const int MaxSheetRows = 5000;
    internal const int MaxSheetColumns = 100;

    private const int MaxSheetColumnWidth = 30;
    private const int TableBudgetWidth = 110;

    internal readonly record struct GridCell(string Text, bool RightAligned = false);

    public static IReadOnlyList<string> RenderWord(string path) => RenderWord(File.ReadAllBytes(path));

    /// <summary>
    /// Renders a Word document from its bytes, so a document on any drive (SFTP, SMB, archive) reads the same as a
    /// local one. Covers .docx, .docm, .dotx and .dotm: the package is the same, only the main part's type differs.
    /// </summary>
    public static IReadOnlyList<string> RenderWord(byte[] content)
    {
        List<string> lines = [];
        try
        {
            using MemoryStream stream = new(content);
            using WordprocessingDocument doc = WordprocessingDocument.Open(stream, false);
            MainDocumentPart? main = doc.MainDocumentPart;

            foreach (HeaderPart header in main?.HeaderParts ?? [])
            {
                if (header.Header is { } headerRoot)
                {
                    AppendWordBlocks(lines, headerRoot, "Header");
                }
            }

            if (main?.Document?.Body is { } body)
            {
                AppendWordBlocks(lines, body, null);
            }

            foreach (FooterPart footer in main?.FooterParts ?? [])
            {
                if (footer.Footer is { } footerRoot)
                {
                    AppendWordBlocks(lines, footerRoot, "Footer");
                }
            }
        }
        catch (Exception exception)
        {
            lines.Add($"[Could not read the document: {exception.Message}]");
        }

        return Trim(lines);
    }

    /// <summary>
    /// Renders an OpenDocument text file (.odt/.ott) the way <see cref="RenderWord"/> renders Word: headings,
    /// bullets and box-drawn tables. An ODT is a zip whose <c>content.xml</c> holds the body; it is read with
    /// the BCL's zip and XML readers.
    /// </summary>
    public static ReaderText RenderOpenDocumentText(string path) => RenderOpenDocumentText(File.ReadAllBytes(path));

    /// <summary>
    /// The same as <see cref="RenderOpenDocumentText(string)"/>, from the file's bytes. A flat .fodt is read too.
    /// </summary>
    public static ReaderText RenderOpenDocumentText(byte[] content)
    {
        List<string> lines = [];
        try
        {
            XDocument document = LoadOpenDocumentContent(content);
            XElement? body = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "text");
            if (body is not null)
            {
                AppendOdfBlocks(lines, body, 0);
            }
        }
        catch (Exception exception)
        {
            return ReaderText.Failed($"Could not read the document: {exception.Message}", lines);
        }

        return ReaderText.Of(Trim(lines));
    }

    /// <summary>
    /// Renders an OpenDocument spreadsheet (.ods/.ots) the way <see cref="RenderSpreadsheet"/> renders Excel: one
    /// grid per sheet with column letters and row numbers. Cells show the text the spreadsheet displays (so a
    /// date or a percentage looks as it does there), falling back to the stored value. Empty rows and columns,
    /// which an ODS repeats by the million to fill out a sheet, are skipped, not expanded.
    /// </summary>
    public static ReaderText RenderOpenDocumentSpreadsheet(string path) => RenderOpenDocumentSpreadsheet(File.ReadAllBytes(path));

    /// <summary>
    /// The same as <see cref="RenderOpenDocumentSpreadsheet(string)"/>, from the file's bytes. A flat .fods is read too.
    /// </summary>
    public static ReaderText RenderOpenDocumentSpreadsheet(byte[] content)
    {
        List<string> lines = [];
        try
        {
            XDocument document = LoadOpenDocumentContent(content);
            XElement? spreadsheet = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "spreadsheet");
            foreach (XElement table in spreadsheet?.Elements(TableNs + "table") ?? [])
            {
                AppendHeading(lines, (string?)table.Attribute(TableNs + "name") ?? "(sheet)");
                AppendOdfSheet(lines, table);
                lines.Add(string.Empty);
            }
        }
        catch (Exception exception)
        {
            return ReaderText.Failed($"Could not read the workbook: {exception.Message}", lines);
        }

        return ReaderText.Of(Trim(lines));
    }

    /// <summary>
    /// Renders an OpenDocument presentation (.odp/.otp) the way <see cref="RenderPresentation"/> renders PowerPoint:
    /// one framed section per slide with its title, outline and speaker notes. Takes the file's bytes rather than
    /// a path, so a presentation on any drive (an SSH or archive one included) can be read.
    /// </summary>
    public static ReaderText RenderOpenDocumentPresentation(byte[] content)
    {
        List<string> lines = [];
        try
        {
            XDocument document = LoadOpenDocumentContent(content);
            XElement? presentation = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "presentation");
            int number = 0;
            foreach (XElement page in presentation?.Elements(DrawNs + "page") ?? [])
            {
                number++;
                AppendOdfSlide(lines, page, number);
            }
        }
        catch (Exception exception)
        {
            return ReaderText.Failed($"Could not read the presentation: {exception.Message}", lines);
        }

        return ReaderText.Of(Trim(lines));
    }

    /// <summary>
    /// Renders an OpenDocument drawing (.odg/.otg): one section per page, holding the text of the page's frames and
    /// shapes in order, tables included. Takes the file's bytes, as <see cref="RenderOpenDocumentPresentation"/> does.
    /// </summary>
    public static ReaderText RenderOpenDocumentDrawing(byte[] content)
    {
        List<string> lines = [];
        try
        {
            XDocument document = LoadOpenDocumentContent(content);
            XElement? drawing = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "drawing");
            int number = 0;
            foreach (XElement page in drawing?.Elements(DrawNs + "page") ?? [])
            {
                number++;
                AppendHeading(lines, $"Page {number}");
                foreach (XElement shape in page.Descendants().Where(e => e.Name == DrawNs + "frame" || e.Name == DrawNs + "custom-shape"))
                {
                    AppendOdfBlocks(lines, shape, 0);
                    foreach (XElement box in shape.Elements(DrawNs + "text-box"))
                    {
                        AppendOdfBlocks(lines, box, 0);
                    }
                }

                lines.Add(string.Empty);
            }
        }
        catch (Exception exception)
        {
            return ReaderText.Failed($"Could not read the drawing: {exception.Message}", lines);
        }

        return ReaderText.Of(Trim(lines));
    }

    /// <summary>
    /// Renders an OpenDocument formula (.odf): the formula as a line of text built from its MathML (fractions, powers,
    /// roots and brackets are written out with brackets), then the formula's own StarMath source when the file has it,
    /// which is the form LibreOffice edits. Takes the file's bytes.
    /// </summary>
    public static IReadOnlyList<string> RenderOpenDocumentFormula(byte[] content)
    {
        List<string> lines = [];
        try
        {
            using ZipArchive archive = new(new MemoryStream(content), ZipArchiveMode.Read);
            ZipArchiveEntry? entry = archive.GetEntry("content.xml");
            if (entry is null)
            {
                lines.Add("[Could not read the formula: content.xml is missing]");
                return lines;
            }

            XDocument document;
            using (Stream stream = entry.Open())
            {
                document = XDocument.Load(stream);
            }

            XElement? math = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "math")?.Element(MathNs + "math");
            if (math is null)
            {
                lines.Add("[Could not read the formula: it has no MathML content]");
                return lines;
            }

            string text = string.Join(" ", MathText(math).Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim();
            AppendHeading(lines, "Formula");
            lines.Add(text.Length > 0 ? text : "(empty formula)");

            string? source = math.Descendants(MathNs + "annotation")
                .FirstOrDefault(a => a.Attribute("encoding")?.Value.StartsWith("StarMath", StringComparison.OrdinalIgnoreCase) == true)
                ?.Value.Trim();
            if (!string.IsNullOrEmpty(source))
            {
                lines.Add(string.Empty);
                AppendHeading(lines, "Source");
                lines.Add(source);
            }
        }
        catch (Exception exception)
        {
            lines.Add($"[Could not read the formula: {exception.Message}]");
        }

        return Trim(lines);
    }

    /// <summary>The text of a MathML element, with the layout written out in plain characters.</summary>
    private static string MathText(XElement element)
    {
        string Child(int index) => index < element.Elements().Count() ? MathText(element.Elements().ElementAt(index)) : string.Empty;
        string Children() => string.Concat(element.Elements().Select(MathText));
        return element.Name.LocalName switch
        {
            // An operator such as = or + is set off by spaces, as it is when the formula is written out.
            "mo" when element.Value.Trim() is "=" or "+" or "-" or "−" or "×" or "·" or "<" or ">" or "≤" or "≥" or "≠" or "±"
                => $" {element.Value.Trim()} ",
            "mi" or "mn" or "mo" or "mtext" => element.Value.Trim(),
            "mspace" => " ",
            "mfrac" => $"({Child(0)})/({Child(1)})",
            "msup" => $"{Child(0)}^{Wrap(Child(1))}",
            "msub" => $"{Child(0)}_{Wrap(Child(1))}",
            "msubsup" => $"{Child(0)}_{Wrap(Child(1))}^{Wrap(Child(2))}",
            "msqrt" => $"√({Children()})",
            "mroot" => $"root({Child(1)})({Child(0)})",
            "mfenced" => $"{(element.Attribute("open")?.Value ?? "(")}{string.Join(", ", element.Elements().Select(MathText))}{(element.Attribute("close")?.Value ?? ")")}",
            "mtable" => string.Join("; ", element.Elements().Select(row => string.Join(" ", row.Elements().Select(MathText)))),
            "annotation" or "annotation-xml" => string.Empty,
            _ => Children(),
        };

        static string Wrap(string text) => text.Length > 1 ? $"({text})" : text;
    }

    /// <summary>
    /// Reads an OpenDocument master document (.odm): its own text, and the names of the documents its sections link to,
    /// in order. The caller reads each linked document, because they are other files; a linked name that is not a
    /// relative path, or that is not in the same folder, is listed as it is.
    /// </summary>
    public static (IReadOnlyList<string> Lines, IReadOnlyList<string> Links) ReadOpenDocumentMaster(byte[] content)
    {
        List<string> lines = [];
        List<string> links = [];
        try
        {
            using ZipArchive archive = new(new MemoryStream(content), ZipArchiveMode.Read);
            ZipArchiveEntry? entry = archive.GetEntry("content.xml");
            if (entry is null)
            {
                lines.Add("[Could not read the master document: content.xml is missing]");
                return (lines, links);
            }

            XDocument document;
            using (Stream stream = entry.Open())
            {
                document = XDocument.Load(stream);
            }

            XElement? body = document.Root?.Element(OfficeNs + "body")?.Element(OfficeNs + "text");
            if (body is not null)
            {
                AppendOdfBlocks(lines, body, 0);
            }

            foreach (XElement source in document.Descendants(TextNs + "section-source"))
            {
                string? href = (string?)source.Attribute(XlinkNs + "href");
                if (!string.IsNullOrWhiteSpace(href) && !links.Contains(href))
                {
                    links.Add(href);
                }
            }
        }
        catch (Exception exception)
        {
            lines.Add($"[Could not read the master document: {exception.Message}]");
        }

        return (Trim(lines), links);
    }

    public static IReadOnlyList<string> RenderSpreadsheet(string path) => RenderSpreadsheet(File.ReadAllBytes(path));

    /// <summary>
    /// Renders an Excel workbook from its bytes. Covers .xlsx, .xlsm, .xltx and .xltm.
    /// </summary>
    public static IReadOnlyList<string> RenderSpreadsheet(byte[] content)
    {
        List<string> lines = [];
        try
        {
            using MemoryStream stream = new(content);
            using SpreadsheetDocument doc = SpreadsheetDocument.Open(stream, false);
            WorkbookPart? workbook = doc.WorkbookPart;
            if (workbook?.Workbook?.Sheets is null)
            {
                return lines;
            }

            List<string> shared = [.. workbook.SharedStringTablePart?.SharedStringTable
                ?.Elements<SharedStringItem>().Select(item => item.InnerText) ?? []];
            bool[] dateStyles = ReadDateStyles(workbook);

            foreach (Sheet sheet in workbook.Workbook.Sheets.Elements<Sheet>())
            {
                AppendHeading(lines, sheet.Name?.Value ?? "(sheet)");
                if (sheet.Id?.Value is not { } id || workbook.GetPartById(id) is not WorksheetPart part)
                {
                    lines.Add("  (not a worksheet)");
                    lines.Add(string.Empty);
                    continue;
                }

                AppendSheet(lines, part, shared, dateStyles);
                lines.Add(string.Empty);
            }
        }
        catch (Exception exception)
        {
            lines.Add($"[Could not read the workbook: {exception.Message}]");
        }

        return Trim(lines);
    }

    public static IReadOnlyList<string> RenderPresentation(string path) => RenderPresentation(File.ReadAllBytes(path));

    /// <summary>
    /// Renders a PowerPoint presentation from its bytes. Covers .pptx, .pptm, .potx, .potm, .ppsx and .ppsm.
    /// </summary>
    public static IReadOnlyList<string> RenderPresentation(byte[] content)
    {
        List<string> lines = [];
        try
        {
            using MemoryStream stream = new(content);
            using PresentationDocument doc = PresentationDocument.Open(stream, false);
            PresentationPart? presentation = doc.PresentationPart;
            if (presentation?.Presentation?.SlideIdList is null)
            {
                return lines;
            }

            int number = 0;
            foreach (P.SlideId slideId in presentation.Presentation.SlideIdList.Elements<P.SlideId>())
            {
                number++;
                if (slideId.RelationshipId?.Value is not { } id
                    || presentation.GetPartById(id) is not SlidePart slidePart
                    || slidePart.Slide is null)
                {
                    continue;
                }

                AppendSlide(lines, slidePart, number);
            }
        }
        catch (Exception exception)
        {
            lines.Add($"[Could not read the presentation: {exception.Message}]");
        }

        return Trim(lines);
    }

    /// <summary>
    /// The XML document an OpenDocument file holds its body in. A zipped package keeps it in <c>content.xml</c>; a
    /// flat file (.fodt, .fods, .fodp, .fodg) is that XML itself, with no zip around it. Throws when a package has no
    /// <c>content.xml</c>, and the caller reports that as its "could not read" line.
    /// </summary>
    private static XDocument LoadOpenDocumentContent(byte[] content)
    {
        bool isZip = content.Length >= 4 && content[0] == (byte)'P' && content[1] == (byte)'K';
        if (!isZip)
        {
            return XDocument.Load(new MemoryStream(content));
        }

        using ZipArchive archive = new(new MemoryStream(content), ZipArchiveMode.Read);
        ZipArchiveEntry entry = archive.GetEntry("content.xml")
            ?? throw new InvalidDataException("content.xml is missing");
        using Stream stream = entry.Open();
        return XDocument.Load(stream);
    }

    #region Word

    private static void AppendWordBlocks(List<string> lines, DocumentFormat.OpenXml.OpenXmlElement container, string? label)
    {
        List<string> block = [];
        foreach (DocumentFormat.OpenXml.OpenXmlElement child in container.ChildElements)
        {
            switch (child)
            {
                case W.Paragraph paragraph:
                    AppendWordParagraph(block, paragraph);
                    break;
                case W.Table table:
                    AppendWordTable(block, table);
                    block.Add(string.Empty);
                    break;
                case W.SdtBlock sdt when sdt.SdtContentBlock is { } content:
                    AppendWordBlocks(block, content, null);
                    break;
            }
        }

        if (label is not null)
        {
            if (!block.Any(line => line.Length > 0))
            {
                return;
            }

            AppendHeading(lines, label);
        }

        lines.AddRange(block);
        if (label is not null)
        {
            lines.Add(string.Empty);
        }
    }

    private static void AppendWordParagraph(List<string> lines, W.Paragraph paragraph)
    {
        string text = ParagraphText(paragraph);
        string style = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value ?? string.Empty;

        if (text.Trim().Length == 0)
        {
            // One blank line stands for any run of empty paragraphs.
            if (lines.Count > 0 && lines[^1].Length > 0)
            {
                lines.Add(string.Empty);
            }

            return;
        }

        if (style.Equals("Title", StringComparison.OrdinalIgnoreCase))
        {
            lines.Add(text);
            lines.Add(new string('═', Math.Min(text.Length, TableBudgetWidth)));
            return;
        }

        if (style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(style["Heading".Length..], out int level))
        {
            if (lines.Count > 0 && lines[^1].Length > 0)
            {
                lines.Add(string.Empty);
            }

            lines.Add($"{new string('#', Math.Clamp(level, 1, 6))} {text}");
            return;
        }

        if (paragraph.ParagraphProperties?.NumberingProperties is { } numbering)
        {
            int indent = numbering.NumberingLevelReference?.Val?.Value ?? 0;
            lines.Add($"{new string(' ', 2 + indent * 2)}• {text}");
            return;
        }

        lines.Add(text);
    }

    private static string ParagraphText(W.Paragraph paragraph)
    {
        StringBuilder builder = new();
        foreach (DocumentFormat.OpenXml.OpenXmlElement element in paragraph.Descendants())
        {
            switch (element)
            {
                case W.Text text:
                    builder.Append(text.Text);
                    break;
                case W.TabChar:
                    builder.Append('\t');
                    break;
                case W.Break or W.CarriageReturn:
                    builder.Append(' ');
                    break;
            }
        }

        return builder.ToString().Replace("\t", "    ");
    }

    private static void AppendWordTable(List<string> lines, W.Table table)
    {
        List<GridCell[]> rows = [];
        foreach (W.TableRow row in table.Elements<W.TableRow>())
        {
            rows.Add([.. row.Elements<W.TableCell>().Select(cell =>
                new GridCell(string.Join(" ", cell.Descendants<W.Paragraph>()
                    .Select(ParagraphText).Where(text => text.Length > 0))))]);
        }

        AppendGrid(lines, rows, headerRows: 0, widthCap: null);
    }

    #endregion

    #region OpenDocument

    private static readonly XNamespace OfficeNs = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    private static readonly XNamespace TextNs = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
    private static readonly XNamespace TableNs = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    private static readonly XNamespace DrawNs = "urn:oasis:names:tc:opendocument:xmlns:drawing:1.0";
    private static readonly XNamespace PresentationNs = "urn:oasis:names:tc:opendocument:xmlns:presentation:1.0";
    private static readonly XNamespace MathNs = "http://www.w3.org/1998/Math/MathML";
    private static readonly XNamespace XlinkNs = "http://www.w3.org/1999/xlink";

    /// <summary>
    /// One slide of an OpenDocument presentation: its title frame names the heading, every other frame and custom
    /// shape contributes its text (or table) in document order, and the notes frames follow the slide's content.
    /// </summary>
    private static void AppendOdfSlide(List<string> lines, XElement page, int number)
    {
        List<XElement> shapes = [.. page.Elements().Where(e => e.Name == DrawNs + "frame" || e.Name == DrawNs + "custom-shape")];
        // A title is tagged as one. Writers that leave it untagged, as LibreOffice does for a title layout, put a
        // single-paragraph frame first.
        XElement? titleShape = shapes.FirstOrDefault(IsOdfTitle);
        if (titleShape is null && shapes.Count > 0 && shapes[0].Descendants(TextNs + "p").Count() == 1)
        {
            titleShape = shapes[0];
        }

        string title = titleShape is null ? string.Empty : string.Join(" ", titleShape.Descendants(TextNs + "p").Select(OdfText).Where(t => t.Length > 0));

        AppendHeading(lines, title.Length > 0 ? $"Slide {number}: {title}" : $"Slide {number}");

        foreach (XElement shape in shapes.Where(s => !ReferenceEquals(s, titleShape)))
        {
            AppendOdfBlocks(lines, shape, 0);
            foreach (XElement box in shape.Elements(DrawNs + "text-box"))
            {
                AppendOdfSlideBox(lines, box);
            }
        }

        List<string> notes = [];
        foreach (XElement frame in page.Element(PresentationNs + "notes")?.Elements(DrawNs + "frame") ?? [])
        {
            foreach (XElement box in frame.Elements(DrawNs + "text-box"))
            {
                AppendOdfBlocks(notes, box, 0);
            }
        }

        if (notes.Any(note => note.Length > 0))
        {
            lines.Add(string.Empty);
            lines.Add("  Notes:");
            lines.AddRange(notes.Where(note => note.Length > 0).Select(note => $"    {note}"));
        }

        lines.Add(string.Empty);
    }

    /// <summary>
    /// The text of a slide's text box. Its paragraphs are bullets, as the PowerPoint renderer shows an outline, and its
    /// lists keep their own depth.
    /// </summary>
    private static void AppendOdfSlideBox(List<string> lines, XElement box)
    {
        foreach (XElement child in box.Elements())
        {
            if (child.Name == TextNs + "p")
            {
                AppendOdfParagraph(lines, child, 1);
            }
            else if (child.Name == TextNs + "list")
            {
                AppendOdfBlocks(lines, child, 1);
            }
        }
    }

    private static bool IsOdfTitle(XElement shape) =>
        (string?)shape.Attribute(PresentationNs + "class") == "title";

    private static void AppendOdfBlocks(List<string> lines, XElement container, int listDepth)
    {
        foreach (XElement child in container.Elements())
        {
            if (child.Name == TextNs + "h")
            {
                string text = OdfText(child);
                if (text.Trim().Length > 0)
                {
                    if (lines.Count > 0 && lines[^1].Length > 0)
                    {
                        lines.Add(string.Empty);
                    }

                    int level = int.TryParse((string?)child.Attribute(TextNs + "outline-level"), out int l) ? l : 1;
                    lines.Add($"{new string('#', Math.Clamp(level, 1, 6))} {text}");
                }
            }
            else if (child.Name == TextNs + "p")
            {
                AppendOdfParagraph(lines, child, listDepth);
            }
            else if (child.Name == TextNs + "list")
            {
                AppendOdfBlocks(lines, child, listDepth + 1);
            }
            else if (child.Name == TextNs + "list-item" || child.Name == TextNs + "list-header")
            {
                AppendOdfBlocks(lines, child, listDepth);
            }
            else if (child.Name == TextNs + "section")
            {
                AppendOdfBlocks(lines, child, listDepth);
            }
            else if (child.Name == TableNs + "table")
            {
                AppendOdfTable(lines, child);
                lines.Add(string.Empty);
            }
        }
    }

    private static void AppendOdfParagraph(List<string> lines, XElement paragraph, int listDepth)
    {
        string text = OdfText(paragraph);
        if (text.Trim().Length == 0)
        {
            if (lines.Count > 0 && lines[^1].Length > 0)
            {
                lines.Add(string.Empty);
            }

            return;
        }

        string style = (string?)paragraph.Attribute(TextNs + "style-name") ?? string.Empty;
        if (style.Equals("Title", StringComparison.OrdinalIgnoreCase))
        {
            lines.Add(text);
            lines.Add(new string('═', Math.Min(text.Length, TableBudgetWidth)));
        }
        else if (listDepth > 0)
        {
            lines.Add($"{new string(' ', 2 + (listDepth - 1) * 2)}• {text}");
        }
        else
        {
            lines.Add(text);
        }
    }

    private static string OdfText(XElement element)
    {
        StringBuilder builder = new();
        AppendOdfText(builder, element);
        return builder.ToString();
    }

    private static void AppendOdfText(StringBuilder builder, XElement element)
    {
        foreach (XNode node in element.Nodes())
        {
            switch (node)
            {
                case XText text:
                    builder.Append(text.Value);
                    break;
                case XElement child when child.Name == TextNs + "s":
                    builder.Append(' ', int.TryParse((string?)child.Attribute(TextNs + "c"), out int count) ? Math.Clamp(count, 1, 200) : 1);
                    break;
                case XElement child when child.Name == TextNs + "tab":
                    builder.Append("    ");
                    break;
                case XElement child when child.Name == TextNs + "line-break":
                    builder.Append(' ');
                    break;
                case XElement child when child.Name == TextNs + "note" || child.Name == TextNs + "tracked-changes":
                    break;
                case XElement child:
                    AppendOdfText(builder, child);
                    break;
            }
        }
    }

    private static int OdfRepeat(XElement element, string attribute) =>
        int.TryParse((string?)element.Attribute(TableNs + attribute), NumberStyles.None, CultureInfo.InvariantCulture, out int repeat)
            ? Math.Max(1, repeat) : 1;

    private static void AppendOdfSheet(List<string> lines, XElement table)
    {
        List<(uint Row, Dictionary<int, GridCell> Cells)> rows = [];
        int columns = 0;
        long rowNumber = 0;
        bool truncatedRows = false;
        bool truncatedColumns = false;

        foreach (XElement row in table.Descendants(TableNs + "table-row"))
        {
            int rowRepeat = OdfRepeat(row, "number-rows-repeated");
            Dictionary<int, GridCell> cells = [];
            int column = 0;
            foreach (XElement cell in row.Elements().Where(e => e.Name == TableNs + "table-cell" || e.Name == TableNs + "covered-table-cell"))
            {
                int columnRepeat = OdfRepeat(cell, "number-columns-repeated");
                GridCell value = cell.Name == TableNs + "table-cell" ? ReadOdfCell(cell) : default;
                if (string.IsNullOrEmpty(value.Text))
                {
                    column += columnRepeat;
                    continue;
                }

                for (int i = 0; i < columnRepeat; i++, column++)
                {
                    if (column >= MaxSheetColumns)
                    {
                        truncatedColumns = true;
                        break;
                    }

                    cells[column] = value;
                    columns = Math.Max(columns, column + 1);
                }
            }

            if (cells.Count == 0)
            {
                rowNumber += rowRepeat;
                continue;
            }

            for (int i = 0; i < rowRepeat; i++)
            {
                rowNumber++;
                if (rows.Count >= MaxSheetRows)
                {
                    truncatedRows = true;
                    break;
                }

                rows.Add(((uint)rowNumber, cells));
            }

            if (truncatedRows)
            {
                break;
            }
        }

        AppendCellGrid(lines, rows, columns, truncatedRows, truncatedColumns);
    }

    /// <summary>One spreadsheet cell: the text it displays, else its stored value, right-aligned when it is a number, date, time or flag.</summary>
    private static GridCell ReadOdfCell(XElement cell)
    {
        string? type = (string?)cell.Attribute(OfficeNs + "value-type");
        bool numeric = type is "float" or "percentage" or "currency" or "date" or "time" or "boolean";
        string shown = string.Join(" ", cell.Elements(TextNs + "p").Select(OdfText).Where(t => t.Length > 0));
        if (shown.Length > 0)
        {
            return new GridCell(shown, numeric);
        }

        string? stored = type switch
        {
            "float" or "percentage" or "currency" => double.TryParse((string?)cell.Attribute(OfficeNs + "value"), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number.ToString("G12", CultureInfo.InvariantCulture) : null,
            "date" => ((string?)cell.Attribute(OfficeNs + "date-value"))?.Replace("T00:00:00", string.Empty).Replace('T', ' '),
            "time" => OdfTime((string?)cell.Attribute(OfficeNs + "time-value")),
            "boolean" => ((string?)cell.Attribute(OfficeNs + "boolean-value"))?.ToUpperInvariant(),
            "string" => (string?)cell.Attribute(OfficeNs + "string-value"),
            _ => null,
        };
        return new GridCell(stored ?? string.Empty, numeric);
    }

    /// <summary>An ISO 8601 duration such as <c>PT01H30M05S</c> as <c>01:30:05</c>; anything else as it is.</summary>
    private static string? OdfTime(string? value)
    {
        if (value is null)
        {
            return null;
        }

        System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(value, @"^PT(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)(?:\.\d+)?S)?$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
        return match.Success
            ? string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", Group(1), Group(2), Group(3))
            : value;

        int Group(int index) => match.Groups[index].Success ? int.Parse(match.Groups[index].Value, CultureInfo.InvariantCulture) : 0;
    }

    private static void AppendOdfTable(List<string> lines, XElement table)
    {
        List<GridCell[]> rows = [];
        foreach (XElement row in table.Descendants(TableNs + "table-row"))
        {
            List<GridCell> cells = [];
            foreach (XElement cell in row.Elements(TableNs + "table-cell"))
            {
                string text = string.Join(" ", cell.Elements(TextNs + "p").Select(OdfText).Where(t => t.Length > 0));
                int repeat = int.TryParse((string?)cell.Attribute(TableNs + "number-columns-repeated"), out int r)
                    ? Math.Clamp(r, 1, MaxSheetColumns) : 1;
                for (int i = 0; i < repeat; i++)
                {
                    cells.Add(new GridCell(text));
                }
            }

            if (cells.Count > 0)
            {
                rows.Add([.. cells]);
            }
        }

        AppendGrid(lines, rows, headerRows: 0, widthCap: null);
    }

    #endregion

    #region Excel

    private static void AppendSheet(List<string> lines, WorksheetPart part, List<string> shared, bool[] dateStyles)
    {
        SheetData? data = part.Worksheet?.GetFirstChild<SheetData>();
        if (data is null)
        {
            lines.Add("  (empty)");
            return;
        }

        List<(uint Row, Dictionary<int, GridCell> Cells)> rows = [];
        int columns = 0;
        bool truncatedRows = false;
        bool truncatedColumns = false;

        foreach (Row row in data.Elements<Row>())
        {
            if (rows.Count >= MaxSheetRows)
            {
                truncatedRows = true;
                break;
            }

            Dictionary<int, GridCell> cells = [];
            int next = 0;
            foreach (Cell cell in row.Elements<Cell>())
            {
                int column = cell.CellReference?.Value is { } reference ? ColumnIndex(reference) : next;
                next = column + 1;
                if (column >= MaxSheetColumns)
                {
                    truncatedColumns = true;
                    continue;
                }

                GridCell value = ReadCell(cell, shared, dateStyles);
                if (value.Text.Length > 0)
                {
                    cells[column] = value;
                    columns = Math.Max(columns, column + 1);
                }
            }

            if (cells.Count > 0)
            {
                rows.Add((row.RowIndex?.Value ?? (rows.Count > 0 ? rows[^1].Row + 1 : 1), cells));
            }
        }

        AppendCellGrid(lines, rows, columns, truncatedRows, truncatedColumns);
    }

    /// <summary>The grid of a sheet: a header row of column letters, then each non-empty row under its number.</summary>
    internal static void AppendCellGrid(List<string> lines, List<(uint Row, Dictionary<int, GridCell> Cells)> rows, int columns, bool truncatedRows, bool truncatedColumns)
    {
        if (rows.Count == 0)
        {
            lines.Add("  (empty)");
            return;
        }

        List<GridCell[]> grid = [];
        grid.Add([new GridCell(string.Empty), .. Enumerable.Range(0, columns).Select(c => new GridCell(ColumnName(c)))]);
        foreach ((uint rowNumber, Dictionary<int, GridCell> cells) in rows)
        {
            GridCell[] line = new GridCell[columns + 1];
            line[0] = new GridCell(rowNumber.ToString(CultureInfo.InvariantCulture), RightAligned: true);
            for (int c = 0; c < columns; c++)
            {
                line[c + 1] = cells.TryGetValue(c, out GridCell value) ? value : new GridCell(string.Empty);
            }

            grid.Add(line);
        }

        AppendGrid(lines, grid, headerRows: 1, widthCap: MaxSheetColumnWidth);

        if (truncatedRows || truncatedColumns)
        {
            lines.Add($"  … only the first {MaxSheetRows} rows and {MaxSheetColumns} columns are shown.");
        }
    }

    private static GridCell ReadCell(Cell cell, List<string> shared, bool[] dateStyles)
    {
        string raw = cell.CellValue?.Text ?? string.Empty;
        CellValues? type = cell.DataType?.Value;

        if (type == CellValues.SharedString)
        {
            return new GridCell(int.TryParse(raw, out int index) && index >= 0 && index < shared.Count
                ? shared[index] : string.Empty);
        }

        if (type == CellValues.InlineString)
        {
            return new GridCell(cell.InlineString?.InnerText ?? string.Empty);
        }

        if (type == CellValues.Boolean)
        {
            return new GridCell(raw == "1" ? "TRUE" : "FALSE", RightAligned: true);
        }

        if (type == CellValues.String || type == CellValues.Error)
        {
            return new GridCell(raw);
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
        {
            return new GridCell(raw);
        }

        uint style = cell.StyleIndex?.Value ?? 0;
        return NumberCell(number, type == CellValues.Date || (style < dateStyles.Length && dateStyles[style]));
    }

    /// <summary>A number as a sheet shows it: a date or time for a date-formatted cell, otherwise the number itself.</summary>
    internal static GridCell NumberCell(double number, bool isDate)
    {
        if (isDate)
        {
            try
            {
                DateTime date = DateTime.FromOADate(number);
                return new GridCell(
                    number % 1 == 0 ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                                    : date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    RightAligned: true);
            }
            catch (ArgumentException)
            {
                // Out of the OADate range: show the number as it is.
            }
        }

        return new GridCell(number.ToString("G12", CultureInfo.InvariantCulture), RightAligned: true);
    }

    /// <summary>Which cell styles carry a date or time format, indexed by style index.</summary>
    private static bool[] ReadDateStyles(WorkbookPart workbook)
    {
        Stylesheet? stylesheet = workbook.WorkbookStylesPart?.Stylesheet;
        if (stylesheet?.CellFormats is null)
        {
            return [];
        }

        Dictionary<uint, string> custom = [];
        foreach (NumberingFormat format in stylesheet.NumberingFormats?.Elements<NumberingFormat>() ?? [])
        {
            if (format.NumberFormatId?.Value is { } id && format.FormatCode?.Value is { } code)
            {
                custom[id] = code;
            }
        }

        return [.. stylesheet.CellFormats.Elements<CellFormat>().Select(format =>
        {
            uint id = format.NumberFormatId?.Value ?? 0;
            if (id is >= 14 and <= 22 or >= 45 and <= 47)
            {
                return true;
            }

            return custom.TryGetValue(id, out string? code) && IsDateFormat(code);
        })];
    }

    internal static bool IsDateFormat(string? code)
    {
        code ??= string.Empty;
        bool quoted = false;
        bool bracketed = false;
        foreach (char c in code)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (c == '[')
            {
                bracketed = true;
            }
            else if (c == ']')
            {
                bracketed = false;
            }
            else if (!quoted && !bracketed && char.ToLowerInvariant(c) is 'd' or 'y' or 'h' or 's')
            {
                return true;
            }
        }

        return false;
    }

    public static int ColumnIndex(string? cellReference)
    {
        int index = 0;
        foreach (char c in cellReference ?? string.Empty)
        {
            if (!char.IsAsciiLetter(c))
            {
                break;
            }

            index = index * 26 + (char.ToUpperInvariant(c) - 'A' + 1);
        }

        return Math.Max(0, index - 1);
    }

    public static string ColumnName(int index)
    {
        StringBuilder name = new();
        for (int n = index + 1; n > 0; n = (n - 1) / 26)
        {
            name.Insert(0, (char)('A' + (n - 1) % 26));
        }

        return name.ToString();
    }

    #endregion

    #region PowerPoint

    private static void AppendSlide(List<string> lines, SlidePart slidePart, int number)
    {
        P.Slide slide = slidePart.Slide!;
        List<P.Shape> shapes = [.. slide.Descendants<P.Shape>()];
        P.Shape? titleShape = shapes.FirstOrDefault(IsTitle);
        string title = titleShape is null ? string.Empty : string.Join(" ", ShapeParagraphs(titleShape).Select(p => p.Text));

        AppendHeading(lines, title.Length > 0 ? $"Slide {number}: {title}" : $"Slide {number}");

        foreach (DocumentFormat.OpenXml.OpenXmlElement element in slide.Descendants()
            .Where(e => e is P.Shape or P.GraphicFrame))
        {
            if (element is P.Shape shape && !ReferenceEquals(shape, titleShape))
            {
                foreach ((string text, int level) in ShapeParagraphs(shape))
                {
                    lines.Add($"{new string(' ', 2 + level * 2)}• {text}");
                }
            }
            else if (element is P.GraphicFrame frame && frame.Descendants<A.Table>().FirstOrDefault() is { } table)
            {
                lines.Add(string.Empty);
                AppendDrawingTable(lines, table);
            }
        }

        string[] notes = [.. slidePart.NotesSlidePart?.NotesSlide?.Descendants<P.Shape>()
            .Where(shape => shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties
                ?.PlaceholderShape?.Type?.Value == P.PlaceholderValues.Body)
            .SelectMany(ShapeParagraphs).Select(p => p.Text) ?? []];
        if (notes.Length > 0)
        {
            lines.Add(string.Empty);
            lines.Add("  Notes:");
            lines.AddRange(notes.Select(note => $"    {note}"));
        }

        lines.Add(string.Empty);
    }

    private static bool IsTitle(P.Shape shape)
    {
        P.PlaceholderValues? type = shape.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties
            ?.PlaceholderShape?.Type?.Value;
        return type == P.PlaceholderValues.Title || type == P.PlaceholderValues.CenteredTitle;
    }

    private static IEnumerable<(string Text, int Level)> ShapeParagraphs(P.Shape shape)
    {
        foreach (A.Paragraph paragraph in shape.TextBody?.Elements<A.Paragraph>() ?? [])
        {
            string text = string.Concat(paragraph.Descendants().Select(e => e switch
            {
                A.Text t => t.Text,
                A.Break => " ",
                _ => string.Empty,
            })).Trim();

            if (text.Length > 0)
            {
                yield return (text, paragraph.ParagraphProperties?.Level?.Value ?? 0);
            }
        }
    }

    private static void AppendDrawingTable(List<string> lines, A.Table table)
    {
        List<GridCell[]> rows = [];
        foreach (A.TableRow row in table.Elements<A.TableRow>())
        {
            rows.Add([.. row.Elements<A.TableCell>().Select(cell =>
                new GridCell(string.Join(" ", cell.Descendants<A.Paragraph>()
                    .Select(p => p.InnerText).Where(text => text.Length > 0))))]);
        }

        AppendGrid(lines, rows, headerRows: 0, widthCap: null);
        lines.Add(string.Empty);
    }

    #endregion

    #region Shared drawing

    internal static void AppendHeading(List<string> lines, string heading) =>
        lines.Add($"── {heading} {new string('─', Math.Max(0, 60 - heading.Length))}");

    private static string Clean(string text) =>
        text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');

    /// <summary>
    /// Draws a box-drawn table. Columns are as wide as their widest cell up to a cap — a fixed cap for
    /// sheets, a share of <see cref="TableBudgetWidth"/> for document tables — and longer text is cut
    /// with an ellipsis rather than wrapped, so every row stays one line.
    /// </summary>
    /// <summary>A box-drawn table of plain text cells, for a document table whose cells have no formatting to keep.</summary>
    internal static void AppendTextTable(List<string> lines, IReadOnlyList<IReadOnlyList<string>> rows) =>
        AppendGrid(lines, [.. rows.Select(row => row.Select(text => new GridCell(text)).ToArray())], headerRows: 0, widthCap: null);

    private static void AppendGrid(List<string> lines, List<GridCell[]> rows, int headerRows, int? widthCap)
    {
        int columns = rows.Count == 0 ? 0 : rows.Max(row => row.Length);
        if (columns == 0)
        {
            return;
        }

        int cap = widthCap ?? Math.Clamp(TableBudgetWidth / columns, 8, 40);
        int[] widths = new int[columns];
        for (int c = 0; c < columns; c++)
        {
            widths[c] = Math.Clamp(
                rows.Max(row => c < row.Length ? Clean(row[c].Text).Length : 0), 1, cap);
        }

        string Border(char left, char middle, char right) =>
            left + string.Join(middle, widths.Select(w => new string('─', w + 2))) + right;

        lines.Add(Border('┌', '┬', '┐'));
        for (int r = 0; r < rows.Count; r++)
        {
            StringBuilder line = new("│");
            for (int c = 0; c < columns; c++)
            {
                GridCell cell = c < rows[r].Length ? rows[r][c] : default;
                string text = Clean(cell.Text ?? string.Empty);
                if (text.Length > widths[c])
                {
                    text = text[..(widths[c] - 1)] + "…";
                }

                line.Append(' ')
                    .Append(cell.RightAligned ? text.PadLeft(widths[c]) : text.PadRight(widths[c]))
                    .Append(" │");
            }

            lines.Add(line.ToString());
            if (r + 1 == headerRows && r + 1 < rows.Count)
            {
                lines.Add(Border('├', '┼', '┤'));
            }
        }

        lines.Add(Border('└', '┴', '┘'));
    }

    internal static List<string> Trim(List<string> lines)
    {
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }

    #endregion
}
