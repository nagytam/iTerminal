using iTerminal.Application.Services.Scanning;
using iTerminal.Infrastructure.Services.Scanning;

namespace iTerminal.Infrastructure.Services.Scanning;

public sealed class ScanService(IScannerBackend backend) : IScanService
{
    public Task<ScannerListing> ListScannersAsync(CancellationToken cancellationToken = default) =>
        backend.ListAsync(cancellationToken);

    public Task<ScanResult> ScanAsync(ScannerDevice scanner, ScanOptions options, CancellationToken cancellationToken = default) =>
        backend.ScanAsync(scanner, options, cancellationToken);

    public async Task<SaveResult> SaveAsync(ScanPage page, string filePath, ScanFileFormat format, CancellationToken cancellationToken = default)
    {
        try
        {
            byte[] encoded = await Task.Run(() => ScanImageCodec.Encode(page, format), cancellationToken);
            await File.WriteAllBytesAsync(filePath, encoded, cancellationToken);
            return new SaveResult(true, $"Saved {Path.GetFileName(filePath)}.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new SaveResult(false, ex.Message);
        }
    }
}
