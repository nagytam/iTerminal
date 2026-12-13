namespace iTerminal.Presentation.Xaml.Models;

/// <summary>Copy or move: what goes, the folder it goes to (the other panel's, changeable), and whether an item there may be replaced.</summary>
public sealed class TransferModel(string verb, string name, string target, IReadOnlyList<string>? names = null) : ObservableModel
{
    private readonly IReadOnlyList<string> _names = names ?? [name];

    private string _target = target;
    private bool _overwrite;
    private string _error = string.Empty;

    /// <summary>"Copy" or "Move".</summary>
    public string Verb { get; } = verb;

    public string Name { get; } = name;

    public string Heading => $"{Verb} {Name} to:";

    public string Target
    {
        get => _target;
        set
        {
            if (Set(ref _target, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public bool Overwrite
    {
        get => _overwrite;
        set
        {
            if (Set(ref _overwrite, value))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public string Footer => $"Enter {Verb.ToLowerInvariant()}  Tab next  Space tick  Esc cancel";

    /// <summary>The target folder, made absolute; null, with the reason in <see cref="Error"/>, when the item may not go there.</summary>
    public string? Validate(string sourceFolder)
    {
        var text = _target.Trim();
        if (text.Length == 0)
        {
            Error = "Type the folder to " + Verb.ToLowerInvariant() + " to.";
            return null;
        }
        // A drive's URL (the other panel shows an archive, the memory drive) is taken as it is: the drive says whether it can be written.
        if (text.Contains("://", StringComparison.Ordinal))
        {
            if (string.Equals(text.TrimEnd('/'), sourceFolder.TrimEnd('/'), StringComparison.Ordinal))
            {
                Error = _names.Count == 1 ? $"{Name} is already in that folder." : "They are already in that folder.";
                return null;
            }
            return text;
        }
        string folder;
        try
        {
            folder = sourceFolder.Contains("://", StringComparison.Ordinal) ? Path.GetFullPath(text) : Path.GetFullPath(text, sourceFolder);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Error = "That is not a folder path.";
            return null;
        }
        if (!Directory.Exists(folder))
        {
            Error = $"There is no folder {folder}.";
            return null;
        }
        if (string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(Path.GetFullPath(sourceFolder)), StringComparison.Ordinal))
        {
            Error = _names.Count == 1 ? $"{Name} is already in that folder." : "They are already in that folder.";
            return null;
        }
        // With several rows, the ones already there are skipped; one alone is refused, so it is not silently left behind.
        var existing = _names.Where(each => File.Exists(Path.Combine(folder, each)) || Directory.Exists(Path.Combine(folder, each))).ToList();
        if (!_overwrite && existing.Count == _names.Count)
        {
            Error = _names.Count == 1 ? $"{Name} already exists there. Tick Overwrite to replace it." : "They all exist there already. Tick Overwrite to replace them.";
            return null;
        }
        return folder;
    }
}

/// <summary>F7: the name of the new folder.</summary>
public sealed class NewFolderModel(string parent, bool isFile = false) : ObservableModel
{
    private string _name = string.Empty;
    private string _error = string.Empty;

    public string Heading => $"In {parent}";

    /// <summary>True for Shift+F4's new file, false for F7's new folder; the messages say which.</summary>
    public bool IsFile => isFile;

    private string Kind => isFile ? "file" : "folder";

    public string FolderName
    {
        get => _name;
        set
        {
            if (Set(ref _name, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter create  Esc cancel";

    /// <summary>The name, trimmed; null, with the reason in <see cref="Error"/>, when it cannot be a new folder here.</summary>
    public string? Validate()
    {
        var name = _name.Trim();
        if (name.Length == 0)
        {
            Error = $"Type a name for the {Kind}.";
            return null;
        }
        if (name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains('/') || name.Contains('\\'))
        {
            Error = $"\"{name}\" cannot be a {Kind} name.";
            return null;
        }
        var path = Path.Combine(parent, name);
        if (Directory.Exists(path) || File.Exists(path))
        {
            Error = $"{name} already exists.";
            return null;
        }
        return name;
    }
}

/// <summary>F8: what is deleted, whether it goes to the recycle bin, and for a folder whether everything in it goes too.</summary>
public sealed class DeleteModel : ObservableModel
{
    private readonly string _path;
    private bool _recycle;
    private bool _recursive;
    private string _error = string.Empty;

    private readonly IReadOnlyList<(string Name, bool IsFolder)> _rows;
    private readonly string _folder;

    public DeleteModel(string path, bool isFolder, bool canRecycle)
        : this(System.IO.Path.GetDirectoryName(path) ?? path, [(System.IO.Path.GetFileName(path), isFolder)], canRecycle)
    {
        _path = path;
    }

    /// <summary>Several rows of <paramref name="folder"/> at once.</summary>
    public DeleteModel(string folder, IReadOnlyList<(string Name, bool IsFolder)> rows, bool canRecycle)
    {
        _folder = folder;
        _rows = rows;
        _path = rows.Count == 1 ? System.IO.Path.Combine(folder, rows[0].Name) : $"{rows.Count} items: {string.Join(", ", rows.Select(row => row.Name))}";
        IsFolder = rows.Any(row => row.IsFolder);
        CanRecycle = canRecycle;
        _recycle = canRecycle;
        _recursive = IsFolder;
    }

    public string Heading
    {
        get
        {
            if (_rows.Count > 1)
            {
                return $"Delete {_rows.Count} items";
            }
            return IsFolder ? "Delete folder" : "Delete file";
        }
    }

    public string Path => _path;

    public bool IsFolder { get; }

    /// <summary>A recycle bin is there to take it; where not, the box says so and the delete is for good.</summary>
    public bool CanRecycle { get; }

    public string RecycleLabel
    {
        get
        {
            if (!CanRecycle)
            {
                return "Move to Recycle bin — not available here, deleted for good";
            }
            return OperatingSystem.IsLinux() ? "Move to Trash" : "Move to Recycle bin";
        }
    }

    public bool MoveToRecycleBin
    {
        get => _recycle;
        set => Set(ref _recycle, value && CanRecycle);
    }

    public bool Recursive
    {
        get => _recursive;
        set
        {
            if (Set(ref _recursive, value && IsFolder))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter delete  Tab next  Space tick  Esc cancel";

    /// <summary>False, with the reason in <see cref="Error"/>, for a folder with something in it when Recursive is not ticked.</summary>
    public bool Validate()
    {
        if (IsFolder && !_recursive && _rows.Any(row => row.IsFolder && Directory.Exists(System.IO.Path.Combine(_folder, row.Name))
            && Directory.EnumerateFileSystemEntries(System.IO.Path.Combine(_folder, row.Name)).Any()))
        {
            Error = _rows.Count == 1
                ? "The folder is not empty. Tick Recursively delete folder to delete it with everything in it."
                : "A folder is not empty. Tick Recursively delete folder to delete it with everything in it.";
            return false;
        }
        return true;
    }
}

/// <summary>Shift+F6: the row's new name in the same folder, and whether an item of that name may be replaced.</summary>
public sealed class RenameModel(string folder, string name, bool isFolder = false) : ObservableModel
{
    /// <summary>
    /// What the box selects as it opens: a file's name up to its last dot, so typing replaces <c>report</c> in <c>report.docx</c> and keeps
    /// the extension; a folder, and a name that is only an extension (<c>.gitignore</c>), whole.
    /// </summary>
    public (int Start, int Length) InitialSelection
    {
        get
        {
            var dot = _original.LastIndexOf('.');
            return !isFolder && dot > 0 ? (0, dot) : (0, _original.Length);
        }
    }

    private readonly string _original = name;
    private string _newName = name;
    private bool _overwrite;
    private string _error = string.Empty;

    public string Heading => $"Rename {_original} to:";

    public string NewName
    {
        get => _newName;
        set
        {
            if (Set(ref _newName, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public bool Overwrite
    {
        get => _overwrite;
        set
        {
            if (Set(ref _overwrite, value))
            {
                Error = string.Empty;
            }
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter rename  Tab next  Space tick  Esc cancel";

    /// <summary>The new name, trimmed; null, with the reason in <see cref="Error"/>, when the row cannot take it.</summary>
    public string? Validate()
    {
        var text = _newName.Trim();
        if (text.Length == 0 || text is "." or ".." || text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || text.Contains('/') || text.Contains('\\'))
        {
            Error = text.Length == 0 ? "Type the new name." : $"\"{text}\" cannot be a name.";
            return null;
        }
        if (string.Equals(text, _original, StringComparison.Ordinal))
        {
            Error = "That is already its name.";
            return null;
        }
        var path = Path.Combine(folder, text);
        if (!_overwrite && (File.Exists(path) || Directory.Exists(path)))
        {
            Error = $"{text} already exists. Tick Overwrite to replace it.";
            return null;
        }
        return text;
    }
}

/// <summary>Num+ and Num-: a name pattern (<c>*.jpg;*.png</c>, or a bare word for names containing it), and whether folders count.</summary>
public sealed class MarkPatternModel(bool marking, string pattern) : ObservableModel
{
    private string _pattern = pattern;
    private bool _folders;
    private string _error = string.Empty;

    public bool Marking { get; } = marking;

    public string Heading => Marking ? "Mark the rows whose name matches:" : "Unmark the rows whose name matches:";

    public string Pattern
    {
        get => _pattern;
        set
        {
            if (Set(ref _pattern, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public bool IncludeFolders
    {
        get => _folders;
        set => Set(ref _folders, value);
    }

    public string Error
    {
        get => _error;
        set => Set(ref _error, value);
    }

    public string Footer => Marking ? "Enter mark  Tab next  Space tick  Esc cancel" : "Enter unmark  Tab next  Space tick  Esc cancel";

    /// <summary>Whether <paramref name="entry"/> is one the pattern takes.</summary>
    public bool Matches(FileEntry entry)
    {
        if (entry.IsFolder && !_folders)
        {
            return false;
        }
        foreach (var part in _pattern.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var matches = part.IndexOfAny(['*', '?']) >= 0
                ? System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(part, entry.Name, ignoreCase: true)
                : entry.Name.Contains(part, StringComparison.OrdinalIgnoreCase);
            if (matches)
            {
                return true;
            }
        }
        return false;
    }
}

/// <summary>
/// Ctrl+L: a link to the file or folder under the cursor. Symbolic by default, a hard link when ticked (files only, so the box is
/// disabled for a folder), relative when ticked. The link is offered in the other panel's folder under the same name, the way F5 offers
/// its copy, or beside the target as "name - link.ext" when both panels show the same folder.
/// </summary>
public sealed class CreateLinkModel : ObservableModel
{
    private string _link;
    private bool _hard;
    private bool _relative;
    private string _error = string.Empty;

    public CreateLinkModel(string targetPath, bool targetIsFolder, string? otherFolder)
    {
        TargetPath = targetPath;
        TargetIsFolder = targetIsFolder;
        _link = DefaultLinkPath(targetPath, otherFolder);
    }

    /// <summary>The existing file or folder the link leads to.</summary>
    public string TargetPath { get; }

    public bool TargetIsFolder { get; }

    /// <summary>Whether a hard link can be asked for: only for a file.</summary>
    public bool CanHardLink => !TargetIsFolder;

    public string TargetLine => $"to   {TargetPath}";

    public string LinkPath
    {
        get => _link;
        set
        {
            if (Set(ref _link, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public bool IsHardLink
    {
        get => _hard;
        set => Set(ref _hard, value && CanHardLink);
    }

    public bool IsRelative
    {
        get => _relative;
        set => Set(ref _relative, value);
    }

    public string Error
    {
        get => _error;
        set => Set(ref _error, value ?? string.Empty);
    }

    public static string Footer => "Enter create  Tab next  Space tick  Esc cancel";

    /// <summary>The link's full path; null, with the reason in <see cref="Error"/>, when no link can be made there.</summary>
    public string? Validate()
    {
        var link = _link.Trim();
        if (link.Length == 0)
        {
            Error = "Type where the link goes.";
            return null;
        }
        if (!Path.IsPathRooted(link))
        {
            link = Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(TargetPath)) ?? string.Empty, link);
        }
        if (File.Exists(link) || Directory.Exists(link) || new FileInfo(link).LinkTarget is not null)
        {
            Error = $"{Path.GetFileName(link)} already exists.";
            return null;
        }
        if (!Directory.Exists(Path.GetDirectoryName(link)))
        {
            Error = $"The folder {Path.GetDirectoryName(link)} does not exist.";
            return null;
        }
        return link;
    }

    /// <summary>
    /// Where a link to <paramref name="targetPath"/> is offered: under the same name in <paramref name="otherFolder"/> when that is
    /// another folder, otherwise beside the target as "name - link.ext", since the same name in the same folder is the target itself.
    /// </summary>
    public static string DefaultLinkPath(string targetPath, string? otherFolder)
    {
        var target = Path.TrimEndingDirectorySeparator(targetPath);
        var folder = Path.GetDirectoryName(target) ?? string.Empty;
        var name = Path.GetFileName(target);
        if (!string.IsNullOrEmpty(otherFolder))
        {
            var other = Path.TrimEndingDirectorySeparator(otherFolder);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!string.Equals(other, folder, comparison))
            {
                return Path.Combine(other, name);
            }
        }
        return Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} - link{Path.GetExtension(name)}");
    }
}
