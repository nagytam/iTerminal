using iTerminal.Application.Formats.Services;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>E-books: EPUB, FictionBook 2 and the Kindle formats (MOBI, AZW, AZW3).</summary>
public sealed class EbookTextExtractor : ReaderTextExtractor
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".epub", ".fb2", ".mobi", ".azw", ".azw3"];

    protected override DocumentTextResult Read(string extension, byte[] content) => extension switch
    {
        ".epub" => TooLargePackage(content) ?? FromReader(EpubTextReader.Read(content)),
        ".fb2" => FromReader(Fb2TextReader.Read(content)),
        _ => FromReader(MobiTextReader.Read(content)),
    };
}
