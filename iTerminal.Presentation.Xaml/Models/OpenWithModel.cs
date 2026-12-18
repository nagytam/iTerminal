using iConsole.Data;
using iTerminal.Application.Services.FileAssociations;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A row of the Open with list: a program, or (with no association) the system's own program, or in Edit with the built-in editor.
/// <see cref="Detail"/> is what the box says about the row under the cursor.
/// </summary>
public sealed record OpenWithRow(FileAssociation? Association, bool IsDefault, string Label, string Detail)
{
    public override string ToString() => Label;

    public bool Equals(OpenWithRow? other) => other is not null && other.Association?.Id == Association?.Id;

    public override int GetHashCode() => Association?.Id.GetHashCode(StringComparison.Ordinal) ?? 0;
}

/// <summary>
/// Shift+F3: the programs that apply to the file under the cursor (<see cref="IFileAssociationService"/>), the default first, and under them
/// the system's own association. Enter opens the file with the row; Ins adds a program, F4 changes one, Del removes one after a y/n, and
/// Space makes one the default. The list follows the service's <see cref="IFileAssociationService.Version"/>.
/// </summary>
public sealed class OpenWithModel(IFileAssociationService associations, string filePath, FileAssociationKind kind = FileAssociationKind.Open) : ObservableModel
{
    private IReadOnlyList<OpenWithRow> _rows = [];
    private OpenWithRow? _current;
    private string _status = string.Empty;
    private long _version = -1;
    private FileAssociation? _pendingRemove;
    private bool _keepStatus;

    public string FilePath => filePath;

    public string FileName => Path.GetFileName(filePath);

    public FileAssociationKind Kind => kind;

    public string Heading => kind == FileAssociationKind.Edit ? $"Edit {FileName} with:" : $"Open {FileName} with:";

    public IReadOnlyList<OpenWithRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public OpenWithRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(Note));
            }
        }
    }

    /// <summary>What the box's last line says: a message about the last action, or else the detail of the row under the cursor.</summary>
    public string Note => _status.Length > 0 ? _status : Current?.Detail ?? string.Empty;

    private string Status
    {
        get => _status;
        set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(Note));
            }
        }
    }

    public bool IsAsking => _pendingRemove is not null;

    public static string Footer => "Enter open  Ins add  F4 change  Del remove  Space default  Esc close";

    /// <summary>On the idle passes: the list again whenever the associations changed.</summary>
    public void Tick()
    {
        if (associations.Version == _version)
        {
            return;
        }
        _version = associations.Version;
        var programs = associations.GetFor(FileName, kind);
        var at = _current;
        var rows = programs
            .Select((program, index) => new OpenWithRow(program, index == 0, $"{(index == 0 ? "● " : "  ")}{program.Name}  ({program.Patterns}){(program.InTerminal ? "  [terminal]" : string.Empty)}",
                program.Command + (program.InTerminal ? "  (in the terminal)" : string.Empty)))
            .Append(kind == FileAssociationKind.Edit
                ? new OpenWithRow(null, false, " iTerminal editor", " The built-in text editor.")
                : new OpenWithRow(null, false, " System default", " Whatever the system opens this kind of file with."))
            .ToList();
        Rows = rows;
        // On a program, the cursor stays on it; on the system's row (or nowhere), it goes to the default, which a program just added is.
        Current = (at?.Association is null ? null : rows.FirstOrDefault(row => row.Equals(at))) ?? rows[0];
        if (_keepStatus)
        {
            // What the user just did stays said: the re-listing it caused does not replace it.
            _keepStatus = false;
        }
        else if (_pendingRemove is null)
        {
            Status = string.Empty;
        }
    }

    public void MakeDefault()
    {
        if (_current?.Association is { } program && associations.MakeDefault(program.Id))
        {
            Status = $"{program.Name} is the default for {program.Patterns}.";
            _keepStatus = true;
        }
    }

    public void AskRemove()
    {
        if (_current?.Association is { } program)
        {
            _pendingRemove = program;
            Status = $"Remove {program.Name}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        var program = _pendingRemove;
        _pendingRemove = null;
        if (yes && program is not null && associations.Remove(program.Id))
        {
            Status = $"Removed {program.Name}.";
            _keepStatus = true;
            return;
        }
        _version = -1;
        Tick();
    }
}

/// <summary>Adds a program to the Open with list or changes one: its name, the command, the files it applies to, and whether it runs in the terminal.</summary>
public sealed class FileAssociationModel : ObservableModel
{
    private readonly IFileAssociationService _associations;
    private readonly FileAssociation? _existing;
    private string _name;
    private string _command;
    private string _patterns;
    private bool _inTerminal;
    private string _error = string.Empty;

    private readonly FileAssociationKind _kind;

    public FileAssociationModel(IFileAssociationService associations, string fileName, FileAssociation? existing,
        FileAssociationKind kind = FileAssociationKind.Open)
    {
        _kind = existing?.Kind ?? kind;
        _associations = associations;
        _existing = existing;
        _name = existing?.Name ?? string.Empty;
        _command = existing?.Command ?? string.Empty;
        _patterns = existing?.Patterns ?? FileAssociation.PatternFor(fileName);
        _inTerminal = existing?.InTerminal ?? false;
    }

    public string Heading => _existing is null ? "A new program to open these files with" : $"Change {_existing.Name}";

    public string Name { get => _name; set => Set(ref _name, value ?? string.Empty); }

    /// <summary>The program and its arguments; <c>%f</c> stands for the file, which is appended when it is not there.</summary>
    public string Command { get => _command; set => Set(ref _command, value ?? string.Empty); }

    public string Patterns { get => _patterns; set => Set(ref _patterns, value ?? string.Empty); }

    public bool InTerminal { get => _inTerminal; set => Set(ref _inTerminal, value); }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public static string Footer => "Enter save  Tab next  Space tick  Esc cancel";

    /// <summary>Saves the program; false, with the reason in <see cref="Error"/>, when a field is missing.</summary>
    public bool Save()
    {
        if (_command.Trim().Length == 0)
        {
            Error = "Type the program to run.";
            return false;
        }
        if (_patterns.Trim().Length == 0)
        {
            Error = "Type the files it applies to, such as *.txt;*.md.";
            return false;
        }
        var name = _name.Trim().Length > 0 ? _name.Trim() : _command.Trim().Split(' ')[0];
        _associations.Save(new FileAssociation(_existing?.Id ?? Guid.NewGuid().ToString("N"), name, _patterns.Trim(), _command.Trim(), _kind, _inTerminal));
        return true;
    }
}
