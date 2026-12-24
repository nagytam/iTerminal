using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>A result set as fixed-width text lines: the header, a rule, and the rows. A NULL shows as <c>NULL</c>.</summary>
public static class SqlGridText
{
    /// <summary>The widest a column is drawn; a longer value is cut with an ellipsis.</summary>
    public const int MaxColumnWidth = 40;

    /// <summary>The rows drawn: a result of more rows is cut, with a line that says so.</summary>
    public const int MaxDrawnRows = 2000;

    public static IReadOnlyList<string> Lines(SqlResultSet resultSet)
    {
        int columns = resultSet.Columns.Count;
        var widths = new int[columns];
        for (int c = 0; c < columns; c++)
        {
            widths[c] = Math.Min(MaxColumnWidth, Math.Max(1, resultSet.Columns[c].Length));
        }

        var drawn = resultSet.Rows.Take(MaxDrawnRows).Select(row => row.Select(cell => Cell(cell)).ToList()).ToList();
        foreach (var row in drawn)
        {
            for (int c = 0; c < columns && c < row.Count; c++)
            {
                widths[c] = Math.Max(widths[c], Math.Min(MaxColumnWidth, row[c].Length));
            }
        }

        var lines = new List<string>
        {
            Join(resultSet.Columns.Select(name => Cell(name)).ToList(), widths),
            Join(widths.Select(width => new string('-', width)).ToList(), widths),
        };
        foreach (var row in drawn)
        {
            lines.Add(Join(row, widths));
        }

        if (resultSet.Rows.Count > drawn.Count || resultSet.Truncated)
        {
            lines.Add($"... only the first {drawn.Count} rows are shown");
        }

        lines.Add($"({resultSet.Rows.Count} row{(resultSet.Rows.Count == 1 ? string.Empty : "s")})");
        return lines;
    }

    /// <summary>One line: each cell padded to its column's width, and cut to it when longer.</summary>
    private static string Join(IReadOnlyList<string> cells, int[] widths)
    {
        var parts = new List<string>(widths.Length);
        for (int c = 0; c < widths.Length; c++)
        {
            string text = c < cells.Count ? cells[c] : string.Empty;
            parts.Add(text.Length > widths[c] ? text[..Math.Max(0, widths[c] - 1)] + "…" : text.PadRight(widths[c]));
        }

        return string.Join("  ", parts).TrimEnd();
    }

    /// <summary>A cell as one line of text: line breaks become spaces, and NULL is written out.</summary>
    private static string Cell(string? value) => value is null ? "NULL" : value.ReplaceLineEndings(" ");
}
