using System.Text.RegularExpressions;
using iConsole.Localization;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Reads the agent definitions of a folder: one <c>.md</c> file each, with <c>name</c>, <c>description</c> and
/// <c>subagents</c> in the front matter and the instructions below it. The front matter is read leniently, because a
/// description often holds a colon that strict YAML refuses. Other keys, such as <c>tools</c> and <c>model</c>, are ignored.
/// </summary>
internal static partial class AiAgentFiles
{
    internal const int MaxFileBytes = 256 * 1024;

    public static List<AiAgentDefinition> Load(string folder, List<string> problems)
    {
        var agents = new List<AiAgentDefinition>();
        foreach (string file in Directory.EnumerateFiles(folder, "*.md").Order(StringComparer.Ordinal))
        {
            try
            {
                if (new FileInfo(file).Length > MaxFileBytes)
                {
                    problems.Add($"{file}: {UiText.Get("AiExt.AgentTooLarge", "the file is too large")}");
                    continue;
                }

                if (Parse(File.ReadAllText(file), Path.GetFileNameWithoutExtension(file)) is { } agent)
                {
                    agents.Add(agent);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{file}: {exception.Message}");
            }
        }

        return agents;
    }

    /// <summary>The names in <c>a, b</c> or <c>[a, b]</c>.</summary>
    public static IReadOnlyList<string> Names(string list) =>
        [.. list.Split([',', '[', ']', ' '], StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim('"', '\'')).Where(n => n.Length > 0 && n != "-")];

    /// <summary>The agent a file defines, or null for a file without front matter, such as a README.</summary>
    internal static AiAgentDefinition? Parse(string text, string fileName)
    {
        string[] lines = text.ReplaceLineEndings("\n").TrimStart('\uFEFF').Split('\n');
        int end = lines.Length > 1 && lines[0].TrimEnd() == "---" ? Array.FindIndex(lines, 1, l => l.TrimEnd() == "---") : -1;
        if (end < 0)
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? key = null;
        foreach (string line in lines[1..end])
        {
            if (Entry().Match(line) is { Success: true } entry)
            {
                key = entry.Groups[1].Value;
                string value = entry.Groups[2].Value.Trim();
                values[key] = value is "|" or ">" or "|-" or ">-" ? string.Empty : value;
            }
            else if (key is not null && line.Trim().Length > 0)
            {
                // A continuation line, or an item of a list.
                values[key] = $"{values[key]} {line.Trim()}".Trim();
            }
        }

        string Value(string name) => values.TryGetValue(name, out string? value) ? Unquote(value) : string.Empty;

        string name = Value("name");
        return new AiAgentDefinition(name.Length > 0 ? name : fileName, Value("description"), string.Join('\n', lines[(end + 1)..]).Trim())
        {
            Subagents = Names(Value("subagents")),
        };
    }

    private static string Unquote(string value) =>
        value.Length > 1 && value[0] == value[^1] && value[0] is '"' or '\'' ? value[1..^1] : value;

    [GeneratedRegex(@"^([A-Za-z_][A-Za-z0-9_-]*):(.*)$")]
    private static partial Regex Entry();
}
