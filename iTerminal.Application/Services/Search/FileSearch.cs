using System.Buffers;
using System.IO.Enumeration;
using System.Text;
using System.Text.RegularExpressions;

namespace iTerminal.Application.Services.Search;

/// <summary>What F7 searches for.</summary>
/// <param name="StartFolder">The local folder the walk starts in.</param>
/// <param name="NamePatterns">
/// File-name patterns separated by <c>;</c> or <c>,</c> — <c>*.cs;*.md</c>. A pattern without a
/// wildcard matches anywhere in the name (<c>report</c> finds <c>2024-report-final.pdf</c>), which is
/// what someone typing a word means. Empty matches every name.
/// </param>
/// <param name="ContainingText">Text the file must contain, case-insensitively; empty to match on names only.</param>
/// <param name="IncludeSubfolders">Whether the walk descends below <paramref name="StartFolder"/>.</param>
/// <param name="MinBytes">Only files at least this long; null for any size. Setting it, or <paramref name="ModifiedBefore"/>, makes the search find files only.</param>
/// <param name="ModifiedBefore">Only files last changed at or before this local time; null for any date.</param>
/// <param name="ContainingIsRegex">Whether <paramref name="ContainingText"/> is a regular expression, matched line by line, ignoring case.</param>
/// <param name="NameIsRegex">Whether <paramref name="NamePatterns"/> is one regular expression matched against the file name, ignoring case; empty still matches every name.</param>
public sealed record FileSearchQuery(
    string StartFolder,
    string NamePatterns,
    string ContainingText = "",
    bool IncludeSubfolders = true,
    long? MinBytes = null,
    DateTime? ModifiedBefore = null,
    bool ContainingIsRegex = false,
    bool NameIsRegex = false)
{
    public bool SearchesContent => ContainingText.Length > 0;

    /// <summary>Whether the size or the age narrows the search (the large and old file finders).</summary>
    public bool FiltersBySizeOrAge => MinBytes is not null || ModifiedBefore is not null;

    /// <summary>The patterns as the matcher uses them: wildcard-free words wrapped in <c>*…*</c>.</summary>
    internal IReadOnlyList<string> Expressions => FileSearch.ParsePatterns(NamePatterns);
}

/// <summary>One file (or folder) the search found.</summary>
/// <param name="LineNumber">For a content search, the 1-based line of the first match; 0 otherwise.</param>
/// <param name="LineText">That line, trimmed and shortened — what the result row shows as the reason it matched.</param>
public sealed record FileSearchHit(
    string Path,
    bool IsFolder,
    long Size,
    DateTime Modified,
    int LineNumber = 0,
    string LineText = "");

/// <summary>A snapshot of a running search, for the status line.</summary>
public sealed record FileSearchProgress(int FoldersScanned, int FilesScanned, int Hits, string CurrentFolder);

/// <summary>
/// The walk behind F7: local folders, by name and optionally by content.
///
/// <para>The tree is walked with <see cref="FileSystemEnumerable{TResult}"/> rather than
/// <c>Directory.EnumerateFiles</c> for two things the convenience API cannot do: skip a folder
/// that is a reparse point (a junction back up the tree would otherwise make the walk endless, and
/// Windows ships several under the user profile) while still looking at reparse-point <i>files</i>
/// (every OneDrive placeholder is one), and stay inside version-control internals' doors —
/// <c>.git</c> holds thousands of objects whose names nobody searches for.</para>
///
/// <para>Content is matched line by line from a stream, never by reading the file whole, and a file
/// with a NUL byte in its first block is treated as binary and skipped: searching an executable
/// for a word finds nothing a person wants and costs the most time.</para>
/// </summary>
public static class FileSearch
{
    /// <summary>Files larger than this are matched by name only.</summary>
    public const long MaxContentSearchBytes = 64L * 1024 * 1024;

    /// <summary>The search stops adding hits past this many; the status line says so.</summary>
    public const int MaxHits = 10_000;

    private const int SnippetLength = 160;

