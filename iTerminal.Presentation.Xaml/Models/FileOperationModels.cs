using iConsole.Localization;
using iConsole.Helper;
namespace iTerminal.Presentation.Xaml.Models;

/// <summary>Copy or move: what goes, the folder it goes to (the other panel's, changeable), and whether an item there may be replaced.</summary>
public sealed class TransferModel(string verb, string name, string target, IReadOnlyList<string>? names = null) : ObservableModel
{
    /// <summary>The folder the rows are in, for the source line; and whether the one row is a folder, for the title.</summary>
    public string SourceFolder { get; init; } = string.Empty;

    public bool IsFolderRow { get; init; }

    private bool _verify;

    /// <summary>Every file is hashed at source and copy after it is copied, and a move removes the source only when they match.</summary>
    public bool Verify
    {
        get => _verify;
        set => Set(ref _verify, value);
    }

    /// <summary>The name the one row is to have there, when the box names it other than it is now.</summary>
    public string? NewName { get; private set; }

    public string Title => _names.Count > 1
        ? string.Format(UiText.Get(Verb == "Move" ? "Transfer.TitleMoveItems" : "Transfer.TitleCopyItems", Verb + " {0} items"), _names.Count)
        : Verb == "Move"
            ? IsFolderRow ? UiText.Get("Transfer.TitleMoveFolder", "Move folder") : UiText.Get("Transfer.TitleMoveFile", "Move file")
            : IsFolderRow ? UiText.Get("Transfer.TitleCopyFolder", "Copy folder") : UiText.Get("Transfer.TitleCopyFile", "Copy file");

    public string SourceLine => UiText.Get("Label.Source", "Source") + ": " + (_names.Count > 1 ? Name + ": " + string.Join(", ", _names) : Under(SourceFolder, Name));

    public string TargetLine => UiText.Get("Label.Target", "Target") + ": " + _target;

    public string ToLabel => UiText.Get("Label.To", "To");

    // "Overwrite" alone hid that a tick replaces every existing target of the batch without asking.
    public string OverwriteLabel => UiText.Get("Field.OverwriteExisting", "Overwrite files that are already there");

    public string VerifyLabel => UiText.Get("Label.VerifyAfterCopy", "Verify after copy");

    private bool _resume;
    private string _bandwidthText = "0";

    /// <summary>A file copy stopped part way is continued, when what is there is the start of the source.</summary>
    public bool Resume
    {
        get => _resume;
        set => Set(ref _resume, value);
    }

    public string ResumeLabel => UiText.Get("Label.ResumePartialCopy", "Resume a partial copy");

    /// <summary>The bandwidth limit the box holds, in KiB a second: a whole number, or 0 (or nothing) for no limit.</summary>
    public string BandwidthText
    {
        get => _bandwidthText;
        set => Set(ref _bandwidthText, value ?? string.Empty);
    }

    public string BandwidthLabel => UiText.Get("Label.BandwidthLimit", "Bandwidth limit, KiB a second (0 for none)");

    /// <summary>The limit in KiB a second that <see cref="BandwidthText"/> holds; 0 when it holds none or is not a number.</summary>
    public long BandwidthKiB => long.TryParse(BandwidthText.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var kib) && kib > 0 ? kib : 0;

    private bool BandwidthIsValid => BandwidthText.Trim().Length == 0
        || long.TryParse(BandwidthText.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var kib) && kib >= 0;

    public string Letter => Verb == "Move" ? "M" : "y";

    /// <summary>A name under a folder or a drive's URL.</summary>
    public static string Under(string folder, string name) =>
        folder.Length == 0 ? name : folder.Contains("://", StringComparison.Ordinal) ? iTerminal.Application.Helper.UrlPath.Child(folder, name, isFolder: false) : Path.Combine(folder, name);

    private readonly IReadOnlyList<string> _names = names ?? [name];

    private string _target = target;
    private bool _overwrite;
    private string _error = string.Empty;

    /// <summary>"Copy" or "Move".</summary>
    public string Verb { get; } = verb;

    public string Name { get; } = name;


