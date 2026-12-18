using iConsole.Localization;
using iConsole.Data;
using iTerminal.Application.Services.Archives;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the format box: a format this machine can write.</summary>
public sealed record FormatChoice(ArchiveFormat Format)
{
    public override string ToString() => Format.SupportsPassword
        ? $"{Format.Name}  ({Format.Extension}, " + UiText.Get("Compress.FormatPassword", "password") + ")"
        : $"{Format.Name}  ({Format.Extension})";
}

/// <summary>A choice of the encryption box.</summary>
public sealed record EncryptionChoice(ArchiveEncryption Encryption)
{
    public override string ToString() => Encryption switch
    {
        ArchiveEncryption.Aes256 => "AES-256",
        ArchiveEncryption.ZipCrypto => UiText.Get("Compress.ZipCrypto", "ZipCrypto (weak, opens anywhere)"),
        _ => Encryption.ToString(),
    };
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
    private int _level;
    private string _password = string.Empty;
    private string _confirm = string.Empty;
    private EncryptionChoice _encryption;
    private bool _encryptNames;
    private bool _replace = true;
    private bool _asking;
    private bool _confirmed;
    private string _error = string.Empty;
    private bool _syncing;

    public CompressModel(IArchiveCompressionService service, string sourceFolder, IReadOnlyList<FileEntry> rows, string targetFolder)
    {
        _service = service;
        Rows = rows;
        SourceFolder = sourceFolder;
        Formats = [.. service.AvailableFormats.Select(format => new FormatChoice(format))];
        _format = Formats.FirstOrDefault(choice => choice.Format == ArchiveFormat.Zip) ?? Formats[0];
        _level = _format.Format.DefaultLevel;
        Encryptions = [new(ArchiveEncryption.Aes256), new(ArchiveEncryption.ZipCrypto)];
        _encryption = Encryptions[0];
        var stem = rows.Count == 1 ? Path.GetFileNameWithoutExtension(rows[0].Name) : Path.GetFileName(Path.TrimEndingDirectorySeparator(sourceFolder));
        _path = "file://" + Path.Combine(targetFolder, stem + _format.Format.Extension);
    }

    public IReadOnlyList<FileEntry> Rows { get; }

    public string SourceFolder { get; }

    public string Title => Rows.Count == 1
        ? string.Format(UiText.Get("Compress.TitleOne", "Compress {0}"), Rows[0].Name)
        : string.Format(UiText.Get("Compress.TitleMany", "Compress {0} items"), Rows.Count);

    public string SourceLine => UiText.Get("Label.Source", "Source") + ": " + string.Format(
        Rows.Count == 1 ? "1 file: {1}" : "{0} items: {1}", Rows.Count, string.Join(", ", Rows.Select(row => row.Name)));

    public string EncryptNamesLabel => UiText.Get("Field.EncryptFileNames", "Encrypt file names too");

    public string ReplaceLabel => UiText.Get("Field.ReplaceFilesArchiveHas", "Replace files the archive already has");

    public string ActionText => UiText.Get("Menu.Compress", "Compress");

    public IReadOnlyList<FormatChoice> Formats { get; }

