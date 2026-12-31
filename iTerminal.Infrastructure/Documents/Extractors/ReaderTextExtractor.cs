using System.IO.Compression;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;
using iTerminal.Application.Formats;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// The base of the extractors that hand a file to one of the F3 viewer's readers in <c>iTerminal.Application.Formats</c>,
/// so the index and the viewer cannot disagree about what a file says.
///
/// <para>Those readers take bytes and report a file they cannot read in their <see cref="ReaderText"/> instead of throwing,
/// so this class holds what they all need: the size cap, the guard against zip bombs, the rule that turns that outcome into
/// a status, and the promise that nothing throws except cancellation.</para>
/// </summary>
public abstract class ReaderTextExtractor : IDocumentTextExtractor
{
    public abstract IReadOnlyCollection<string> Extensions { get; }

    public DocumentTextResult Extract(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            long length = new FileInfo(path).Length;
            if (length > DocumentTextLimits.MaxFileSize)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.TooLarge);
            }

            if (length == 0)
            {
                return DocumentTextResult.None(DocumentExtractionStatus.Empty);
            }

            byte[] content = File.ReadAllBytes(path);
            cancellationToken.ThrowIfCancellationRequested();
            return Read(System.IO.Path.GetExtension(path).ToLowerInvariant(), content);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return DocumentTextResult.None(DocumentExtractionStatus.Failed, exception.Message);
        }
    }

    /// <summary>The text of a file within the size cap. <paramref name="extension"/> is lower-case, with its dot.</summary>
    protected abstract DocumentTextResult Read(string extension, byte[] content);

    /// <summary>
    /// The result for what a reader made of a file. A file that failed part way keeps what was read, with the failure as the
    /// note; one that gave no text is <see cref="DocumentExtractionStatus.Failed"/> when the reader says why.
    /// </summary>
    protected static DocumentTextResult FromReader(ReaderText read)
    {
        string note = read.Error ?? string.Empty;
        string text = DocumentTextLimits.Normalize(string.Join("\n", read.Content));
        if (string.IsNullOrWhiteSpace(text))
        {
            return note.Length > 0
                ? DocumentTextResult.None(DocumentExtractionStatus.Failed, note)
                : DocumentTextResult.None(DocumentExtractionStatus.Empty);
        }

        return new DocumentTextResult(text, DocumentExtractionStatus.Extracted) { Note = note };
    }

    /// <summary>A result for a zip package that declares more than the limit once expanded, or null when it is within it.</summary>
    protected static DocumentTextResult? TooLargePackage(byte[] content)
    {
        using ZipArchive archive = new(new MemoryStream(content), ZipArchiveMode.Read);
        long uncompressed = archive.Entries.Sum(entry => entry.Length);
        return uncompressed > OfficeTextExtractor.MaxUncompressedBytes
            ? DocumentTextResult.None(DocumentExtractionStatus.TooLarge, $"package expands to {uncompressed / (1024 * 1024)} MB")
            : null;
    }
}
