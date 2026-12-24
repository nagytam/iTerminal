namespace iTerminal.Application.DevelopmentStudio.Copilot.Catalog;

/// <summary>What a skill or a custom agent is called and what it is for, as its file says.</summary>
/// <param name="Name">The name in the front matter, or the folder or file name when there is none.</param>
/// <param name="Description">The description in the front matter; empty when there is none.</param>
/// <param name="Path">The skill's folder or the agent's file.</param>
public sealed record CopilotDefinition(string Name, string Description, string Path);

/// <summary>Reads the front matter of a skill or agent file: the <c>---</c> block at its start, with one <c>key: value</c> line per entry.</summary>
public static class CopilotDefinitionParser
{
    /// <summary>The definition the text describes. Text without a front matter block takes the fallback name and no description.</summary>
    public static CopilotDefinition Parse(string text, string fallbackName, string path)
    {
        var values = ReadFrontMatter(text);
        string name = values.TryGetValue("name", out string? name_) && !string.IsNullOrWhiteSpace(name_) ? name_ : fallbackName;
        string description = values.TryGetValue("description", out string? description_) ? description_ : string.Empty;
        return new CopilotDefinition(name, description, path);
    }

    internal static Dictionary<string, string> ReadFrontMatter(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StringReader(text);
        if (reader.ReadLine()?.Trim() != "---") return values;

        string? line;
        while ((line = reader.ReadLine()) is not null && line.Trim() != "---")
        {
            int colon = line.IndexOf(':');
            if (colon <= 0) continue;
            string key = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim().Trim('"', '\'');
            values[key] = value;
        }

        return values;
    }
}

/// <summary>Finds the skills and custom agents in the folders the settings name, for the studio to list. The runtime loads them itself.</summary>
public static class CopilotCatalog
{
    /// <summary>The skills: each sub-folder of a folder that holds a <c>SKILL.md</c> file. An unreadable folder contributes nothing.</summary>
    public static IReadOnlyList<CopilotDefinition> Skills(IEnumerable<string> folders) =>
        folders.Where(Directory.Exists)
            .SelectMany(folder => SafeEnumerate(() => Directory.EnumerateDirectories(folder)))
            .Select(skillFolder => Path.Combine(skillFolder, "SKILL.md"))
            .Where(File.Exists)
            .Select(file => Read(file, Path.GetFileName(Path.GetDirectoryName(file)) ?? string.Empty))
            .OrderBy(definition => definition.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>The custom agents: each <c>*.agent.md</c> file of a folder.</summary>
    public static IReadOnlyList<CopilotDefinition> Agents(IEnumerable<string> folders) =>
        folders.Where(Directory.Exists)
            .SelectMany(folder => SafeEnumerate(() => Directory.EnumerateFiles(folder, "*.agent.md")))
            .Select(file => Read(file, Path.GetFileName(file)[..^".agent.md".Length]))
            .OrderBy(definition => definition.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static CopilotDefinition Read(string file, string fallbackName)
    {
        try
        {
            return CopilotDefinitionParser.Parse(File.ReadAllText(file), fallbackName, file);
        }
        catch (IOException)
        {
            return new CopilotDefinition(fallbackName, string.Empty, file);
        }
        catch (UnauthorizedAccessException)
        {
            return new CopilotDefinition(fallbackName, string.Empty, file);
        }
    }

    private static IEnumerable<string> SafeEnumerate(Func<IEnumerable<string>> enumerate)
    {
        try
        {
            return enumerate().ToList();
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }
}
