namespace iTerminal.Application.DevelopmentStudio.Copilot.Catalog;

/// <summary>What a file the studio edits holds: a skill's <c>SKILL.md</c> or a custom agent's <c>*.agent.md</c>.</summary>
public enum CopilotDefinitionKind
{
    Skill,
    Agent,
}

/// <summary>
/// The rules the skill and agent editor works by: the names a new skill or agent may take, the template a new file starts from, and
/// the checks that say whether a saved file will be read as the agent expects. Pure functions, so the rules are tested without a file.
/// </summary>
public static class CopilotAuthoring
{
    /// <summary>The longest name a skill or agent may have.</summary>
    public const int MaxNameLength = 64;

    /// <summary>
    /// A name is 1 to 64 letters, digits, hyphens or underscores, starting with a letter or digit. It becomes a folder or file name, so
    /// nothing that a path would read as a separator or a relative step is allowed.
    /// </summary>
    public static bool IsValidName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return false;
        if (!char.IsAsciiLetterOrDigit(name[0])) return false;
        return name.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }

    /// <summary>The text a new skill's <c>SKILL.md</c> starts with.</summary>
    public static string SkillTemplate(string name) =>
        $"---\nname: {name}\ndescription: Describe what this skill does and when the agent should use it.\n---\n\n# {name}\n\nWrite the instructions the agent follows when this skill applies.\n";

    /// <summary>The text a new custom agent's <c>*.agent.md</c> file starts with.</summary>
    public static string AgentTemplate(string name) =>
        $"---\nname: {name}\ndescription: Describe the role of this agent and when to hand it a task.\n---\n\nYou are the {name} agent. Describe how you work, what you check and what you report back.\n";

    /// <summary>
    /// The problems a saved file has, in the words the editor shows. An empty list means the agent will read it as written.
    /// </summary>
    public static IReadOnlyList<string> Check(string text, CopilotDefinitionKind kind)
    {
        List<string> problems = [];
        string[] lines = text.ReplaceLineEndings("\n").Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            problems.Add("The file must start with a --- front matter block.");
            return problems;
        }

        int close = Array.FindIndex(lines, 1, line => line.Trim() == "---");
        if (close < 0)
        {
            problems.Add("The front matter is not closed: add a --- line after it.");
            return problems;
        }

        var values = CopilotDefinitionParser.ReadFrontMatter(text);
        if (!values.TryGetValue("description", out string? description) || string.IsNullOrWhiteSpace(description))
        {
            problems.Add("The description is empty: the agent reads it to decide when to use this file.");
        }

        if (kind == CopilotDefinitionKind.Skill && string.Join('\n', lines.Skip(close + 1)).Trim().Length == 0)
        {
            problems.Add("The skill has no instructions below the front matter.");
        }

        return problems;
    }
}
