using System.Text.RegularExpressions;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>One batch of a script: its SQL, the line it starts on, and how many times it runs (<c>GO 5</c> runs it five times).</summary>
public sealed record SqlBatch(int StartLine, string Text, int Repeat = 1);

/// <summary>
/// Splits a script into batches at the <c>GO</c> lines, as SSMS and sqlcmd do. A <c>GO</c> is a line of its own (optionally with a
/// repeat count and a trailing comment). A <c>GO</c> inside a string literal, a bracketed or quoted name, or a comment is text.
/// Batches that hold only whitespace are dropped.
/// </summary>
public static partial class SqlBatchSplitter
{
    [GeneratedRegex(@"^\s*GO(?:\s+(\d+))?\s*(?:--.*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoLine();

    public static IReadOnlyList<SqlBatch> Split(string script)
    {
        var batches = new List<SqlBatch>();
        var state = new ScanState();
        var current = new List<string>();
        int batchStart = 1;
        int lineNumber = 0;

        foreach (string line in script.Replace("\r\n", "\n").Split('\n'))
        {
            lineNumber++;
            if (!state.InsideToken && GoLine().Match(line) is { Success: true } go)
            {
                AddBatch(batches, batchStart, current, go.Groups[1].Success ? int.Parse(go.Groups[1].Value) : 1);
                current.Clear();
                batchStart = lineNumber + 1;
                continue;
            }

            if (current.Count == 0)
            {
                batchStart = lineNumber;
            }
            current.Add(line);
            state.Scan(line);
        }

        AddBatch(batches, batchStart, current, 1);
        return batches;
    }

    private static void AddBatch(List<SqlBatch> batches, int startLine, List<string> lines, int repeat)
    {
        if (lines.Count == 0) return;
        string text = string.Join('\n', lines);
        if (string.IsNullOrWhiteSpace(text)) return;
        batches.Add(new SqlBatch(startLine, text, Math.Max(1, repeat)));
    }

    /// <summary>What the scan of the text so far is inside of: a block comment, a string, a bracketed or a quoted name.</summary>
    private sealed class ScanState
    {
        private bool _blockComment;
        private char _quote;

        /// <summary>True while the scan is inside a comment, a literal or a quoted name, so a line may not end a batch.</summary>
        public bool InsideToken => _blockComment || _quote != '\0';

        /// <summary>Reads one line: quotes, brackets, and both kinds of comment, carrying the state over to the next line.</summary>
        public void Scan(string line)
        {
            int i = 0;
            while (i < line.Length)
            {
                char c = line[i];
                char next = i + 1 < line.Length ? line[i + 1] : '\0';
                if (_blockComment)
                {
                    i += ScanInBlockComment(c, next);
                }
                else if (_quote != '\0')
                {
                    i += ScanInQuote(line, i);
                }
                else if (c == '-' && next == '-')
                {
                    // A line comment runs to the end of the line.
                    return;
                }
                else
                {
                    i += ScanCode(c, next);
                }
            }
        }

        /// <summary>Returns how many characters were used: a block comment's end takes two.</summary>
        private int ScanInBlockComment(char c, char next)
        {
            if (c != '*' || next != '/') return 1;
            _blockComment = false;
            return 2;
        }

        /// <summary>A doubled quote inside a literal is an escaped quote, not the end of it.</summary>
        private int ScanInQuote(string line, int i)
        {
            char c = line[i];
            if (c != _quote) return 1;
            if (i + 1 < line.Length && line[i + 1] == _quote) return 2;
            _quote = '\0';
            return 1;
        }

        /// <summary>Opens a comment, a literal or a quoted name when the characters start one; returns the characters used.</summary>
        private int ScanCode(char c, char next)
        {
            if (c == '/' && next == '*')
            {
                _blockComment = true;
                return 2;
            }

            if (c is '\'' or '"')
            {
                _quote = c;
            }
            else if (c == '[')
            {
                _quote = ']';
            }

            return 1;
        }
    }
}
