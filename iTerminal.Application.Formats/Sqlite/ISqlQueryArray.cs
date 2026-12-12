using iConsole.Tabular;

namespace iTerminal.Application.Formats.Sqlite;

/// <summary>
/// The result of one <c>SELECT</c> read as a two-axis array that the grid view reads block by block. Call <see cref="InitializeAsync"/>
/// once before the view opens it: it reads the column names and the row count.
/// </summary>
public interface ISqlQueryArray : IGridArraySource
{
    Task InitializeAsync(CancellationToken cancellationToken);

    /// <summary>The rows of the statement, up to <paramref name="maxRows"/>, as the grid view shows them.</summary>
    Task<GridQueryResult> QueryAsync(string text, int maxRows, CancellationToken cancellationToken);
}
