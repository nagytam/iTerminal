namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

/// <summary>The database engines the SQL studio connects to.</summary>
public enum SqlProvider
{
    /// <summary>Microsoft SQL Server, over the network (Microsoft.Data.SqlClient).</summary>
    SqlServer,

    /// <summary>A SQLite database file (Microsoft.Data.Sqlite).</summary>
    Sqlite,
}

/// <summary>
/// A saved connection. It holds no password: the studio asks for one each time it connects, and keeps it only while the session lasts.
/// </summary>
/// <param name="Name">The name the Object Explorer shows.</param>
/// <param name="Provider">The engine.</param>
/// <param name="Server">The SQL Server host (with an instance or port, such as <c>localhost\SQLEXPRESS</c>). Empty for SQLite.</param>
/// <param name="Database">The database to open; empty opens the server's default. For SQLite it is the file path.</param>
/// <param name="UserName">The SQL login. Empty with <paramref name="IntegratedSecurity"/> uses the Windows or Kerberos account.</param>
/// <param name="IntegratedSecurity">Whether the connection uses the current account instead of a login.</param>
/// <param name="TrustServerCertificate">Whether an untrusted server certificate is accepted (a local development server with a self-signed one).</param>
public sealed record SqlConnectionProfile(
    string Name,
    SqlProvider Provider,
    string Server = "",
    string Database = "",
    string UserName = "",
    bool IntegratedSecurity = true,
    bool TrustServerCertificate = false)
{
    /// <summary>The label of the connection in the explorer: the name, or the server and database when it has none.</summary>
    public string Label
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Name)) return Name;
            return Provider == SqlProvider.Sqlite ? Database : $"{Server}/{Database}";
        }
    }
}

/// <summary>One result set of a batch: its column names and its rows, each cell as text (null for SQL NULL).</summary>
/// <param name="Columns">The column names.</param>
/// <param name="Rows">The rows, at most <see cref="SqlDatabaseLimits.MaxRows"/> of them.</param>
/// <param name="Truncated">Whether the result had more rows than were read.</param>
public sealed record SqlResultSet(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows, bool Truncated = false);

/// <summary>One message the engine printed while a batch ran (SQL Server's PRINT and RAISERROR text, or a warning).</summary>
public sealed record SqlMessage(string Text);

/// <summary>What one batch did: its result sets, its messages, the rows it changed and the time it took.</summary>
/// <param name="StartLine">The 1-based line of the script where the batch starts.</param>
/// <param name="Text">The batch's SQL.</param>
/// <param name="ResultSets">The result sets the batch returned, in order.</param>
/// <param name="Messages">The messages the engine printed.</param>
/// <param name="RowsAffected">The rows the batch changed, or -1 when the engine does not count them (a SELECT).</param>
/// <param name="Elapsed">How long the batch ran.</param>
/// <param name="Error">The error the batch stopped with, or null when it succeeded.</param>
/// <param name="ErrorLine">The 1-based line of the script where the error is, when the engine reports one.</param>
public sealed record SqlBatchResult(
    int StartLine,
    string Text,
    IReadOnlyList<SqlResultSet> ResultSets,
    IReadOnlyList<SqlMessage> Messages,
    int RowsAffected,
    TimeSpan Elapsed,
    string? Error = null,
    int? ErrorLine = null)
{
    public bool Succeeded => Error is null;
}

/// <summary>The kinds of object the Object Explorer lists under a database.</summary>
public enum SqlObjectKind
{
    Table,
    View,
    Procedure,
    Function,
}

/// <summary>A table, view, stored procedure or function of a database.</summary>
/// <param name="Schema">The schema (<c>dbo</c> on SQL Server; <c>main</c> for SQLite).</param>
/// <param name="Name">The object's name.</param>
/// <param name="Kind">What the object is.</param>
public sealed record SqlObject(string Schema, string Name, SqlObjectKind Kind)
{
    /// <summary>The name as the Object Explorer shows it: <c>schema.name</c>.</summary>
    public string FullName => string.IsNullOrEmpty(Schema) ? Name : $"{Schema}.{Name}";
}

/// <summary>A column of a table or view.</summary>
public sealed record SqlColumn(string Name, string DataType, bool IsNullable, bool IsPrimaryKey);

/// <summary>An index of a table.</summary>
public sealed record SqlIndex(string Name, bool IsUnique, bool IsPrimaryKey, IReadOnlyList<string> Columns);

/// <summary>A foreign key of a table, and the columns it refers to.</summary>
public sealed record SqlForeignKey(string Name, IReadOnlyList<string> Columns, string ReferencedTable, IReadOnlyList<string> ReferencedColumns);

/// <summary>The limits every engine keeps, so a large result does not fill the memory.</summary>
public static class SqlDatabaseLimits
{
    /// <summary>The rows a batch reads into a result set; the rest is counted as truncated.</summary>
    public const int MaxRows = 10_000;
}

/// <summary>One entry of the query history: what ran, where, when, and how it went.</summary>
public sealed record SqlHistoryEntry(DateTimeOffset At, string Connection, string Database, string Text, bool Succeeded, int RowCount, TimeSpan Elapsed);
