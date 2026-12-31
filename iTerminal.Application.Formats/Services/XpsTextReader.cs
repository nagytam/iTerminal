using iTerminal.Application.Formats.Xps;

namespace iTerminal.Application.Formats.Services;

/// <summary>
/// Reads an XPS or OpenXPS document (.xps, .oxps) into lines, page by page in document order. The package is read by
/// <see cref="XpsDocument"/>; this turns its pages into the flat text the viewer and the document index use.
/// </summary>
public sealed class XpsTextReader(IXpsDocumentReader documentReader)
{
    public IReadOnlyList<string> Read(byte[] content)
    {
        return Lines(documentReader.Read(content));
    }

    /// <summary>The lines of a package already read: a heading for each page, then its text; or the reason it could not be read.</summary>
    public static IReadOnlyList<string> Lines(XpsDocument document)
    {
        if (document.Error is not null)
        {
            return [document.Error];
        }

        List<string> lines = [];
        foreach (XpsPage page in document.Pages)
        {
            OfficeTextRenderer.AppendHeading(lines, $"Page {page.Number}");
            lines.AddRange(page.Lines);
            lines.Add(string.Empty);
        }

        return OfficeTextRenderer.Trim(lines);
    }
}
