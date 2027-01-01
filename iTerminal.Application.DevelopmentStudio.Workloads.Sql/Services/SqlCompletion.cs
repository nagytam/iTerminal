using System.Text.RegularExpressions;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

public enum SqlCompletionKind
{
    Keyword,
    Function,
    Table,
    Alias,
    Column,
}

/// <summary>One suggestion: the text it inserts, and what it is.</summary>
public sealed record SqlCompletionItem(string Text, SqlCompletionKind Kind);

/// <summary>The identifier being typed before the cursor (<see cref="Prefix"/>) and the suggestions for it, best first.</summary>
public sealed record SqlCompletionResult(string Prefix, IReadOnlyList<SqlCompletionItem> Items)
{
    public static SqlCompletionResult None { get; } = new(string.Empty, []);
}

/// <summary>
/// SQL completion for the query editor. It works on the whole script and a cursor offset, so it is pure and tested without a
/// server. It offers:
/// <list type="bullet">
/// <item>after <c>alias.</c> or <c>table.</c>: the columns of that table;</item>
/// <item>after FROM, JOIN, UPDATE, INTO or TABLE: the tables and views of the database;</item>
/// <item>elsewhere: the columns and aliases of the tables the script names, then the tables, the keywords and the functions.</item>
/// </list>
/// Nothing is offered inside a string, a quoted identifier or a comment.
/// </summary>
public static partial class SqlCompletion
{
    public const int MaxItems = 200;

    private static readonly string[] Keywords =
    [
        "SELECT", "DISTINCT", "TOP", "FROM", "WHERE", "JOIN", "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "CROSS", "ON", "AND", "OR",
        "NOT", "IN", "IS", "NULL", "LIKE", "BETWEEN", "EXISTS", "AS", "ORDER", "BY", "GROUP", "HAVING", "ASC", "DESC", "LIMIT",
        "OFFSET", "UNION", "ALL", "INSERT", "INTO", "VALUES", "UPDATE", "SET", "DELETE", "CREATE", "TABLE", "VIEW", "INDEX", "DROP",
        "ALTER", "CASE", "WHEN", "THEN", "ELSE", "END", "WITH", "PRIMARY", "KEY", "FOREIGN", "REFERENCES", "DEFAULT", "CONSTRAINT",
        "EXCEPT", "INTERSECT", "USING",
    ];

    private static readonly string[] Functions =
    [
        "COUNT", "SUM", "AVG", "MIN", "MAX", "COALESCE", "NULLIF", "CAST", "UPPER", "LOWER", "TRIM", "LENGTH", "SUBSTRING", "ROUND",
        "ABS", "ROW_NUMBER",
    ];

