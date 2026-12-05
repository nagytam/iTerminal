using iTerminal.Application.Services.Processes;
using iTerminal.Application.Services.Archives;
using iTerminal.Infrastructure.Services.Archives;

namespace iTerminal.Infrastructure.Services.Archives;

/// <summary>
/// See <see cref="IArchiveCompressionService"/>. Hands each format to its writer:
/// <see cref="ManagedArchiveWriter"/> for ZIP, the TAR family, and the single-file GZIP and BZIP2
/// streams; <see cref="SevenZipArchiveWriter"/> for 7z and <see cref="SevenZipStreamWriter"/> for XZ
/// and TAR.XZ, both when 7-Zip is installed, and <see cref="RarArchiveWriter"/> for RAR when the <c>rar</c> program is.
/// </summary>
public sealed class ArchiveCompressionService(IExternalProcessRunner runner, SevenZipArchiveWriter? sevenZip = null, RarArchiveWriter? rar = null)
    : IArchiveCompressionService
{
    private readonly SevenZipArchiveWriter _sevenZip = sevenZip ?? new SevenZipArchiveWriter(runner);
    private readonly RarArchiveWriter _rar = rar ?? new RarArchiveWriter(runner);

    // Its own writer when none was given: both look 7-Zip up on their own, so a test's stub reaches both only when it is passed in.
    private readonly SevenZipStreamWriter _sevenZipStream = new(runner, sevenZip ?? new SevenZipArchiveWriter(runner));

    public IReadOnlyList<ArchiveFormat> AvailableFormats =>
        [.. ArchiveFormat.All.Where(f => WhyUnavailable(f) is null)];

    public string? WhyUnavailable(ArchiveFormat format) => format.Writer switch
    {
        ArchiveWriterKind.SevenZip or ArchiveWriterKind.SevenZipStream when !_sevenZip.IsAvailable => $"{format.Name} needs 7-Zip installed",
        ArchiveWriterKind.RarCli when !_rar.IsAvailable => "RAR needs the rar program installed",
        _ => null,
    };

    public Task<CompressionResult> CompressAsync(
        string archivePath,
        IReadOnlyList<ArchiveItem> items,
        CompressionOptions options,
        IProgress<ArchiveProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (WhyUnavailable(options.Format) is { } reason)
        {
            throw new InvalidOperationException(reason + ".");
        }

        if (options.HasPassword && !options.Format.SupportsPassword)
        {
            throw new NotSupportedException($"{options.Format.Name} archives cannot be password-protected.");
        }

        if (options.Format.OneFileOnly && (items.Count != 1 || items[0].IsFolder))
        {
            throw new NotSupportedException($"{options.Format.Name} holds one file: compress one file, or choose an archive format.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(archivePath))!);
        return options.Format.Writer switch
        {
            ArchiveWriterKind.Managed => ManagedArchiveWriter.WriteAsync(archivePath, items, options, progress, cancellationToken),
            ArchiveWriterKind.SingleStream => ManagedArchiveWriter.WriteSingleStreamAsync(archivePath, items, options, progress, cancellationToken),
            ArchiveWriterKind.SevenZip => _sevenZip.WriteAsync(archivePath, items, options, progress, cancellationToken),
            ArchiveWriterKind.SevenZipStream => _sevenZipStream.WriteAsync(archivePath, items, options, progress, cancellationToken),
            ArchiveWriterKind.RarCli => _rar.WriteAsync(archivePath, items, options, progress, cancellationToken),
            _ => throw new NotSupportedException($"No writer for {options.Format.Name}."),
        };
    }
}