    public string Target
    {
        get => _target;
        set
        {
            if (Set(ref _target, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(TargetLine));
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


    /// <summary>The target folder, made absolute; null, with the reason in <see cref="Error"/>, when the item may not go there.</summary>
    public string? Validate(string sourceFolder)
    {
        NewName = null;
        if (!BandwidthIsValid)
        {
            Error = UiText.Get("Transfer.BandwidthNotNumber", "The bandwidth limit is a whole number of KiB a second, or 0 for none.");
            return null;
        }
        var text = _target.Trim();
        if (text.Length == 0)
        {
            Error = "Type the folder to " + Verb.ToLowerInvariant() + " to.";
            return null;
        }
        // A drive's URL (the other panel shows an archive, the memory drive) is taken as it is: the drive says whether it can be written.
        if (text.Contains("://", StringComparison.Ordinal))
        {
            // One row's box has its name on the URL: the drive is given the folder.
            if (_names.Count == 1 && text.EndsWith("/" + Name, StringComparison.Ordinal))
            {
                text = text[..^Name.Length];
            }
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
        // One row may be named anew: a path that is no folder, in a folder that is there.
        if (_names.Count == 1 && !Directory.Exists(folder) && Path.GetDirectoryName(folder) is { } parent && Directory.Exists(parent)
            && !text.EndsWith(Path.DirectorySeparatorChar) && !text.EndsWith('/'))
        {
            NewName = Path.GetFileName(folder) == Name ? null : Path.GetFileName(folder);
            folder = parent;
        }
        if (!Directory.Exists(folder))
        {
            Error = $"There is no folder {folder}.";
            return null;
        }
        if (NewName is null && string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(Path.GetFullPath(sourceFolder)), StringComparison.Ordinal))
        {
            Error = _names.Count == 1 ? $"{Name} is already in that folder." : "They are already in that folder.";
            return null;
        }
        // Items already there are not refused here: the transfer asks about each one as it runs. Overwrite
        // is the answer to all of them.
        return folder;
    }
}

/// <summary>F7: the name of the new folder.</summary>
public sealed class NewFolderModel(string parent, bool isFile = false) : ObservableModel
{
    private string _name = string.Empty;
    private string _error = string.Empty;

    public string NameLabel => UiText.Get("Label.Name", "Name");

    public string ActionText => IsFile ? UiText.Get("Dialog.CreateFile", "Create file") : UiText.Get("Dialog.CreateFolder", "Create folder");

    /// <summary>The button's letter: from the caption, not C or N, which Cancel and the name box hold.</summary>
    public string Letter => ActionText.Split(' ', StringSplitOptions.RemoveEmptyEntries).Reverse().SelectMany(word => word)
        .Where(letter => char.IsLetter(letter) && char.ToLowerInvariant(letter) is not ('c' or 'n')).Select(letter => letter.ToString()).FirstOrDefault() ?? string.Empty;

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

    /// <summary>What the box shows: a local file as a file URL; several rows by their names.</summary>
    public string Url => _rows.Count == 1 && !_path.Contains("://", StringComparison.Ordinal) ? "file://" + _path : _path;

    public string NameLabel => UiText.Get("Label.Name", "Name");

    public string RecursiveLabel => UiText.Get("Field.RecursivelyDeleteFolder", "Recursively delete folder");

    /// <summary>True when the delete is for good: there is no bin here, or the box is unticked. The button and the warning follow it.</summary>
    public bool IsPermanent => !MoveToRecycleBin;

    /// <summary>The button says what the key does: "Delete for good" where nothing can be put back.</summary>
    public string ActionText => IsPermanent ? UiText.Get("Dialog.DeleteForGood", "Delete for good") : UiText.Get("Menu.Delete", "Delete");

    /// <summary>The warning line under the boxes, shown only while the delete is for good.</summary>
    public string PermanentLine => IsPermanent ? UiText.Get("Field.CannotBeUndone", "This cannot be undone.") : string.Empty;

    public bool IsFolder { get; }

    /// <summary>A recycle bin is there to take it; where not, the box says so and the delete is for good.</summary>
    public bool CanRecycle { get; }

    public string RecycleLabel
    {
        get
        {
            if (!CanRecycle)
            {
                return iConsole.Localization.UiText.Get("Field.MoveToRecycleBinNotHere", "Move to Recycle bin — not available here, deleted for good");
            }
            return OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()
                ? iConsole.Localization.UiText.Get("Field.MoveToTrash", "Move to Trash")
                : iConsole.Localization.UiText.Get("Field.MoveToRecycleBin", "Move to Recycle bin");
        }
    }

    public bool MoveToRecycleBin
    {
        get => _recycle;
        set
        {
            if (Set(ref _recycle, value && CanRecycle))
            {
                OnPropertyChanged(nameof(IsPermanent));
                OnPropertyChanged(nameof(ActionText));
                OnPropertyChanged(nameof(PermanentLine));
            }
        }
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

    public string NameLabel => UiText.Get("Label.Name", "Name");

    // "Overwrite" alone hid that a tick replaces every existing target of the batch without asking.
    public string OverwriteLabel => UiText.Get("Field.OverwriteExisting", "Overwrite files that are already there");

    public string ActionText => UiText.Get("Menu.Rename", "Rename");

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

    public string ActionText => Marking ? iConsole.Localization.UiText.Get("Menu.Mark", "Mark") : iConsole.Localization.UiText.Get("Menu.Unmark", "Unmark");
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

    public string TargetLine => UiText.Get("Task.To", "to").PadRight(5) + TargetPath;

    public string LinkLabel => UiText.Get("Field.Link", "Link");

    public string HardLabel => UiText.Get("Field.HardLink", "Hard link (a second name for the file; same volume)");

    public string RelativeLabel => UiText.Get("Field.RelativeTarget", "Relative target (the pair can be moved together)");

    public string ActionText => UiText.Get("Button.Create", "Create");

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
        set
        {
            if (Set(ref _hard, value && CanHardLink) && _hard)
            {
                IsJunction = false;
            }
        }
    }

    private bool _junction;

    /// <summary>Whether a junction can be asked for: a folder, on Windows only.</summary>
    public bool CanJunction => TargetIsFolder && OperatingSystem.IsWindows();

    /// <summary>A Windows junction: a folder link that needs no privilege. Only offered where <see cref="CanJunction"/>.</summary>
    public bool IsJunction
    {
        get => _junction;
        set
        {
            if (Set(ref _junction, value && CanJunction) && _junction)
            {
                IsHardLink = false;
            }
        }
    }

    public string JunctionLabel => UiText.Get("Field.Junction", "Junction (Windows; a folder link that needs no privilege)");

    /// <summary>The kind of link the boxes ask for: a junction, a hard link, or a symbolic link.</summary>
    public iTerminal.Application.Services.Links.LinkKind Kind =>
        IsJunction ? iTerminal.Application.Services.Links.LinkKind.Junction
        : IsHardLink ? iTerminal.Application.Services.Links.LinkKind.Hard
        : iTerminal.Application.Services.Links.LinkKind.Symbolic;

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
            var comparison = FileNameComparison.Comparison;
            if (!string.Equals(other, folder, comparison))
            {
                return Path.Combine(other, name);
            }
        }
        return Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} - link{Path.GetExtension(name)}");
    }
}
