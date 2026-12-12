using iTerminal.Application.DevelopmentStudio.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Specs;

/// <summary>
/// Reads a Gherkin feature file, the BDD syntax Reqnroll runs, into the tree the Spec Explorer lists: the feature, its
/// background, rules and scenarios, and the steps of each. It reads the English keywords, which is Reqnroll's default
/// language, and it skips what does not name a row: tags, comments, descriptions, doc strings and example tables. A file
/// with no <c>Feature:</c> line is not a feature file, and gives null.
/// </summary>
public static class GherkinParser
{
    private static readonly (string Keyword, string Prefix)[] ScenarioKeywords =
    [
        ("Scenario Outline", "Scenario Outline:"),
        ("Scenario Template", "Scenario Template:"),
        ("Scenario", "Scenario:"),
        ("Example", "Example:"),
    ];

    private static readonly HashSet<string> StepKeywords = new(StringComparer.Ordinal) { "Given", "When", "Then", "And", "But", "*" };

    /// <summary>
    /// Parses the lines of <paramref name="path"/>. <paramref name="bindings"/> decides which step definition each step runs with;
    /// without it every step is undefined.
    /// </summary>
    public static SpecFeature? Parse(string path, string relativePath, IReadOnlyList<string> lines, StepBindingMatcher? bindings = null)
    {
        string? name = null;
        int featureLine = 0;
        var rootItems = new List<SpecItem>();

        // The open backgrounds, rules and scenarios, outermost first. A step goes to the innermost open background or scenario.
        var open = new List<OpenItem>();
        bool inDocString = false;

        for (int index = 0; index < lines.Count; index++)
        {
            string line = lines[index].Trim();
            if (line.StartsWith("\"\"\"", StringComparison.Ordinal) || line.StartsWith("```", StringComparison.Ordinal))
            {
                inDocString = !inDocString;
                continue;
            }

            if (inDocString || line.Length == 0 || line[0] is '#' or '@' or '|') continue;

            if (name is null)
            {
                if (StartsWithKeyword(line, "Feature:", out string featureName))
                {
                    name = featureName;
                    featureLine = index + 1;
                }

                continue;
            }

            if (StartsWithKeyword(line, "Rule:", out string ruleName))
            {
                CloseAll(open, rootItems);
                open.Add(new OpenItem(SpecItemKind.Rule, "Rule", ruleName, index + 1));
            }
            else if (StartsWithKeyword(line, "Background:", out _))
            {
                CloseScenarioLevel(open, rootItems);
                open.Add(new OpenItem(SpecItemKind.Background, "Background", string.Empty, index + 1));
            }
            else if (ScenarioKeyword(line) is { } scenario)
            {
                CloseScenarioLevel(open, rootItems);
                open.Add(new OpenItem(SpecItemKind.Scenario, scenario.Keyword, scenario.Text, index + 1));
            }
            else if (StepOf(line) is { } step && open.Count > 0 && open[^1].Kind is SpecItemKind.Background or SpecItemKind.Scenario)
            {
                AddStep(open[^1], step.Keyword, step.Text, index + 1, bindings);
            }
        }

        CloseAll(open, rootItems);
        return name is null ? null : new SpecFeature(path, relativePath, name, featureLine, rootItems);
    }

    /// <summary>Closes the open scenario or background (and nothing above a rule), so the next block of that level starts beside it.</summary>
    private static void CloseScenarioLevel(List<OpenItem> open, List<SpecItem> rootItems)
    {
        while (open.Count > 0 && open[^1].Kind != SpecItemKind.Rule) CloseInnermost(open, rootItems);
    }

    private static void CloseAll(List<OpenItem> open, List<SpecItem> rootItems)
    {
        while (open.Count > 0) CloseInnermost(open, rootItems);
    }

    /// <summary>Turns the innermost open item into a tree node and adds it to the item it sits in, or to the feature.</summary>
    private static void CloseInnermost(List<OpenItem> open, List<SpecItem> rootItems)
    {
        OpenItem closed = open[^1];
        open.RemoveAt(open.Count - 1);
        var item = new SpecItem(closed.Kind, closed.Keyword, closed.Text, closed.Line, closed.Children);
        (open.Count > 0 ? open[^1].Children : rootItems).Add(item);
    }

    /// <summary>
    /// Adds a step. <c>And</c>, <c>But</c> and <c>*</c> take the kind of the step before them, so a binding of that kind is preferred
    /// (see <see cref="StepBindingMatcher.Find"/>).
    /// </summary>
    private static void AddStep(OpenItem owner, string keyword, string text, int line, StepBindingMatcher? bindings)
    {
        string kind = keyword is "And" or "But" or "*" ? owner.LastStepKeyword : keyword;
        owner.LastStepKeyword = kind;
        var binding = bindings?.Find(kind, text);
        owner.Children.Add(new SpecItem(SpecItemKind.Step, keyword, text, line, []) { Binding = binding });
    }

    private static (string Keyword, string Text)? StepOf(string line)
    {
        int space = line.IndexOf(' ', StringComparison.Ordinal);
        string word = space < 0 ? line : line[..space];
        if (!StepKeywords.Contains(word)) return null;
        return (word, space < 0 ? string.Empty : line[(space + 1)..].Trim());
    }

    private static (string Keyword, string Text)? ScenarioKeyword(string line)
    {
        foreach (var (keyword, prefix) in ScenarioKeywords)
        {
            if (StartsWithKeyword(line, prefix, out string text)) return (keyword, text);
        }

        return null;
    }

    private static bool StartsWithKeyword(string line, string prefix, out string rest)
    {
        if (line.StartsWith(prefix, StringComparison.Ordinal))
        {
            rest = line[prefix.Length..].Trim();
            return true;
        }

        rest = string.Empty;
        return false;
    }

    /// <summary>An open background, rule or scenario, with the children it has collected so far.</summary>
    private sealed class OpenItem(SpecItemKind kind, string keyword, string text, int line)
    {
        public SpecItemKind Kind { get; } = kind;
        public string Keyword { get; } = keyword;
        public string Text { get; } = text;
        public int Line { get; } = line;
        public List<SpecItem> Children { get; } = [];

        /// <summary>The kind of the last step (Given, When or Then), which an <c>And</c> or <c>But</c> continues.</summary>
        public string LastStepKeyword { get; set; } = "Given";
    }
}
