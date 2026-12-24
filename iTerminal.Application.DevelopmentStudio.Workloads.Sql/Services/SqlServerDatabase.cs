using System.Diagnostics;
using System.Globalization;
using Microsoft.Data.SqlClient;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>
/// A SQL Server connection. The metadata comes from the catalog views (<c>sys.*</c>) and INFORMATION_SCHEMA, the batches run as
/// they are typed (no timeout, as SSMS runs them), and the PRINT and RAISERROR messages are collected from the connection.
/// </summary>
public sealed class SqlServerDatabase(SqlConnectionProfile profile, string? password) : ISqlDatabase
{
    private readonly object _messagesGate = new();
    private readonly List<SqlMessage> _messages = [];
    private SqlConnection? _connection;

    public SqlProvider Provider => SqlProvider.SqlServer;

    /// <summary>The connection string the profile and the password make. The builder escapes every value.</summary>
    public static string BuildConnectionString(SqlConnectionProfile profile, string? password)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = profile.Server,
            InitialCatalog = profile.Database,
            Encrypt = true,
            TrustServerCertificate = profile.TrustServerCertificate,
            ConnectTimeout = 15,
            ApplicationName = "iTerminal SQL studio",
        };
        if (profile.IntegratedSecurity)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.UserID = profile.UserName;
            builder.Password = password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    private SqlConnection Connection => _connection ?? throw new InvalidOperationException("The SQL Server connection is not open.");

    public async Task<string> OpenAsync(CancellationToken cancellationToken)
    {
        _connection = new SqlConnection(BuildConnectionString(profile, password));
        _connection.InfoMessage += (_, args) =>
        {
            lock (_messagesGate)
            {
                foreach (SqlError error in args.Errors)
                {
                    _messages.Add(new SqlMessage(error.Message));
                }
            }
        };
        await _connection.OpenAsync(cancellationToken);
        return (await ScalarTextAsync("SELECT @@VERSION;", cancellationToken)).Split('\n')[0].Trim();
    }

    public async Task<IReadOnlyList<string>> ListDatabasesAsync(CancellationToken cancellationToken)
    {
        var names = new List<string>();
        foreach (IReadOnlyList<string?> row in await QueryAsync("SELECT name FROM sys.databases WHERE state_desc = 'ONLINE' ORDER BY name;", cancellationToken))
        {
            names.Add(row[0]!);
        }

        return names;
    }

    public Task ChangeDatabaseAsync(string name, CancellationToken cancellationToken)
    {
        // ChangeDatabase has no asynchronous form; it only switches the catalog of an open connection.
        return Task.Run(() => Connection.ChangeDatabase(name), cancellationToken);
    }

    public async Task<IReadOnlyList<SqlObject>> ListObjectsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT s.name, o.name, o.type
            FROM sys.objects AS o
            JOIN sys.schemas AS s ON s.schema_id = o.schema_id
            WHERE o.is_ms_shipped = 0 AND o.type IN ('U', 'V', 'P', 'FN', 'IF', 'TF')
            ORDER BY s.name, o.name;
            """;
        var items = new List<SqlObject>();
        foreach (IReadOnlyList<string?> row in await QueryAsync(sql, cancellationToken))
        {
            SqlObjectKind kind = row[2]!.Trim() switch
            {
                "U" => SqlObjectKind.Table,
                "V" => SqlObjectKind.View,
                "P" => SqlObjectKind.Procedure,
                _ => SqlObjectKind.Function,
            };
            items.Add(new SqlObject(row[0]!, row[1]!, kind));
        }

        return items;
    }

    public async Task<IReadOnlyList<SqlColumn>> ListColumnsAsync(SqlObject item, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT c.COLUMN_NAME, c.DATA_TYPE, c.CHARACTER_MAXIMUM_LENGTH, c.NUMERIC_PRECISION, c.NUMERIC_SCALE, c.IS_NULLABLE,
                   CASE WHEN EXISTS (
                       SELECT 1 FROM sys.indexes AS i
                       JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                       JOIN sys.columns AS sc ON sc.object_id = ic.object_id AND sc.column_id = ic.column_id
                       WHERE i.is_primary_key = 1 AND i.object_id = @id AND sc.name = c.COLUMN_NAME) THEN 1 ELSE 0 END
            FROM INFORMATION_SCHEMA.COLUMNS AS c
            WHERE c.TABLE_SCHEMA = @schema AND c.TABLE_NAME = @name
            ORDER BY c.ORDINAL_POSITION;
            """;
        int id = await ObjectIdAsync(item, cancellationToken);
        var columns = new List<SqlColumn>();
        foreach (IReadOnlyList<string?> row in await QueryAsync(sql, cancellationToken, ("@id", id), ("@schema", item.Schema), ("@name", item.Name)))
        {
            columns.Add(new SqlColumn(row[0]!, TypeText(row[1]!, row[2], row[3], row[4]), row[5] == "YES", row[6] == "1"));
        }

        return columns;
    }

    public async Task<IReadOnlyList<SqlIndex>> ListIndexesAsync(SqlObject item, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT i.name, i.is_unique, i.is_primary_key, c.name
            FROM sys.indexes AS i
            JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = @id AND i.name IS NOT NULL
            ORDER BY i.name, ic.key_ordinal;
            """;
        int id = await ObjectIdAsync(item, cancellationToken);
        return (await QueryAsync(sql, cancellationToken, ("@id", id)))
            .GroupBy(row => row[0]!)
            .Select(group => new SqlIndex(group.Key, IsTrue(group.First()[1]), IsTrue(group.First()[2]), group.Select(row => row[3]!).ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<SqlForeignKey>> ListForeignKeysAsync(SqlObject item, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT f.name, parent.name, OBJECT_NAME(f.referenced_object_id), referenced.name
            FROM sys.foreign_keys AS f
            JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = f.object_id
            JOIN sys.columns AS parent ON parent.object_id = fkc.parent_object_id AND parent.column_id = fkc.parent_column_id
            JOIN sys.columns AS referenced ON referenced.object_id = fkc.referenced_object_id AND referenced.column_id = fkc.referenced_column_id
            WHERE f.parent_object_id = @id
            ORDER BY f.name, fkc.constraint_column_id;
            """;
        int id = await ObjectIdAsync(item, cancellationToken);
        return (await QueryAsync(sql, cancellationToken, ("@id", id)))
            .GroupBy(row => row[0]!)
            .Select(group => new SqlForeignKey(
                group.Key,
                group.Select(row => row[1]!).ToList(),
                group.First()[2]!,
                group.Select(row => row[3]!).ToList()))
            .ToList();
    }

    public async Task<string> GetDefinitionAsync(SqlObject item, CancellationToken cancellationToken)
    {
        return await ScalarTextAsync("SELECT OBJECT_DEFINITION(OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@name)));", cancellationToken, ("@schema", item.Schema), ("@name", item.Name));
    }

    public async Task<SqlBatchResult> ExecuteBatchAsync(SqlBatch batch, CancellationToken cancellationToken)
    {
        var started = Stopwatch.StartNew();
        var resultSets = new List<SqlResultSet>();
        string? error = null;
        int? errorLine = null;
        int rowsAffected = -1;
        List<SqlMessage> messages;
        lock (_messagesGate)
        {
            _messages.Clear();
        }

        try
        {
            await using SqlCommand command = Connection.CreateCommand();
            command.CommandText = batch.Text;
            command.CommandTimeout = 0;
            using CancellationTokenRegistration registration = cancellationToken.Register(() => command.Cancel());
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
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

                    rows.Add(ReadRow(reader));
                }

                resultSets.Add(new SqlResultSet(columns, rows, truncated));
            }
            while (await reader.NextResultAsync(cancellationToken));
            rowsAffected = reader.RecordsAffected;
        }
        catch (SqlException exception)
        {
            error = exception.Message;
            errorLine = exception.LineNumber > 0 ? SqlErrorLocator.ScriptLine(batch.StartLine, exception.LineNumber) : null;
        }

        lock (_messagesGate)
        {
            messages = [.. _messages];
        }

        if (cancellationToken.IsCancellationRequested && error is null)
        {
            error = "The batch was cancelled.";
        }

        return new SqlBatchResult(batch.StartLine, batch.Text, resultSets, messages, rowsAffected, started.Elapsed, error, errorLine);
    }

    public async Task<IReadOnlyList<string>> ExecutionPlanAsync(SqlBatch batch, CancellationToken cancellationToken)
    {
        // SET SHOWPLAN_TEXT makes the next batch return its plan instead of running it; it is switched off again at once.
        await using (SqlCommand on = Connection.CreateCommand())
        {
            on.CommandText = "SET SHOWPLAN_TEXT ON;";
            await on.ExecuteNonQueryAsync(cancellationToken);
        }

        try
        {
            await using SqlCommand command = Connection.CreateCommand();
            command.CommandText = batch.Text;
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            var lines = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
            {
                lines.Add(reader.IsDBNull(0) ? string.Empty : reader.GetString(0));
            }

            return lines;
        }
        catch (SqlException exception)
        {
            return ["The plan is not available: " + exception.Message];
        }
        finally
        {
            await using SqlCommand off = Connection.CreateCommand();
            off.CommandText = "SET SHOWPLAN_TEXT OFF;";
            await off.ExecuteNonQueryAsync(CancellationToken.None);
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

    private async Task<int> ObjectIdAsync(SqlObject item, CancellationToken cancellationToken)
    {
        string text = await ScalarTextAsync("SELECT OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@name));", cancellationToken, ("@schema", item.Schema), ("@name", item.Name));
        return int.TryParse(text, CultureInfo.InvariantCulture, out int id) ? id : 0;
    }

    /// <summary>A bit column as the reader's text: SQL Server's bit reads as <c>True</c> or <c>False</c>, a CASE as <c>1</c> or <c>0</c>.</summary>
    private static bool IsTrue(string? text) => text is "1" or "True";

    /// <summary>The type as SSMS writes it: <c>nvarchar(50)</c>, <c>nvarchar(max)</c>, <c>decimal(10, 2)</c>, or the bare name.</summary>
    public static string TypeText(string dataType, string? length, string? precision, string? scale)
    {
        return dataType.ToLowerInvariant() switch
        {
            "varchar" or "nvarchar" or "char" or "nchar" or "varbinary" or "binary" when length is not null =>
                $"{dataType}({(length == "-1" ? "max" : length)})",
            "decimal" or "numeric" when precision is not null => $"{dataType}({precision}, {scale ?? "0"})",
            _ => dataType,
        };
    }

    private async Task<IReadOnlyList<IReadOnlyList<string?>>> QueryAsync(string sql, CancellationToken cancellationToken, params (string Name, object? Value)[] parameters)
    {
        await using SqlCommand command = Connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object? value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IReadOnlyList<string?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(ReadRow(reader));
        }

        return rows;
    }

    private async Task<string> ScalarTextAsync(string sql, CancellationToken cancellationToken, params (string Name, object? Value)[] parameters)
    {
        await using SqlCommand command = Connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object? value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static IReadOnlyList<string?> ReadRow(SqlDataReader reader) =>
        Enumerable.Range(0, reader.FieldCount)
            .Select(i => reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))
            .ToList();
}
