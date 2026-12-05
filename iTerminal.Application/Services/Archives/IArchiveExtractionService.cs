

using iTerminal.Application.Helper;
using iTerminal.Application.Services.Processes;
using System.Text;

using iTerminal.Application.Services.Archives;

namespace iTerminal.Application.Services.Archives;

/// <summary>Unpacks an archive into a folder: Shift+F5.</summary>
public interface IArchiveExtractionService
{
    /// <summary>Whether <paramref name="fileName"/> is an archive this app can unpack at all (7-Zip's formats count, installed or not).</summary>
    bool IsArchive(string fileName);

    /// <summary>Why <paramref name="fileName"/> cannot be unpacked on this machine, or null when it can.</summary>
    string? WhyCannotExtract(string fileName);

    /// <summary>The archive's name without its archive ending — the folder "into a folder of its own" creates.</summary>
    string FolderNameFor(string fileName);

    Task<ExtractionResult> ExtractAsync(
        string archivePath,
        string targetFolder,
        ExtractionOptions options,
        IProgress<ArchiveProgress>? progress,
        CancellationToken cancellationToken);
}
