using System.Text.RegularExpressions;

namespace iTerminal.Application.Formats.Bibliography;

/// <summary>
/// The summary the F3 viewer puts above a BibTeX bibliography (<c>.bib</c>): the number of entries and of each type, the
/// number of unique keys, the keys that are used more than once (which BibTeX silently merges), and the entries that
/// lack a title, an author or a year. The text itself is shown below it.
/// </summary>
public static partial class BibTexSummary
{
    private const int MaxListed = 20;

    /// <summary>True when the file name is a BibTeX bibliography.</summary>
    public static bool Applies(string fileName) => Path.GetExtension(fileName).Equals(".bib", StringComparison.OrdinalIgnoreCase);

    /// <summary>The summary lines. Throws <see cref="FormatException"/> when the text holds no BibTeX entry.</summary>
    public static IReadOnlyList<string> Summarize(string text)
    {
        var entries = new List<(string Type, string Key, string Body)>();
        var strings = 0;
        MatchCollection starts = EntryStart().Matches(text);
        foreach (Match start in starts)
        {
            string type = start.Groups["type"].Value.ToLowerInvariant();
            if (type == "string")
            {
                strings++;
                continue;
            }

            if (type is "preamble" or "comment")
            {
                continue;
            }

            int open = start.Groups["open"].Index;
            int close = BodyEnd(text, open);
            entries.Add((type, start.Groups["key"].Value.Trim(), text[(open + 1)..close]));
        }

        if (entries.Count == 0 && strings == 0)
        {
            throw new FormatException("the text holds no BibTeX entry");
        }

        var lines = new List<string>
        {
            "Entries: " + entries.Count + (entries.Count == 0 ? string.Empty : " (" + TypeCounts(entries.Select(entry => entry.Type)) + ")"),
            "String macros: " + strings,
        };

        var keys = entries.Select(entry => entry.Key).Where(key => key.Length > 0).ToList();
        lines.Add("Unique keys: " + keys.Distinct(StringComparer.Ordinal).Count());
        var duplicates = keys.GroupBy(key => key, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        lines.Add("Duplicate keys: " + (duplicates.Count == 0 ? "none" : string.Join(", ", duplicates.Take(MaxListed))));

        var missingTitle = entries.Where(entry => !Has(entry.Body, "title")).Select(entry => entry.Key).ToList();
        var missingAuthor = entries.Where(entry => !Has(entry.Body, "author") && !Has(entry.Body, "editor")).Select(entry => entry.Key).ToList();
        var missingYear = entries.Where(entry => !Has(entry.Body, "year") && !Has(entry.Body, "date")).Select(entry => entry.Key).ToList();
        lines.Add($"Without a title: {missingTitle.Count}, without an author or editor: {missingAuthor.Count}, without a year: {missingYear.Count}");
        return lines;
    }

    private static string TypeCounts(IEnumerable<string> types) =>
        string.Join(", ", types.GroupBy(type => type, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key} {group.Count()}"));

    /// <summary>
    /// True when the entry body sets the field (<c>title = {...}</c>, <c>year = 2020</c>). A field starts a line or follows
    /// a comma, so <c>@misc{key, title = {...}}</c> on one line is found too.
    /// </summary>
    private static bool Has(string body, string field) =>
        Regex.IsMatch(body, @"(?im)(?:^|,)\s*" + field + @"\s*=\s*\S");

    /// <summary>The index of the entry's closing brace or parenthesis, which matches the opening one, skipping quoted text.</summary>
    private static int BodyEnd(string text, int open)
    {
        char opening = text[open];
        char closing = opening == '(' ? ')' : '}';
        int depth = 0;
        bool quoted = false;
        for (int i = open; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '"' && (i == 0 || text[i - 1] != '\\'))
            {
                quoted = !quoted;
            }

            if (quoted)
            {
                continue;
            }

            if (c == opening)
            {
                depth++;
            }
            else if (c == closing && --depth == 0)
            {
                return i;
            }
        }

        return text.Length;
    }

    [GeneratedRegex(@"@(?<type>[A-Za-z]+)\s*(?<open>[\{\(])\s*(?<key>[^,\s\}\)]*)", RegexOptions.CultureInvariant)]
    private static partial Regex EntryStart();
}
