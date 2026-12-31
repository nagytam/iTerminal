using iTerminal.Application.Formats.Plist;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.WebArchive;

/// <summary>
/// Reads a Safari web archive (<c>.webarchive</c>): a binary property list whose <c>WebMainResource</c> holds the page's
/// address, its type, its encoding and its HTML. The lines give those facts, the number of sub-resources (images,
/// scripts, style sheets) the archive carries, and the page's text as <see cref="HtmlTextExtractor"/> shows an HTML file.
/// A page that is not HTML is named by its type and not shown. Sub-resources are counted, not extracted.
/// </summary>
public static class WebArchiveReader
{
    /// <summary>The lines of the archive. Throws <see cref="FormatException"/> when the file is not a web archive.</summary>
    public static ReaderText Read(byte[] bytes)
    {
        if (BinaryPropertyList.Read(bytes) is not PlistDictionary archive
            || archive["WebMainResource"] is not PlistDictionary main)
        {
            throw new FormatException("the property list has no main resource");
        }

        string url = main["WebResourceURL"] as string ?? "(not given)";
        string mime = main["WebResourceMIMEType"] as string ?? "(not given)";
        string encoding = main["WebResourceTextEncodingName"] as string ?? "(not given)";
        int subresources = (archive["WebSubresources"] as PlistArray)?.Items.Count ?? 0;

        var lines = new List<string>
        {
            "Safari web archive (.webarchive)",
            $"Address: {url}",
            $"Type: {mime}",
            $"Encoding: {encoding}",
            $"Sub-resources (images, scripts, style sheets): {subresources}",
        };

        if (main["WebResourceData"] is PlistData { Bytes: var html } && mime.Contains("html", StringComparison.OrdinalIgnoreCase))
        {
            lines.Add(string.Empty);
            lines.AddRange(HtmlTextExtractor.Lines(html));
        }
        else
        {
            // The note about the content is the viewer's; the lines above it are the file's.
            return ReaderText.Combined([.. lines, string.Empty, $"[{mime} content is not shown as text]"], lines, null);
        }

        return ReaderText.Of(lines);
    }
}