    private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", ".hg",
    };

    /// <summary>
    /// Runs <paramref name="query"/>, handing each hit to <paramref name="onHit"/> as it is found and
    /// a progress snapshot to <paramref name="onProgress"/> at least once per folder. Synchronous and
    /// CPU/disk-bound: run it on a background task. Returns the final progress.
    /// </summary>
    public static FileSearchProgress Run(
        FileSearchQuery query,
        Action<FileSearchHit> onHit,
        Action<FileSearchProgress>? onProgress,
        CancellationToken cancellationToken)
    {
        var matchesName = NameMatcher(query);
        var lineMatcher = LineMatcher.For(query.ContainingText, query.ContainingIsRegex);
        var folders = 0;
        var files = 0;
        var hits = 0;
        var currentFolder = query.StartFolder;

        if (!Directory.Exists(query.StartFolder))
        {
            throw new DirectoryNotFoundException($"No such folder: {query.StartFolder}");
        }

        var pending = new Stack<string>();
        pending.Push(query.StartFolder);
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = false,
            AttributesToSkip = FileAttributes.System,
            ReturnSpecialDirectories = false,
        };

        while (pending.Count > 0 && hits < MaxHits)
        {
            cancellationToken.ThrowIfCancellationRequested();
            currentFolder = pending.Pop();
            folders++;
            onProgress?.Invoke(new FileSearchProgress(folders, files, hits, currentFolder));

            List<(string Path, bool IsFolder, long Size, DateTime Modified, bool IsLink)> children;
            try
            {
                children = [.. new FileSystemEnumerable<(string, bool, long, DateTime, bool)>(
                    currentFolder,
                    (ref FileSystemEntry entry) => (
                        entry.ToFullPath(),
                        entry.IsDirectory,
                        entry.IsDirectory ? 0 : entry.Length,
                        entry.LastWriteTimeUtc.LocalDateTime,
                        (entry.Attributes & FileAttributes.ReparsePoint) != 0),
                    options)];
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            // Sub-folders are pushed in reverse so they are walked in name order.
            var subFolders = new List<string>();
            foreach (var child in children.OrderBy(c => c.Path, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var name = Path.GetFileName(child.Path);

                if (child.IsFolder)
                {
                    if (query.IncludeSubfolders && !child.IsLink && !SkippedFolders.Contains(name))
                    {
                        subFolders.Add(child.Path);
                    }

                    // A folder can only match a name search: it has no content to contain the text.
                    if (!query.SearchesContent && !query.FiltersBySizeOrAge && matchesName(name))
                    {
                        onHit(new FileSearchHit(child.Path, true, 0, child.Modified));
                        hits++;
                    }

                    continue;
                }

                files++;
                if (!matchesName(name) || !MeetsSizeAndAge(query, child.Size, child.Modified))
                {
                    continue;
                }

                if (!query.SearchesContent)
                {
                    onHit(new FileSearchHit(child.Path, false, child.Size, child.Modified));
                    hits++;
                }
                else if (child.Size <= MaxContentSearchBytes
                         && FindInFile(child.Path, lineMatcher, cancellationToken) is { } match)
                {
                    onHit(new FileSearchHit(child.Path, false, child.Size, child.Modified, match.LineNumber, match.LineText));
                    hits++;
                }

                if (hits >= MaxHits)
                {
                    break;
                }
            }

            for (var i = subFolders.Count - 1; i >= 0; i--)
            {
                pending.Push(subFolders[i]);
            }
        }

        var final = new FileSearchProgress(folders, files, hits, currentFolder);
        onProgress?.Invoke(final);
        return final;
    }

    /// <summary>
    /// The test a file or folder name must pass: the wildcard patterns, or one regular expression. A match that takes longer
    /// than a second is treated as no match. Throws <see cref="ArgumentException"/> for an expression that does not parse.
    /// </summary>
    private static Func<string, bool> NameMatcher(FileSearchQuery query)
    {
        if (!query.NameIsRegex)
        {
            IReadOnlyList<string> expressions = query.Expressions;
            return name => MatchesName(name, expressions);
        }

        if (query.NamePatterns.Length == 0)
        {
            return _ => true;
        }

        LineMatcher regex = LineMatcher.For(query.NamePatterns, isRegex: true);
        return name => regex.IndexOf(name) >= 0;
    }

    /// <summary>Whether a file is big enough and old enough for the query; with neither set, every file is.</summary>
    internal static bool MeetsSizeAndAge(FileSearchQuery query, long size, DateTime modified) =>
        (query.MinBytes is not { } minBytes || size >= minBytes)
        && (query.ModifiedBefore is not { } before || modified <= before);

    /// <summary>
    /// <c>*.cs;*.md</c> split into the expressions <see cref="MatchesName"/> takes: separated by
    /// <c>;</c> or <c>,</c>, a word without wildcards wrapped in <c>*…*</c>, nothing at all meaning
    /// every name. Shared by F7 and by marking rows in a panel, so the two read a pattern alike.
    /// </summary>
    public static IReadOnlyList<string> ParsePatterns(string? patterns)
    {
        var expressions = (patterns ?? string.Empty)
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.IndexOfAny(['*', '?']) >= 0 ? p : $"*{p}*")
            .ToArray();
        return expressions.Length == 0 ? ["*"] : expressions;
    }

    public static bool MatchesName(string name, IReadOnlyList<string> expressions)
    {
        return expressions.Any(expression => FileSystemName.MatchesSimpleExpression(expression, name, ignoreCase: true));
    }

    /// <summary>
    /// The first line of <paramref name="path"/> containing <paramref name="text"/>, or null — also
    /// for a binary file and for one that cannot be opened (in use, gone since it was listed).
    /// UTF-8 unless a byte-order mark says otherwise; Latin-1 bytes that are not valid UTF-8 still
    /// match on their ASCII part, which is what a search term almost always is.
    /// </summary>
    internal static (int LineNumber, string LineText)? FindInFile(string path, string text, CancellationToken cancellationToken) =>
        FindInFile(path, LineMatcher.For(text, isRegex: false), cancellationToken);

    internal static (int LineNumber, string LineText)? FindInFile(string path, LineMatcher matcher, CancellationToken cancellationToken)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 64 * 1024, FileOptions.SequentialScan);
            if (LooksBinary(stream))
            {
                return null;
            }

            stream.Position = 0;
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return FindLine(reader, matcher, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Intentionally empty: there is nothing to do for this case.
        }

        return null;
    }

    /// <summary>
    /// The first line of <paramref name="reader"/> containing <paramref name="text"/>, as <see cref="FindInFile"/> reports it.
    /// The text is read in chunks and each line is searched as a span, so a line is only turned into a string when it matches.
    /// Lines end the way <see cref="StreamReader.ReadLine"/> ends them: a line feed, a carriage return, or both. A line that
    /// straddles two chunks is joined in a builder first.
    /// </summary>
    private static (int LineNumber, string LineText)? FindLine(StreamReader reader, LineMatcher matcher, CancellationToken cancellationToken)
    {
        char[] buffer = ArrayPool<char>.Shared.Rent(64 * 1024);
        var partial = new StringBuilder();
        try
        {
            int lineNumber = 0;
            bool skipLineFeed = false;
            int read;
            while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ReadOnlySpan<char> chunk = buffer.AsSpan(0, read);
                if (skipLineFeed && chunk[0] == '\n')
                {
                    chunk = chunk[1..];
                }

                skipLineFeed = false;
                while (true)
                {
                    int end = chunk.IndexOfAny('\r', '\n');
                    if (end < 0)
                    {
                        partial.Append(chunk);
                        break;
                    }

                    ReadOnlySpan<char> segment = chunk[..end];
                    char terminator = chunk[end];
                    chunk = chunk[(end + 1)..];
                    if (terminator == '\r')
                    {
                        if (chunk.Length > 0 && chunk[0] == '\n')
                        {
                            chunk = chunk[1..];
                        }
                        else if (chunk.Length == 0)
                        {
                            skipLineFeed = true;
                        }
                    }

                    lineNumber++;
                    if (partial.Length > 0)
                    {
                        partial.Append(segment);
                        if (MatchLine(partial.ToString(), matcher, lineNumber) is { } joined)
                        {
                            return joined;
                        }

                        partial.Clear();
                    }
                    else if (matcher.IndexOf(segment) is var index and >= 0)
                    {
                        return (lineNumber, Snippet(segment.ToString(), index));
                    }
                }
            }

            if (partial.Length > 0)
            {
                lineNumber++;
                return MatchLine(partial.ToString(), matcher, lineNumber);
            }
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }

        return null;
    }

    private static (int LineNumber, string LineText)? MatchLine(string line, LineMatcher matcher, int lineNumber) =>
        matcher.IndexOf(line.AsSpan()) is var index and >= 0
            ? (lineNumber, Snippet(line, index))
            : null;

    /// <summary>
    /// What a content search looks for in one line: the text, ignoring case, or a regular expression. A regular expression
    /// is matched one line at a time, so a pattern cannot span a line end; a match that takes longer than a second is
    /// treated as no match, so one pattern cannot stall the walk.
    /// </summary>
    internal sealed class LineMatcher
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);
        private readonly string _text;
        private readonly Regex? _regex;

        private LineMatcher(string text, Regex? regex)
        {
            _text = text;
            _regex = regex;
        }

        /// <summary>The matcher for <paramref name="text"/>; throws <see cref="ArgumentException"/> for a regular expression that does not parse.</summary>
        public static LineMatcher For(string text, bool isRegex) =>
            new(text, isRegex ? new Regex(text, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout) : null);

        /// <summary>The index of the first match in the line, or -1.</summary>
        public int IndexOf(ReadOnlySpan<char> line)
        {
            if (_regex is null)
            {
                return line.IndexOf(_text.AsSpan(), StringComparison.OrdinalIgnoreCase);
            }

            try
            {
                var matches = _regex.EnumerateMatches(line);
                return matches.MoveNext() ? matches.Current.Index : -1;
            }
            catch (RegexMatchTimeoutException)
            {
                return -1;
            }
        }
    }

    private static bool LooksBinary(Stream stream)
    {
        Span<byte> head = stackalloc byte[8000];
        var read = stream.Read(head);
        var bytes = head[..read];

        // UTF-16 text is full of NULs and is still text; its byte-order mark says so.
        if (bytes.Length >= 2 && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF)))
        {
            return false;
        }

        return bytes.IndexOf((byte)0) >= 0;
    }

    /// <summary>The matching line trimmed, and when long, the part around the match.</summary>
    private static string Snippet(string line, int index)
    {
        var trimmed = line.Trim();
        if (trimmed.Length <= SnippetLength)
        {
            return trimmed;
        }

        var offset = line.Length - line.TrimStart().Length;
        var start = Math.Clamp(index - offset - SnippetLength / 3, 0, trimmed.Length - SnippetLength);
        return (start > 0 ? "…" : string.Empty) + trimmed.Substring(start, SnippetLength) + "…";
    }
}
