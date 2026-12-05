using iTerminal.Application.Services.Cache;
using iTerminal.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace iTerminal.Infrastructure.Data;

/// <summary>The folder listing cache, kept in the database.</summary>
public sealed class FolderContentsCache(IDbContextFactory<iTerminalDbContext> dbContextFactory) : IFolderContentsCache
{
    public async Task<FolderContentsCacheEntry?> FindAsync(string path, CancellationToken cancellationToken)
    {
        using iTerminalDbContext context = dbContextFactory.CreateDbContext();
        return await context.FolderContentsCacheEntries.FindAsync(path);
    }

    public async Task SaveAsync(string path, string contentJson, DateTimeOffset savedAtUtc, CancellationToken cancellationToken)
    {
        using iTerminalDbContext context = dbContextFactory.CreateDbContext();
        await context.Database.EnsureCreatedAsync(cancellationToken);
        long savedAtMs = savedAtUtc.ToUnixTimeMilliseconds();
        await context.Database.ExecuteSqlAsync($@"
INSERT INTO FolderContentsCache(Path, SavedAtUtc, ContentJson)
VALUES ({path}, {savedAtMs}, {contentJson})
ON CONFLICT(Path) DO UPDATE SET
  SavedAtUtc = excluded.SavedAtUtc,
  ContentJson = excluded.ContentJson;
", cancellationToken);
    }
}
