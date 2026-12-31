using iTerminal.Application.Formats.WebArchive;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>Safari web archives: the page's address and, for HTML, its text. The sub-resources are not read.</summary>
public sealed class WebArchiveTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".webarchive"];

    protected override DocumentTextResult Read(string extension, byte[] content) => FromReader(WebArchiveReader.Read(content));
}
