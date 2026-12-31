using iTerminal.Application.Formats.Services;
using iTerminal.Application.Formats.Xps;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>XPS and OpenXPS: the pages' text, with the package's title, creator and page count.</summary>
public sealed class XpsTextExtractor : ReaderTextExtractor
{
    private readonly XpsDocumentReader _documentReader = new();

    public override IReadOnlyCollection<string> Extensions { get; } = [".xps", ".oxps"];

    protected override DocumentTextResult Read(string extension, byte[] content)
    {
        if (TooLargePackage(content) is { } tooLarge)
        {
            return tooLarge;
        }

        XpsDocument document = _documentReader.Read(content);

        // Pages drawn only with pictures would otherwise leave their "Page n" headings as the whole text.
        DocumentTextResult result = document.IsValid && document.Pages.All(page => page.Lines.Count == 0)
            ? DocumentTextResult.None(DocumentExtractionStatus.Empty)
            : FromReader(XpsTextReader.Lines(document));

        return result with
        {
            Title = document.Title ?? string.Empty,
            Author = document.Creator ?? string.Empty,
            PageCount = document.Pages.Count,
        };
    }
}
