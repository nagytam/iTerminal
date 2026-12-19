namespace iTerminal.Application.Services;

/// <summary>The <see cref="IDirectoryLister"/> for the local disk.</summary>
public sealed class DirectoryLister : IDirectoryLister
{
    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        // Hidden entries are offered (a dot-folder is a fair thing to type); system ones ($RECYCLE.BIN, System Volume Information) are not.
        AttributesToSkip = FileAttributes.System,
        ReturnSpecialDirectories = false,
    };

    private static string Attributes(FileSystemInfo entry)
    {
        if (!OperatingSystem.IsWindows())
        {
            const string letters = "rwxrwxrwx";
            var bits = (int)entry.UnixFileMode;
            return bits < 0 ? string.Empty : string.Concat(letters.Select((letter, i) => (bits & (1 << (letters.Length - 1 - i))) != 0 ? letter : '-'));
        }
        var attributes = entry.Attributes;
        return ((attributes & FileAttributes.ReadOnly) != 0 ? "R" : "-") + ((attributes & FileAttributes.Hidden) != 0 ? "H" : "-")
            + ((attributes & FileAttributes.System) != 0 ? "S" : "-") + ((attributes & FileAttributes.Archive) != 0 ? "A" : "-");
    }

    /// <inheritdoc/>
    public IReadOnlyList<DirectoryChild> List(string folder, int max)
    {
        List<DirectoryChild> children = [];
        if (string.IsNullOrWhiteSpace(folder) || max <= 0)
        {
            return children;
        }

        try
        {
            foreach (FileSystemInfo entry in new DirectoryInfo(folder).EnumerateFileSystemInfos("*", Options))
            {
                children.Add(new DirectoryChild(entry.Name, entry is DirectoryInfo, entry is FileInfo file ? file.Length : 0, entry.LastWriteTime,
                    (entry.Attributes & FileAttributes.Hidden) != 0 || entry.Name.StartsWith('.'), Attributes(entry)));
                if (children.Count >= max)
                {
                    break;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // Not there, not readable, or not a path: nothing to offer.
        }

        return children;
    }
}
