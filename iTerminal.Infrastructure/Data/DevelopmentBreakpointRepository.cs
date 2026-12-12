using iTerminal.Application.Services.Development;
using iTerminal.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Data.Common;

namespace iTerminal.Infrastructure.Data;

/// <summary>
/// Keeps the Development studio's breakpoints in the <c>DevelopmentBreakpoints</c> table. A database failure is logged and
/// reported as an empty read or a no-op write, so the studio keeps working in memory.
/// </summary>
public sealed class DevelopmentBreakpointRepository(IDbContextFactory<iTerminalDbContext> dbContextFactory, ILogger? logger = null) : IBreakpointRepository
{
    public async Task<IReadOnlyList<(string Path, int Line)>> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using iTerminalDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            List<DevelopmentBreakpointEntry> rows = await context.DevelopmentBreakpoints.AsNoTracking().ToListAsync(cancellationToken);
            return rows.Select(row => (row.Path, row.Line)).ToList();
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or InvalidOperationException or IOException)
        {
            logger?.Warning(exception, "Could not read the saved breakpoints");
            return [];
        }
    }

    public async Task SaveAsync(string path, int line, bool set, CancellationToken cancellationToken = default)
    {
        try
        {
            await using iTerminalDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            if (set)
            {
                if (await context.DevelopmentBreakpoints.FindAsync([path, line], cancellationToken) is null)
                {
                    context.DevelopmentBreakpoints.Add(new DevelopmentBreakpointEntry { Path = path, Line = line });
                    await context.SaveChangesAsync(cancellationToken);
                }
            }
            else
            {
                await context.DevelopmentBreakpoints.Where(entry => entry.Path == path && entry.Line == line).ExecuteDeleteAsync(cancellationToken);
            }
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or InvalidOperationException or IOException)
        {
            logger?.Warning(exception, "Could not save the breakpoint at {Path}:{Line}", path, line);
        }
    }

    public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using iTerminalDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            await context.DevelopmentBreakpoints.ExecuteDeleteAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException or InvalidOperationException or IOException)
        {
            logger?.Warning(exception, "Could not clear the saved breakpoints");
        }
    }
}
