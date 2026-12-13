using iConsole.Data;
using iTerminal.Application.Services.Archives;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the format box: a format this machine can write.</summary>
public sealed record FormatChoice(ArchiveFormat Format)
{
    public override string ToString() => $"{Format.Name} ({Format.Extension})";
}

/// <summary>A choice of the level box.</summary>
public sealed record LevelChoice(int Level, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// Alt+F5: packs the marked rows, or the one under the cursor, into an archive, by default in the other panel's folder and named after the
/// row (or the folder, for several). The format follows the name typed, and the name follows the format chosen; an existing archive is
/// added to.
/// </summary>
public sealed class CompressModel : ObservableModel
{
    private readonly IArchiveCompressionService _service;
    private string _path;
    private FormatChoice _format;
    private IReadOnlyList<LevelChoice> _levels = [];
    private LevelChoice? _level;
    private string _error = string.Empty;
    private bool _syncing;

    public CompressModel(IArchiveCompressionService service, string sourceFolder, IReadOnlyList<FileEntry> rows, string targetFolder)
    {
        _service = service;
        Rows = rows;
        SourceFolder = sourceFolder;
        Formats = [.. service.AvailableFormats.Select(format => new FormatChoice(format))];
        _format = Formats.FirstOrDefault(choice => choice.Format == ArchiveFormat.Zip) ?? Formats[0];
        var stem = rows.Count == 1 ? Path.GetFileNameWithoutExtension(rows[0].Name) : Path.GetFileName(Path.TrimEndingDirectorySeparator(sourceFolder));
        _path = Path.Combine(targetFolder, stem + _format.Format.Extension);
        LoadLevels();
    }

    public IReadOnlyList<FileEntry> Rows { get; }

    public string SourceFolder { get; }

    public string Heading => Rows.Count == 1 ? $"Pack {Rows[0].Name} into:" : $"Pack {Rows.Count} items into:";

    public IReadOnlyList<FormatChoice> Formats { get; }

    /// <summary>The archive's path; typing another ending picks that format.</summary>
    public string ArchivePath
    {
        get => _path;
        set
        {
            if (!Set(ref _path, value ?? string.Empty))
            {
                return;
            }
            Error = string.Empty;
            if (!_syncing && ArchiveFormat.FromFileName(_path) is { } typed && typed != _format.Format
                && Formats.FirstOrDefault(choice => choice.Format == typed) is { } choice)
            {
                _syncing = true;
                Format = choice;
                _syncing = false;
            }
        }
    }

    /// <summary>The format; choosing one gives the name its ending.</summary>
    public FormatChoice Format
    {
        get => _format;
        set
        {
            if (value is null || !Set(ref _format, value))
            {
                return;
            }
            LoadLevels();
            if (!_syncing && _path.Length > 0)
            {
                _syncing = true;
                ArchivePath = value.Format.ApplyExtension(_path);
                _syncing = false;
            }
        }
    }

    public IReadOnlyList<LevelChoice> Levels
    {
        get => _levels;
        private set => Set(ref _levels, value);
    }

    public LevelChoice? Level
    {
        get => _level;
        set => Set(ref _level, value);
    }

    public bool HasLevels => _format.Format.HasLevels;

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter pack  Tab next  Esc cancel";

    /// <summary>The archive's full path and the options; null, with the reason in <see cref="Error"/>, when it cannot be written.</summary>
    public (string Path, CompressionOptions Options)? Validate()
    {
        var path = _path.Trim();
        if (path.Length == 0)
        {
            Error = "Type the archive's name.";
            return null;
        }
        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(SourceFolder, path);
        }
        if (ArchiveFormat.FromFileName(path) is { } named && named != _format.Format)
        {
            Error = $"The name ends in {named.Extension}, but the format is {_format.Format.Name}.";
            return null;
        }
        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            Error = $"The folder {Path.GetDirectoryName(path)} does not exist.";
            return null;
        }
        if (_format.Format.OneFileOnly && (Rows.Count != 1 || Rows[0].IsFolder))
        {
            Error = $"{_format.Format.Name} holds one file: mark a single file, or choose another format.";
            return null;
        }
        if (_service.WhyUnavailable(_format.Format) is { } why)
        {
            Error = why;
            return null;
        }
        return (path, new CompressionOptions(_format.Format, _level?.Level ?? _format.Format.DefaultLevel));
    }

    private void LoadLevels()
    {
        var format = _format.Format;
        Levels = format.HasLevels
            ? [.. Enumerable.Range(format.MinLevel, format.MaxLevel - format.MinLevel + 1).Select(level => new LevelChoice(level,
                level == format.DefaultLevel ? $"{level} (default)" : level == format.MinLevel ? $"{level} (fastest)" : level == format.MaxLevel ? $"{level} (smallest)" : $"{level}"))]
            : [new LevelChoice(format.DefaultLevel, "(no levels)")];
        Level = _levels.FirstOrDefault(choice => choice.Level == format.DefaultLevel) ?? _levels[0];
        OnPropertyChanged(nameof(HasLevels));
    }
}

/// <summary>
/// Shift+F5: unpacks the marked archives, or the one under the cursor, into a folder, by default the other panel's. "Into a folder of its
/// own" is on by default, so an archive does not scatter its files over the folder, and archives holding a file of the same name do not
/// overwrite each other; the line under the box says where the files will land.
/// </summary>
public sealed class ExtractModel : ObservableModel
{
    private readonly IArchiveExtractionService _service;
    private string _target;
    private bool _ownFolder = true;
    private bool _overwrite;
    private string _error = string.Empty;

    public ExtractModel(IArchiveExtractionService service, IReadOnlyList<string> archives, string targetFolder)
    {
        _service = service;
        Archives = archives;
        _target = targetFolder;
    }

    public IReadOnlyList<string> Archives { get; }

    public string Heading => Archives.Count == 1 ? $"Unpack {Path.GetFileName(Archives[0])} into:" : $"Unpack {Archives.Count} archives into:";

    public string TargetFolder
    {
        get => _target;
        set
        {
            if (Set(ref _target, value ?? string.Empty))
            {
                Error = string.Empty;
                OnPropertyChanged(nameof(Landing));
            }
        }
    }

    public bool OwnFolder
    {
        get => _ownFolder;
        set
        {
            if (Set(ref _ownFolder, value))
            {
                OnPropertyChanged(nameof(Landing));
            }
        }
    }

    public bool Overwrite
    {
        get => _overwrite;
        set => Set(ref _overwrite, value);
    }

    /// <summary>Where the files land.</summary>
    public string Landing => !_ownFolder
        ? $"Files land in {_target}"
        : Archives.Count == 1 ? $"Files land in {Path.Combine(_target, _service.FolderNameFor(Path.GetFileName(Archives[0])))}" : $"Each archive gets a folder of its own in {_target}";

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter unpack  Tab next  Space tick  Esc cancel";

    /// <summary>The folder each archive unpacks into; null, with the reason in <see cref="Error"/>, when it cannot.</summary>
    public IReadOnlyList<(string Archive, string Folder)>? Validate()
    {
        var target = _target.Trim();
        if (!Directory.Exists(target))
        {
            Error = $"The folder {target} does not exist.";
            return null;
        }
        if (Archives.Select(archive => _service.WhyCannotExtract(Path.GetFileName(archive))).FirstOrDefault(why => why is not null) is { } problem)
        {
            Error = problem;
            return null;
        }
        return [.. Archives.Select(archive => (archive, _ownFolder ? Path.Combine(target, _service.FolderNameFor(Path.GetFileName(archive))) : target))];
    }
}
