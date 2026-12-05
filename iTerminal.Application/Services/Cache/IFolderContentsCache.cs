using iTerminal.Domain.Data;

namespace iTerminal.Application.Services.Cache;

/// <summary>The listing of each folder kept between runs, so a panel can show its last contents at once.</summary>
public interface IFolderContentsCache
{
    /// <summary>The saved listing of the folder, or null when there is none.</summary>
    Task<FolderContentsCacheEntry?> FindAsync(string path, CancellationToken cancellationToken);

    /// <summary>Stores the listing of the folder, replacing an earlier one.</summary>
    Task SaveAsync(string path, string contentJson, DateTimeOffset savedAtUtc, CancellationToken cancellationToken);
}
