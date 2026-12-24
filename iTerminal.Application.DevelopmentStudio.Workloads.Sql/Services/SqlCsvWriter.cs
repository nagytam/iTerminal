using System.Text;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>A result set as CSV (RFC 4180): a header row, then one line per row; a NULL is an empty field.</summary>
public static class SqlCsvWriter
{
    public static string Write(SqlResultSet resultSet)
    {
        var text = new StringBuilder();
        text.Append(string.Join(',', resultSet.Columns.Select(Field))).Append("\r\n");
        foreach (IReadOnlyList<string?> row in resultSet.Rows)
        {
            text.Append(string.Join(',', row.Select(cell => cell is null ? string.Empty : Field(cell)))).Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary>A field quoted when it holds a comma, a quote or a line break; quotes inside it are doubled.</summary>
    public static string Field(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
}