    /// <summary>Words that can follow a table name without being its alias.</summary>
    private static readonly HashSet<string> NotAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        "WHERE", "JOIN", "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "CROSS", "ON", "GROUP", "ORDER", "HAVING", "UNION", "VALUES",
        "SET", "WITH", "LIMIT", "OFFSET", "USING", "WHEN", "EXCEPT", "INTERSECT", "SELECT", "AS", "FROM", "NATURAL", "WHERE",
    };

    private static readonly HashSet<string> TableKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "FROM", "JOIN", "UPDATE", "INTO", "TABLE",
    };

    /// <summary>A table named after FROM, JOIN, UPDATE or INTO, with an optional alias.</summary>
    [GeneratedRegex(@"\b(?:FROM|JOIN|UPDATE|INTO)\s+((?:\[[^\]]+\]|\w+)(?:\.(?:\[[^\]]+\]|\w+))*)(?:\s+(?:AS\s+)?(\w+))?", RegexOptions.IgnoreCase)]
    private static partial Regex TableReference();

    /// <summary>The suggestions for the cursor at <paramref name="offset"/> in <paramref name="text"/>.</summary>
    public static SqlCompletionResult Suggest(string text, int offset, SqlCompletionSchema schema)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(schema);
        offset = Math.Clamp(offset, 0, text.Length);
        string before = text[..offset];
        if (IsInsideLiteralOrComment(before))
        {
            return SqlCompletionResult.None;
        }

        int start = IdentifierStart(before, offset);
        string prefix = before[start..];
        Dictionary<string, string> tables = TablesInScope(text);

        if (start > 0 && before[start - 1] == '.')
        {
            int qualifierStart = IdentifierStart(before, start - 1);
            string qualifier = Unbracket(before[qualifierStart..(start - 1)]);
            if (qualifier.Length == 0)
            {
                return SqlCompletionResult.None;
            }

            string table = tables.TryGetValue(qualifier, out string? named) ? named : qualifier;
            return Result(prefix, schema.ColumnsOf(table).Select(column => (column, SqlCompletionKind.Column)));
        }

        string previous = PreviousWord(before, start);
        if (TableKeywords.Contains(previous))
        {
            return Result(prefix, schema.Objects.Select(table => (table, SqlCompletionKind.Table)));
        }

        var candidates = new List<(string Text, SqlCompletionKind Kind)>();
        foreach (string table in tables.Values.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            candidates.AddRange(schema.ColumnsOf(table).Select(column => (column, SqlCompletionKind.Column)));
        }

        candidates.AddRange(tables.Where(pair => !pair.Key.Equals(pair.Value, StringComparison.OrdinalIgnoreCase))
            .Select(pair => (pair.Key, SqlCompletionKind.Alias)));
        candidates.AddRange(schema.Objects.Select(table => (table, SqlCompletionKind.Table)));
        candidates.AddRange(Keywords.Select(keyword => (keyword, SqlCompletionKind.Keyword)));
        candidates.AddRange(Functions.Select(function => (function, SqlCompletionKind.Function)));
        return Result(prefix, candidates);
    }

    private static SqlCompletionResult Result(string prefix, IEnumerable<(string Text, SqlCompletionKind Kind)> candidates)
    {
        var items = new List<SqlCompletionItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string text, SqlCompletionKind kind) in candidates)
        {
            if (items.Count >= MaxItems)
            {
                break;
            }

            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !seen.Add(text))
            {
                continue;
            }

            // A keyword or function typed in lower case is completed in lower case, as the user is typing that way.
            bool lower = prefix.Length > 0 && prefix == prefix.ToLowerInvariant() && kind is SqlCompletionKind.Keyword or SqlCompletionKind.Function;
            items.Add(new SqlCompletionItem(lower ? text.ToLowerInvariant() : text, kind));
        }

        return new SqlCompletionResult(prefix, items);
    }

    /// <summary>The tables the script names, by the name and by each alias they are given.</summary>
    private static Dictionary<string, string> TablesInScope(string text)
    {
        var tables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (GroupCollection groups in TableReference().Matches(text).Select(match => match.Groups))
        {
            string table = LastSegment(groups[1].Value);
            tables[table] = table;
            if (groups[2].Success && !NotAliases.Contains(groups[2].Value))
            {
                tables[groups[2].Value] = table;
            }
        }

        return tables;
    }

    private static int IdentifierStart(string text, int end)
    {
        int start = end;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] == '_'))
        {
            start--;
        }

        return start;
    }

    private static string PreviousWord(string text, int start)
    {
        int end = start;
        while (end > 0 && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return text[IdentifierStart(text, end)..end];
    }

    private static string LastSegment(string name)
    {
        string last = name.Split('.')[^1];
        return Unbracket(last);
    }

    private static string Unbracket(string name) => name.Trim('[', ']', '"');

    /// <summary>True when the text ends inside a string literal, a quoted identifier, a line comment or a block comment.</summary>
    private static bool IsInsideLiteralOrComment(string text)
    {
        bool single = false, quoted = false, line = false, block = false, skipNext = false;
        for (int i = 0; i < text.Length; i++)
        {
            // The second character of a two-character token ("--", "/*", "*/") has been read with the first.
            if (skipNext)
            {
                skipNext = false;
                continue;
            }

            char c = text[i];
            char next = i + 1 < text.Length ? text[i + 1] : '\0';
            if (line)
            {
                line = c != '\n';
            }
            else if (block)
            {
                block = !(c == '*' && next == '/');
                skipNext = !block;
            }
            else if (single)
            {
                single = c != '\'';
            }
            else if (quoted)
            {
                quoted = c != '"';
            }
            else if (c == '-' && next == '-')
            {
                line = true;
                skipNext = true;
            }
            else if (c == '/' && next == '*')
            {
                block = true;
                skipNext = true;
            }
            else if (c == '\'')
            {
                single = true;
            }
            else if (c == '"')
            {
                quoted = true;
            }
        }

        return line || block || single || quoted;
    }
}
