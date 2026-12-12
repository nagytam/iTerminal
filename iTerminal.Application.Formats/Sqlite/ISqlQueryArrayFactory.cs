namespace iTerminal.Application.Formats.Sqlite;

/// <summary>Makes the array of a query's result over a database. The implementation lives in iTerminal.Application.Formats.</summary>
public interface ISqlQueryArrayFactory
{
    ISqlQueryArray Create(ISqliteDatabaseReader reader, string path, string select);
}
