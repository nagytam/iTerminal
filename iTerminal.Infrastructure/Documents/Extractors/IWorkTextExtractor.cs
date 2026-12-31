using iTerminal.Application.Formats.IWork;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// Apple iWork: Pages, Numbers and Keynote. A file that is not a zip is not indexed: <c>.key</c> is also the extension
/// of PEM private keys, and their contents must not end up in a search index.
/// </summary>
#pragma warning disable S101 // iWork is the product's name.
public sealed class IWorkTextExtractor : ReaderTextExtractor
#pragma warning restore S101
{
    public override IReadOnlyCollection<string> Extensions { get; } = [".pages", ".numbers", ".key"];

    protected override DocumentTextResult Read(string extension, byte[] content)
    {
        if (!IWorkTextReader.IsZip(content))
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Empty, "not an iWork document");
        }

        if (TooLargePackage(content) is { } tooLarge)
        {
            return tooLarge;
        }

        IReadOnlyList<string> lines = IWorkTextReader.Read(content);
        return lines is ["[This is an iWork '09 document, which is not read]"]
            ? DocumentTextResult.None(DocumentExtractionStatus.Failed, "iWork '09 documents are not read")
            : FromLines(lines);
    }
}
