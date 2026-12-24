using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>Maps an error inside a batch to the line of the script it is on.</summary>
public static partial class SqlErrorLocator
{
    [GeneratedRegex(@"\bLine (\d+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex LineRegex();

    /// <summary>The script line of a line inside a batch: the batch's first line plus the line's offset in it (both 1-based).</summary>
    public static int ScriptLine(int batchStartLine, int lineInBatch) => batchStartLine + Math.Max(1, lineInBatch) - 1;

    /// <summary>The line an engine names in an error message ("Line 3"), or null when the message names none.</summary>
    public static int? LineInMessage(string message) =>
        LineRegex().Match(message) is { Success: true } match && int.TryParse(match.Groups[1].Value, out int line)
            ? line
            : null;
}
