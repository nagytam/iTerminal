using iConsole.Data;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Model;

/// <summary>
/// Tab completion for the terminal bar's command line. The bar has no shell to ask, so it completes from what the machine
/// has: the lines the bar handles itself and the programs on PATH for the first word, and the files and folders of the
/// focused local panel for any other word. The functions here are pure, apart from the disk reads that name them; the
/// panel runs them off the UI thread.
/// </summary>
public static class TerminalCompletion
{
    /// <summary>The lines the bar handles itself, offered as command names.</summary>
    public static readonly IReadOnlyList<string> BuiltinNames = ["cd", "sandbox", "shell"];

    /// <summary>Names compare case-insensitively on Windows, as the file system does, and ordinally elsewhere.</summary>
    public static StringComparison Comparison =>
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static StringComparer NameComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    /// Where the word at the end of <paramref name="line"/> starts, and whether it is the first word. A blank outside
    /// double quotes ends a word, so a quoted name with spaces in it is one word.
    /// </summary>
    public static (int Start, bool IsFirstWord) CurrentWord(string line)
    {
        var start = 0;
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (!inQuotes && char.IsWhiteSpace(c))
            {
                start = i + 1;
            }
        }

        return (start, line[..start].Trim().Length == 0);
    }

    /// <summary>The word as the name or path it spells, without an opening quote the user may have typed.</summary>
    public static string Unquote(string word) => word.StartsWith('"') ? word[1..] : word;

    /// <summary>True when the word has a folder separator in it, so it names a path rather than a program.</summary>
    public static bool IsPathWord(string word) =>
        word.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) >= 0;

    /// <summary>True for a match that is a folder: a folder is offered with its separator on the end.</summary>
    public static bool IsFolderMatch(string match) =>
        match.EndsWith(Path.DirectorySeparatorChar) || match.EndsWith(Path.AltDirectorySeparatorChar);

    /// <summary>
    /// The names a first word can complete to: the built-in lines and the programs in <paramref name="directories"/>
    /// whose names start with <paramref name="prefix"/>. On Windows a program is offered without its extension, as it is
    /// typed; elsewhere it must have an execute bit. A directory that cannot be read is skipped.
    /// </summary>
    public static List<string> CommandNames(string prefix, IEnumerable<string> directories)
    {
        var names = new HashSet<string>(NameComparer);
        foreach (var builtin in BuiltinNames)
        {
            if (builtin.StartsWith(prefix, Comparison))
            {
                names.Add(builtin);
            }
        }

        var extensions = WindowsExecutableExtensions();
        var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = false, ReturnSpecialDirectories = false };
        foreach (var directory in directories)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                continue;
            }

            try
            {
                foreach (var path in Directory.EnumerateFiles(directory, "*", options))
                {
                    var name = ExecutableName(path, extensions);
                    if (name is not null && name.StartsWith(prefix, Comparison))
                    {
                        names.Add(name);
                    }
                }
            }
            catch (IOException)
            {
                // A PATH entry that vanished or cannot be read offers nothing.
            }
            catch (UnauthorizedAccessException)
            {
                // Likewise.
            }
        }

        return names.OrderBy(name => name, NameComparer).ToList();
    }

    /// <summary>
    /// The words a path completes to for <paramref name="word"/>, relative to <paramref name="folder"/> as typed (an
    /// absolute word stays absolute). Folders end in a separator. Listing goes through <paramref name="lister"/>, which
    /// may block, so this is called off the UI thread.
    /// </summary>
    public static List<string> PathMatches(string word, string folder, IDirectoryLister lister)
    {
        var root = folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar;
        var rooted = Path.IsPathRooted(word);
        var typed = rooted ? word : root + word;

        var model = new DirectoryCompletionModel(lister, DirectoryCompletionMode.FilesAndFolders);
        model.UpdateMatchingValues(typed);

        var matches = new List<string>();
        foreach (var match in model.MatchingValues)
        {
            var relative = !rooted && match.StartsWith(root, Comparison) ? match[root.Length..] : match;
            if (relative.Length > 0 && !matches.Contains(relative, NameComparer))
            {
                matches.Add(relative);
            }
        }

        return matches;
    }

    /// <summary>The longest start that every value shares, compared as <see cref="Comparison"/> compares names.</summary>
    public static string CommonPrefix(IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return string.Empty;
        }

        var prefix = values[0];
        foreach (var value in values.Skip(1))
        {
            var length = 0;
            while (length < prefix.Length && length < value.Length && SameChar(prefix[length], value[length]))
            {
                length++;
            }

            prefix = prefix[..length];
        }

        return prefix;
    }

    /// <summary>The folders the PATH variable lists, in search order.</summary>
    public static IEnumerable<string> PathDirectories() =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

    private static bool SameChar(char a, char b) =>
        OperatingSystem.IsWindows() ? char.ToUpperInvariant(a) == char.ToUpperInvariant(b) : a == b;

    private static HashSet<string> WindowsExecutableExtensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        var extensions = (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD")
            .Split(';', StringSplitOptions.RemoveEmptyEntries);
        return new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The name a file offers as a command, or null when it is not a program.</summary>
    private static string? ExecutableName(string path, HashSet<string> windowsExtensions)
    {
        if (OperatingSystem.IsWindows())
        {
            return windowsExtensions.Contains(Path.GetExtension(path))
                ? Path.GetFileNameWithoutExtension(path)
                : null;
        }

        const UnixFileMode execute = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return (File.GetUnixFileMode(path) & execute) != 0 ? Path.GetFileName(path) : null;
    }
}
