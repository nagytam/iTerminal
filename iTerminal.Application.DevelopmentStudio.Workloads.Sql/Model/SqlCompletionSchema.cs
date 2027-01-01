namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

/// <summary>
/// The names the query editor completes from: the tables and views of the current database and the columns of each. It is a
/// snapshot read in the background when a database is listed, so the editor's key handler never waits on the server.
/// </summary>
public sealed record SqlCompletionSchema(IReadOnlyList<string> Objects, IReadOnlyDictionary<string, IReadOnlyList<string>> Columns)
{
    /// <summary>How many tables and views have their columns read. A database with more is completed from its first objects only.</summary>
    public const int MaxObjects = 300;

    public static SqlCompletionSchema Empty { get; } = new([], new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase));

    /// <summary>The columns of a table or view, by its name or its schema-qualified name; none when it is not known.</summary>
    public IReadOnlyList<string> ColumnsOf(string table) => Columns.TryGetValue(table, out IReadOnlyList<string>? columns) ? columns : [];
}
