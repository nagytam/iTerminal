using iTerminal.Domain.Data;

namespace iTerminal.Application.Services.Cache;

/// <summary>The folder index's cache between runs: the size and modification time of each indexed folder.</summary>
public interface IFolderIndexCache
{
    /// <summary>Every cached folder, read once at start-up.</summary>
    IReadOnlyList<FolderIndexCacheEntry> LoadAll();

    /// <summary>Stores a folder's size and modification time, adding the folder or updating it.</summary>
    void Save(FolderIndexCacheEntry entry);
}
