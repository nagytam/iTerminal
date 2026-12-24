using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>
/// One open connection to a database engine: the metadata the Object Explorer shows, and the batches the query window runs. The
/// studio uses one connection at a time, so an implementation need not be safe for parallel calls.
/// </summary>
public interface ISqlDatabase : IAsyncDisposable
{
    SqlProvider Provider { get; }

    /// <summary>Opens the connection and returns the engine's version line.</summary>
    Task<string> OpenAsync(CancellationToken cancellationToken);

    /// <summary>The databases on the server (the one file for SQLite).</summary>
    Task<IReadOnlyList<string>> ListDatabasesAsync(CancellationToken cancellationToken);

    /// <summary>Makes <paramref name="name"/> the current database of the connection.</summary>
    Task ChangeDatabaseAsync(string name, CancellationToken cancellationToken);

    /// <summary>The tables, views, stored procedures and functions of the current database.</summary>
    Task<IReadOnlyList<SqlObject>> ListObjectsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SqlColumn>> ListColumnsAsync(SqlObject item, CancellationToken cancellationToken);

    Task<IReadOnlyList<SqlIndex>> ListIndexesAsync(SqlObject item, CancellationToken cancellationToken);

    Task<IReadOnlyList<SqlForeignKey>> ListForeignKeysAsync(SqlObject item, CancellationToken cancellationToken);

    /// <summary>The CREATE text of a view, procedure or function (or the table's CREATE for SQLite); empty when the engine keeps none.</summary>
    Task<string> GetDefinitionAsync(SqlObject item, CancellationToken cancellationToken);

    /// <summary>Runs one batch. An error is part of the result, not thrown: the studio shows it and goes on.</summary>
    Task<SqlBatchResult> ExecuteBatchAsync(SqlBatch batch, CancellationToken cancellationToken);

    /// <summary>The estimated execution plan of a batch, one line per plan row. The batch is not run.</summary>
    Task<IReadOnlyList<string>> ExecutionPlanAsync(SqlBatch batch, CancellationToken cancellationToken);
}
