using Microsoft.Data.Sqlite;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>
/// A SQLite file. The file must exist (<c>Mode=ReadWrite</c>): a mistyped path is an error, not a new empty database. Its one schema is <c>main</c>;
/// it has no stored procedures or functions, so the Object Explorer lists only tables and views. The connection is not pooled:
/// a pooled one keeps the file open after the database is closed, so the file cannot be deleted or replaced until the process ends.
/// </summary>
public sealed class SqliteDatabase(string path) : ISqlDatabase
{
    private const string Schema = "main";

    private SqliteConnection? _connection;

    public SqlProvider Provider => SqlProvider.Sqlite;

    private SqliteConnection Connection => _connection ?? throw new InvalidOperationException("The SQLite connection is not open.");

    public async Task<string> OpenAsync(CancellationToken cancellationToken)
    {
        _connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        await _connection.OpenAsync(cancellationToken);
        return "SQLite " + await ScalarAsync("SELECT sqlite_version();", cancellationToken);
    }

    public Task<IReadOnlyList<string>> ListDatabasesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>([Schema]);

    public Task ChangeDatabaseAsync(string name, CancellationToken cancellationToken) =>
        name == Schema ? Task.CompletedTask : throw new InvalidOperationException("A SQLite file has one database: " + Schema + ".");

    public async Task<IReadOnlyList<SqlObject>> ListObjectsAsync(CancellationToken cancellationToken)
    {
        var items = new List<SqlObject>();
        foreach (IReadOnlyList<string?> row in await QueryAsync("SELECT name, type FROM sqlite_master WHERE type IN ('table', 'view') AND name NOT LIKE 'sqlite_%' ORDER BY type, name;", cancellationToken))
        {
            items.Add(new SqlObject(Schema, row[0]!, row[1] == "view" ? SqlObjectKind.View : SqlObjectKind.Table));
        }

        return items;
    }

    public async Task<IReadOnlyList<SqlColumn>> ListColumnsAsync(SqlObject item, CancellationToken cancellationToken)
    {
        var columns = new List<SqlColumn>();
        // PRAGMA table_info: cid, name, type, notnull, dflt_value, pk (the 1-based position in the primary key, 0 when none).
        foreach (IReadOnlyList<string?> row in await QueryAsync($"PRAGMA table_info({Quote(item.Name)});", cancellationToken))
        {
            columns.Add(new SqlColumn(row[1]!, string.IsNullOrEmpty(row[2]) ? "any" : row[2]!, row[3] != "1", row[5] is not null and not "0"));
        }

        return columns;
    }

    public async Task<IReadOnlyList<SqlIndex>> ListIndexesAsync(SqlObject item, CancellationToken cancellationToken)
    {
        var indexes = new List<SqlIndex>();
        // PRAGMA index_list: seq, name, unique, origin ('pk' for the primary key's own index), partial.
        foreach (IReadOnlyList<string?> list in await QueryAsync($"PRAGMA index_list({Quote(item.Name)});", cancellationToken))
        {
            string name = list[1]!;
            var columns = (await QueryAsync($"PRAGMA index_info({Quote(name)});", cancellationToken))
                .Select(column => column[2]!)
                .ToList();
            indexes.Add(new SqlIndex(name, list[2] == "1", list[3] == "pk", columns));
        }

        return indexes;
    }

    public async Task<IReadOnlyList<SqlForeignKey>> ListForeignKeysAsync(SqlObject item, CancellationToken cancellationToken)
    {
        // PRAGMA foreign_key_list: id, seq, table, from, to. The rows of one key share its id.
        var keys = new List<SqlForeignKey>();
        var rows = await QueryAsync($"PRAGMA foreign_key_list({Quote(item.Name)});", cancellationToken);
        foreach (var group in rows.GroupBy(row => row[0]).OrderBy(group => int.Parse(group.Key!)))
        {
            var first = group.First();
            keys.Add(new SqlForeignKey(
                "FK_" + item.Name + "_" + string.Join("_", group.Select(row => row[3])),
                group.Select(row => row[3]!).ToList(),
                first[2]!,
                group.Select(row => row[4] ?? string.Empty).ToList()));
        }

        return keys;
    }

    public async Task<string> GetDefinitionAsync(SqlObject item, CancellationToken cancellationToken)
    {
        await using var command = Connection.CreateCommand();
        command.CommandText = "SELECT sql FROM sqlite_master WHERE name = $name;";
        command.Parameters.AddWithValue("$name", item.Name);
        return (await command.ExecuteScalarAsync(cancellationToken)) as string ?? string.Empty;
    }

    public async Task<SqlBatchResult> ExecuteBatchAsync(SqlBatch batch, CancellationToken cancellationToken)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var resultSets = new List<SqlResultSet>();
        try
        {
            await using var command = Connection.CreateCommand();
            command.CommandText = batch.Text;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            do
            {
                if (reader.FieldCount == 0) continue;
                var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
                var rows = new List<IReadOnlyList<string?>>();
                bool truncated = false;
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (rows.Count == SqlDatabaseLimits.MaxRows)
                    {
                        truncated = true;
                        break;
                    }

                    rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture)).ToList());
                }

                resultSets.Add(new SqlResultSet(columns, rows, truncated));
            }
            while (await reader.NextResultAsync(cancellationToken));

            return new SqlBatchResult(batch.StartLine, batch.Text, resultSets, [], reader.RecordsAffected, started.Elapsed);
        }
        catch (SqliteException exception)
        {
            return new SqlBatchResult(batch.StartLine, batch.Text, resultSets, [], -1, started.Elapsed, exception.Message);
        }
    }

    public async Task<IReadOnlyList<string>> ExecutionPlanAsync(SqlBatch batch, CancellationToken cancellationToken)
    {
        try
        {
            // EXPLAIN QUERY PLAN describes the first statement; its detail column is the plan line.
            return (await QueryAsync("EXPLAIN QUERY PLAN " + batch.Text, cancellationToken))
                .Select(row => row[^1] ?? string.Empty)
                .ToList();
        }
        catch (SqliteException exception)
        {
            return ["The plan is not available: " + exception.Message];
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    private async Task<IReadOnlyList<IReadOnlyList<string?>>> QueryAsync(string sql, CancellationToken cancellationToken)
    {
        await using var command = Connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IReadOnlyList<string?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture)).ToList());
        }

        return rows;
    }

    private async Task<string> ScalarAsync(string sql, CancellationToken cancellationToken)
    {
        await using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static string Quote(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";
}
