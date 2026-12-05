using iTerminal.Application.Services.Cache;
using iTerminal.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace iTerminal.Infrastructure.Data;

/// <summary>The folder index cache, kept in the database.</summary>
public sealed class FolderIndexCache(IDbContextFactory<iTerminalDbContext> dbContextFactory) : IFolderIndexCache
{
    public IReadOnlyList<FolderIndexCacheEntry> LoadAll()
    {
        using iTerminalDbContext context = dbContextFactory.CreateDbContext();
        context.Database.EnsureCreated();
        return context.FolderIndexCacheEntries.AsNoTracking().ToList();
    }

    public void Save(FolderIndexCacheEntry entry)
    {
        using iTerminalDbContext context = dbContextFactory.CreateDbContext();
        context.Database.EnsureCreated();

        FolderIndexCacheEntry? existing = context.FolderIndexCacheEntries.Find(entry.Path);
        if (existing is null)
        {
            context.FolderIndexCacheEntries.Add(new FolderIndexCacheEntry
            {
                Path = entry.Path,
                Size = entry.Size,
                ModifiedUtc = entry.ModifiedUtc,
            });
        }
        else
        {
            existing.Size = entry.Size;
            existing.ModifiedUtc = entry.ModifiedUtc;
        }

        context.SaveChanges();
    }
}
