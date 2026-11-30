using iConsole.Data;

namespace iConsole.Interfaces;

public static class IFileSystemExtensions
{
    /// <summary>Whether a file or a folder is at <paramref name="url"/>, asked without blocking the caller.</summary>
    public static async Task<bool> EntryExistsAsync(this IFileSystem fileSystem, Url url, CancellationToken cancellationToken) =>
        await fileSystem.ExistsFileAsync(url, cancellationToken) || await fileSystem.ExistsFolderAsync(url, cancellationToken);
}
