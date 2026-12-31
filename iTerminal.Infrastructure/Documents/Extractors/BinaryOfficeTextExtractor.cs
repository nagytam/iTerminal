using iTerminal.Application.Formats.Services;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;
using iTerminal.Application.Formats;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// The Office formats <see cref="OfficeTextExtractor"/> cannot read: the Office 97–2003 binaries (.doc, .xls, .ppt and
/// their templates and shows), RTF, and the flat OpenDocument files (.fodt, .fods, .fodp, .fodg), which are XML with
/// no zip around them.
///
/// <para>The text comes from the same readers the F3 viewer uses, so the index and the viewer cannot disagree about
/// what a file says. Those readers take bytes, so the file is read whole first; the size cap in
/// <see cref="DocumentTextLimits.MaxFileSize"/> keeps that bounded.</para>
/// </summary>
public sealed class BinaryOfficeTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } =
    [
        ".doc", ".dot", ".xls", ".xlt", ".ppt", ".pot", ".pps", ".rtf", ".fodt", ".fods", ".fodp", ".fodg",
    ];

    protected override DocumentTextResult Read(string extension, byte[] content) => FromReader(Render(extension, content));

    private static ReaderText Render(string extension, byte[] content) => extension switch
    {
        ".doc" or ".dot" => LegacyOfficeTextRenderer.RenderWord(content),
        ".xls" or ".xlt" => LegacyOfficeTextRenderer.RenderWorkbook(content),
        ".ppt" or ".pot" or ".pps" => LegacyOfficeTextRenderer.RenderPresentation(content),
        ".rtf" => RtfTextReader.Read(content),
        ".fodt" => OfficeTextRenderer.RenderOpenDocumentText(content),
        ".fods" => OfficeTextRenderer.RenderOpenDocumentSpreadsheet(content),
        ".fodp" => OfficeTextRenderer.RenderOpenDocumentPresentation(content),
        ".fodg" => OfficeTextRenderer.RenderOpenDocumentDrawing(content),
        _ => ReaderText.Of([]),
    };
}
