using System.IO.Compression;
using iTerminal.Domain.Data.Documents;
using iTerminal.Application.Documents;

namespace iTerminal.Infrastructure.Documents.Extractors;

/// <summary>
/// The base of the extractors that hand a file to one of the F3 viewer's readers in <c>iTerminal.Application.Formats</c>,
/// so the index and the viewer cannot disagree about what a file says.
///
/// <para>Those readers take bytes and report a file they cannot read as a bracketed line instead of throwing, so this
/// class holds what they all need: the size cap, the guard against zip bombs, the rule that turns such a line into a
/// status, and the promise that nothing throws except cancellation.</para>
///
/// <para>No extractor built on this returns <see cref="DocumentExtractionStatus.Unsupported"/>: the library reads an
/// unsupported file again on every scan while an extractor claims its extension.</para>
/// </summary>
public abstract class ReaderTextExtractor : IDocumentTextExtractor
{
    private const string CouldNotReadPrefix = "[Could not read";

    /// <summary>The same limit on the expanded size of a package as <see cref="OfficeTextExtractor"/> applies.</summary>
    private const long MaxUncompressedBytes = 256L * 1024 * 1024;

    /// <summary>What the readers write for a document that has nothing to search.</summary>
    private static readonly string[] NoTextLines =
    [
        "[No messages were found in this file]",
        "[The book has no text to show (it is only pictures)]",
        "[The document has no text]",
    ];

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
    /// The result for a reader's lines. A failure line at the end keeps whatever was read before it, with the failure
    /// as the note; a failure line alone is <see cref="DocumentExtractionStatus.Failed"/>.
    /// </summary>
    protected static DocumentTextResult FromLines(IReadOnlyList<string> lines)
    {
        string note = string.Empty;
        if (lines.Count > 0 && lines[^1].StartsWith(CouldNotReadPrefix, StringComparison.Ordinal))
        {
            note = lines[^1].Trim('[', ']');
            lines = [.. lines.Take(lines.Count - 1)];
        }
        else if (lines.Count == 1 && NoTextLines.Contains(lines[0]))
        {
            lines = [];
        }

        string text = DocumentTextLimits.Normalize(string.Join("\n", lines));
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
        return uncompressed > MaxUncompressedBytes
            ? DocumentTextResult.None(DocumentExtractionStatus.TooLarge, $"package expands to {uncompressed / (1024 * 1024)} MB")
            : null;
    }
}
