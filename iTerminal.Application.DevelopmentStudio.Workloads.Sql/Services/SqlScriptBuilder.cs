using System.Text;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>
/// The scripts the Object Explorer and the query window generate, as SSMS does: SELECT TOP, the INSERT, UPDATE and DELETE
/// templates, CREATE TABLE from the table's metadata, DROP, and EXEC. Names are quoted for the engine they run on.
/// </summary>
public sealed class SqlScriptBuilder(SqlProvider provider)
{
    public SqlProvider Provider { get; } = provider;

    /// <summary>A name quoted for the engine: <c>[name]</c> on SQL Server, <c>"name"</c> for SQLite.</summary>
    public string Quote(string name) => Provider == SqlProvider.SqlServer
        ? "[" + name.Replace("]", "]]") + "]"
        : "\"" + name.Replace("\"", "\"\"") + "\"";

    /// <summary>The object's name, qualified with its schema on SQL Server (SQLite has one schema per file, so the name stands alone).</summary>
    public string Qualified(SqlObject item) =>
        Provider == SqlProvider.SqlServer && !string.IsNullOrEmpty(item.Schema)
            ? Quote(item.Schema) + "." + Quote(item.Name)
            : Quote(item.Name);

    public string SelectTop(SqlObject item, int rows = 1000)
    {
        string name = Qualified(item);
        return Provider == SqlProvider.SqlServer
            ? $"SELECT TOP ({rows}) * FROM {name};"
            : $"SELECT * FROM {name} LIMIT {rows};";
    }

    public string SelectCount(SqlObject item) => $"SELECT COUNT(*) FROM {Qualified(item)};";

    public string Insert(SqlObject item, IReadOnlyList<SqlColumn> columns)
    {
        var names = string.Join(", ", columns.Select(column => Quote(column.Name)));
        var values = string.Join(", ", columns.Select(_ => "NULL"));
        return $"INSERT INTO {Qualified(item)} ({names})\nVALUES ({values});";
    }

    public string Update(SqlObject item, IReadOnlyList<SqlColumn> columns)
    {
        var assignments = string.Join(",\n    ", columns.Select(column => $"{Quote(column.Name)} = NULL"));
        var where = KeyPredicate(columns);
        return $"UPDATE {Qualified(item)}\nSET {assignments}\nWHERE {where};";
    }

    public string Delete(SqlObject item, IReadOnlyList<SqlColumn> columns) =>
        $"DELETE FROM {Qualified(item)}\nWHERE {KeyPredicate(columns)};";

    /// <summary>The primary key as the WHERE of an UPDATE or DELETE template; a placeholder when the table has none.</summary>
    private string KeyPredicate(IReadOnlyList<SqlColumn> columns)
    {
        var keys = columns.Where(column => column.IsPrimaryKey).ToList();
        if (keys.Count == 0) return "1 = 0 /* the table has no primary key: name the row here */";
        return string.Join(" AND ", keys.Select(key => $"{Quote(key.Name)} = NULL /* value */"));
    }

    /// <summary>The DROP of the object. Procedures and functions drop with their own keywords; SQLite has none of them.</summary>
    public string Drop(SqlObject item) => item.Kind switch
    {
        SqlObjectKind.Table => $"DROP TABLE {Qualified(item)};",
        SqlObjectKind.View => $"DROP VIEW {Qualified(item)};",
        SqlObjectKind.Procedure => $"DROP PROCEDURE {Qualified(item)};",
        _ => $"DROP FUNCTION {Qualified(item)};",
    };

    /// <summary>EXEC of a procedure, or a SELECT of a table-valued function (a scalar one is selected the same way).</summary>
    public string Execute(SqlObject item) => item.Kind switch
    {
        SqlObjectKind.Procedure => $"EXEC {Qualified(item)};",
        SqlObjectKind.Function when Provider == SqlProvider.SqlServer => $"SELECT * FROM {Qualified(item)}();",
        _ => $"SELECT * FROM {Qualified(item)};",
    };

    /// <summary>
    /// CREATE TABLE with its columns, primary key and foreign keys, and one CREATE INDEX per index that is not the primary key.
    /// The types are the engine's own type names, read from its metadata.
    /// </summary>
    public string CreateTable(SqlObject table, IReadOnlyList<SqlColumn> columns, IReadOnlyList<SqlIndex> indexes, IReadOnlyList<SqlForeignKey> foreignKeys)
    {
        var sql = new StringBuilder();
        sql.Append("CREATE TABLE ").Append(Qualified(table)).AppendLine(" (");
        var parts = new List<string>();
        foreach (SqlColumn column in columns)
        {
            parts.Add($"    {Quote(column.Name)} {column.DataType}{(column.IsNullable ? " NULL" : " NOT NULL")}");
        }

        var keys = columns.Where(column => column.IsPrimaryKey).Select(column => Quote(column.Name)).ToList();
        if (keys.Count > 0)
        {
            parts.Add($"    PRIMARY KEY ({string.Join(", ", keys)})");
        }

        foreach (SqlForeignKey key in foreignKeys)
        {
            parts.Add($"    FOREIGN KEY ({string.Join(", ", key.Columns.Select(Quote))}) REFERENCES {Quote(key.ReferencedTable)} ({string.Join(", ", key.ReferencedColumns.Select(Quote))})");
        }

        sql.AppendJoin(",\n", parts).AppendLine().Append(");");
        foreach (SqlIndex index in indexes.Where(index => !index.IsPrimaryKey))
        {
            sql.AppendLine().Append("CREATE ").Append(index.IsUnique ? "UNIQUE " : string.Empty)
                .Append("INDEX ").Append(Quote(index.Name)).Append(" ON ").Append(Qualified(table))
                .Append(" (").Append(string.Join(", ", index.Columns.Select(Quote))).Append(");");
        }

        return sql.ToString();
    }
}
