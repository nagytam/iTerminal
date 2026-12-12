using iTerminal.Application.Formats.Sqlite;

namespace iTerminal.Application.Formats.Sqlite;

/// <summary>Makes the <see cref="SqlQueryArray"/> of a query's result, behind <see cref="ISqlQueryArrayFactory"/>.</summary>
public sealed class SqlQueryArrayFactory : ISqlQueryArrayFactory
{
    public ISqlQueryArray Create(ISqliteDatabaseReader reader, string path, string select) => new SqlQueryArray(reader, path, select);
}
