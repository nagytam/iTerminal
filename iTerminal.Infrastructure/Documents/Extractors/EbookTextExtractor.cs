using iTerminal.Application.Formats.Services;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>E-books: EPUB, FictionBook 2 and the Kindle formats (MOBI, AZW, AZW3).</summary>
public sealed class EbookTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".epub", ".fb2", ".mobi", ".azw", ".azw3"];

    protected override DocumentTextResult Read(string extension, byte[] content) => extension switch
    {
        ".epub" => TooLargePackage(content) ?? FromLines(EpubTextReader.Read(content)),
        ".fb2" => FromLines(Fb2TextReader.Read(content)),
        _ => FromLines(MobiTextReader.Read(content)),
    };
}