    public IReadOnlyList<EncryptionChoice> Encryptions { get; }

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
            _confirmed = false;
            if (!_syncing && ArchiveFormat.FromFileName(_path) is { } typed && typed != _format.Format
                && Formats.FirstOrDefault(choice => choice.Format == typed) is { } choice)
            {
                _syncing = true;
                Format = choice;
                _syncing = false;
            }
            Changed();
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
            _level = value.Format.DefaultLevel;
            if (value.Format.Encryptions.Count > 0 && !value.Format.Encryptions.Contains(_encryption.Encryption))
            {
                _encryption = Encryptions.First(choice => choice.Encryption == value.Format.Encryptions[0]);
                OnPropertyChanged(nameof(Encryption));
            }
            if (!_syncing && _path.Length > 0)
            {
                _syncing = true;
                ArchivePath = value.Format.ApplyExtension(_path);
                _syncing = false;
            }
            Changed();
        }
    }

    public int Level
    {
        get => _level;
        set => Set(ref _level, value);
    }

    public string Password
    {
        get => _password;
        set
        {
            if (Set(ref _password, value ?? string.Empty))
            {
                Changed();
            }
        }
    }

    public string Confirm
    {
        get => _confirm;
        set
        {
            if (Set(ref _confirm, value ?? string.Empty))
            {
                Error = string.Empty;
            }
        }
    }

    public EncryptionChoice Encryption
    {
        get => _encryption;
        set
        {
            if (value is not null)
            {
                Set(ref _encryption, value);
            }
        }
    }

    public bool EncryptNames
    {
        get => _encryptNames;
        set => Set(ref _encryptNames, value);
    }

    /// <summary>A format that cannot keep the archive's copy replaces the name, and the choice is shown as made.</summary>
    public bool ReplaceExisting
    {
        get => !_format.Format.CanKeepExisting || _replace;
        set
        {
            if (_format.Format.CanKeepExisting)
            {
                Set(ref _replace, value);
            }
        }
    }

    public bool HasLevels => _format.Format.HasLevels;

    public bool TakesPassword => _format.Format.SupportsPassword;

    public bool CanChooseEncryption => TakesPassword && _password.Length > 0 && _format.Format.Encryptions.Count > 1;

    public bool CanEncryptNames => TakesPassword && _password.Length > 0 && _format.Format.CanEncryptNames;

    public bool CanChooseReplace => _format.Format.AddsToExisting && _format.Format.CanKeepExisting;

    /// <summary>What the levels mean and whether the archive is added to; or the question whether to replace it.</summary>
    public string Hint
    {
        get
        {
            var format = _format.Format;
            var path = PlainPath();
            if (_asking)
            {
                return string.Format(UiText.Get("Compress.ReplaceConfirm", "Replace {0}? (y/n)"), Path.GetFileName(path));
            }
            var levels = format.LevelHint switch
            {
                "0 stores, 1 is fastest, 9 is smallest" => UiText.Get("Compress.Hint.Zip", "0 stores, 1 is fastest, 9 is smallest"),
                "0 stores, 1 is fastest, 9 is ultra" => UiText.Get("Compress.Hint.SevenZip", "0 stores, 1 is fastest, 9 is ultra"),
                "1 is fastest, 9 is smallest" => UiText.Get("Compress.Hint.Tar", "1 is fastest, 9 is smallest"),
                "TAR does not compress" => UiText.Get("Compress.Hint.NoCompress", "TAR does not compress"),
                "0 stores, 1 is fastest, 5 is smallest" => UiText.Get("Compress.Hint.Rar", "0 stores, 1 is fastest, 5 is smallest"),
                var english => english,
            };
            var hint = format.HasLevels ? string.Format(UiText.Get("Compress.LevelLine", "Level: {0}."), levels) : levels + ".";
            if (!format.SupportsPassword)
            {
                hint += " " + string.Format(UiText.Get("Compress.NoPassword", "{0} takes no password."), format.Name);
            }
            var existing = !format.AddsToExisting ? UiText.Get("Compress.ReplacesExisting", "Replaces the existing archive.") + " "
                : File.Exists(path) ? UiText.Get("Compress.AddsToExisting", "Adds to the existing archive.") + " "
                : string.Empty;
            var unavailable = ArchiveFormat.All.Where(each => Formats.All(choice => choice.Format != each))
                .Select(each => _service.WhyUnavailable(each)).FirstOrDefault(reason => reason is not null);
            return existing + hint + (unavailable is null ? string.Empty : $" ({unavailable}.)");
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>True while the question whether to replace the archive waits for its y.</summary>
    public bool IsAsking => _asking;

    /// <summary>Answers the question; a yes lets the next <see cref="Validate"/> pass.</summary>
    public void Answer(bool replace)
    {
        _asking = false;
        _confirmed = replace;
        OnPropertyChanged(nameof(Hint));
    }

    /// <summary>The archive's full path and the options; null, with the reason in <see cref="Error"/>, when it cannot be written.</summary>
    public (string Path, CompressionOptions Options)? Validate()
    {
        var path = PlainPath();
        if (path.Length == 0)
        {
            Error = UiText.Get("Compress.TypeName", "Type the archive's name.");
            return null;
        }
        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(SourceFolder, path);
        }
        var format = _format.Format;
        if (ArchiveFormat.FromFileName(path) is { } named && named != format)
        {
            Error = string.Format(UiText.Get("Compress.NameFormatMismatch", "The name ends in {0}, but the format is {1}."), named.Extension, format.Name);
            return null;
        }
        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            Error = $"The folder {Path.GetDirectoryName(path)} does not exist.";
            return null;
        }
        if (format.OneFileOnly && (Rows.Count != 1 || Rows[0].IsFolder))
        {
            Error = string.Format(UiText.Get("Compress.OneFileOnly", "{0} holds one file: mark one file, or choose another format."), format.Name);
            return null;
        }
        var password = format.SupportsPassword ? _password : string.Empty;
        if (password.Length > 0 && password != _confirm)
        {
            Error = UiText.Get("Compress.PasswordMismatch", "The passwords do not match.");
            return null;
        }
        if (_service.WhyUnavailable(format) is { } why)
        {
            Error = why;
            return null;
        }
        // A format that replaces its target asks first when there is an archive to replace.
        if (!format.AddsToExisting && File.Exists(path) && !_confirmed)
        {
            _asking = true;
            OnPropertyChanged(nameof(Hint));
            return null;
        }
        return (path, new CompressionOptions(format, _level, password.Length > 0 ? password : null, _encryption.Encryption,
            _encryptNames && CanEncryptNames, (format.AddsToExisting && ReplaceExisting) || !format.CanKeepExisting));
    }

    private string PlainPath()
    {
        var path = _path.Trim();
        return path.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ? path["file://".Length..] : path;
    }

    private void Changed()
    {
        foreach (var name in new[] { nameof(Level), nameof(HasLevels), nameof(TakesPassword), nameof(CanChooseEncryption), nameof(CanEncryptNames), nameof(CanChooseReplace), nameof(ReplaceExisting), nameof(Hint) })
        {
            OnPropertyChanged(name);
        }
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
        // Shown as a URL, as the original does: the folder box and the landing line both read file:///...
        _target = targetFolder.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ? targetFolder : "file://" + targetFolder;
    }

    public IReadOnlyList<string> Archives { get; }

    public string Title => Archives.Count == 1
        ? string.Format(UiText.Get("Extract.TitleOne", "Extract {0}"), Path.GetFileName(Archives[0]))
        : string.Format(UiText.Get("Extract.TitleMany", "Extract {0} archives"), Archives.Count);

    public string Source => UiText.Get("Label.Source", "Source") + ": " + string.Join(", ", Archives.Select(Path.GetFileName));

    public string ToLabel => UiText.Get("Form.To", "To");

    public string PasswordLabel => UiText.Get("Form.Password", "Password");

    public string OwnFolderLabel => UiText.Get("Field.EachArchiveOwnFolder", "Each archive into a folder of its own");

    public string OverwriteLabel => UiText.Get("Field.OverwriteExisting", "Overwrite files that are already there");

    public string ActionText => UiText.Get("Menu.Extract", "Extract");

    /// <summary>The password of a protected archive; empty for none.</summary>
    public string Password { get; set; } = string.Empty;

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
    public string Landing
    {
        get
        {
            if (Archives.Count == 0 || string.IsNullOrWhiteSpace(_target))
            {
                return string.Empty;
            }
            if (!_ownFolder)
            {
                return "Into: " + _target;
            }
            return Archives.Count == 1
                ? "Into: " + Path.Combine(_target, _service.FolderNameFor(Path.GetFileName(Archives[0]))) + Path.DirectorySeparatorChar
                : "Into: a folder per archive in " + _target;
        }
    }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>The folder box as a plain path: the URL prefix is shown, not part of the folder.</summary>
    private string PlainTarget()
    {
        var target = _target.Trim();
        return target.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ? target["file://".Length..] : target;
    }

    /// <summary>The folder each archive unpacks into; null, with the reason in <see cref="Error"/>, when it cannot.</summary>
    public IReadOnlyList<(string Archive, string Folder)>? Validate()
    {
        var target = PlainTarget();
        if (target.Length == 0)
        {
            Error = UiText.Get("Extract.TypeFolder", "Type the folder to extract into.");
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
