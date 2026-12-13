using iTerminal.Application.Services.SystemSettings;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>Where a variable lives: this process, the signed-in user's saved environment, or every user's.</summary>
public enum VariableScope
{
    Session,
    User,
    Machine,
}

/// <summary>One variable in the list.</summary>
public sealed record VariableRow(string Name, string Value)
{
    public override string ToString() => $"{Name} = {Value}";
}

/// <summary>
/// Ctrl+Shift+H: the environment variables. S steps the scope (Session: this running iTerminal and what it starts; User: the signed-in
/// user's saved environment; Machine: every user's), the filter keeps the names and values that hold its text, N adds a variable, E or
/// Enter changes the highlighted one's value, D removes it after a y, R reads the list again. Reads and changes run on a task and land in
/// <see cref="Tick"/>; only the newest read lands, and one change runs at a time. The form checks the name and value first.
/// </summary>
public sealed class EnvironmentModel : ObservableModel
{
    public const string Footer = "N new  E edit  D delete  S scope  R reload  Tab filter/form  Esc close";

    private readonly ISystemSettingsService _settings;
    private readonly ISessionEnvironment _session;
    private VariableScope _scope;
    private IReadOnlyList<SystemEnvironmentVariable> _all = [];
    private IReadOnlyList<VariableRow> _rows = [];
    private VariableRow? _current;
    private string _filter = string.Empty;
    private string _name = string.Empty;
    private string _value = string.Empty;
    private string _status = string.Empty;
    private string? _editing;
    private bool _formOpen;
    private VariableRow? _pendingDelete;
    private Task<IReadOnlyList<SystemEnvironmentVariable>>? _read;
    private Task<SystemSettingResult>? _change;
    private string? _select;

    public EnvironmentModel(ISystemSettingsService settings, ISessionEnvironment session)
    {
        _settings = settings;
        _session = session;
        _scope = settings.SupportsEnvironment(EnvironmentScope.User) ? VariableScope.User : VariableScope.Session;
    }

    public IReadOnlyList<VariableRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public VariableRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value))
            {
                Show();
            }
        }
    }

    public string Heading => $"Scope: {_scope}  ({ScopeHint})";

    private string ScopeHint => _scope switch
    {
        VariableScope.Session => "this iTerminal and what it starts, until it closes",
        VariableScope.User => "your saved environment",
        _ => "every user's, needs administrator rights",
    };

    public VariableScope Scope => _scope;

    public string VariableName
    {
        get => _name;
        set => Set(ref _name, value);
    }

    public string Value
    {
        get => _value;
        set => Set(ref _value, value);
    }

    public string FormHeading => !_formOpen ? "N adds a variable, E changes the highlighted one" : _editing is null ? "New variable" : $"Change {_editing}";

    public bool IsFormOpen => _formOpen;

    /// <summary>Whether the name box takes typing: a variable being changed keeps its name.</summary>
    public bool IsEditingExisting => _editing is not null;

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingDelete is not null;

    public bool IsBusy => _change is not null;

    /// <summary>Reads the scope's variables on a task; an older read still running is overtaken.</summary>
    public void Read()
    {
        var scope = _scope;
        Status = "Reading…";
        _read = scope == VariableScope.Session
            ? Task.Run(_session.Read)
            : _settings.GetEnvironmentAsync(scope == VariableScope.Machine ? EnvironmentScope.Machine : EnvironmentScope.User);
    }

    /// <summary>S: the next scope this system supports, read at once.</summary>
    public void NextScope()
    {
        var order = new[] { VariableScope.Session, VariableScope.User, VariableScope.Machine };
        var next = _scope;
        for (var i = 0; i < order.Length; i++)
        {
            next = order[(Array.IndexOf(order, next) + 1) % order.Length];
            if (next == VariableScope.Session || _settings.SupportsEnvironment(next == VariableScope.Machine ? EnvironmentScope.Machine : EnvironmentScope.User))
            {
                break;
            }
        }
        _scope = next;
        _keepStatus = false;
        OnPropertyChanged(nameof(Heading));
        CloseForm();
        Read();
    }

    /// <summary>The read and the change, once they are in.</summary>
    public void Tick()
    {
        if (_read is { IsCompleted: true } read)
        {
            _read = null;
            if (read.IsFaulted)
            {
                Status = $"The {_scope} environment cannot be read: {read.Exception?.GetBaseException().Message}";
            }
            else
            {
                _all = read.Result;
                Show();
                if (_keepStatus)
                {
                    // The re-read after a change: what the change said stays.
                    _keepStatus = false;
                }
                else if (_change is null && !IsAsking)
                {
                    Status = $"{_all.Count} variables in the {_scope.ToString().ToLowerInvariant()} environment.";
                }
            }
        }
        if (_change is { IsCompleted: true } change)
        {
            _change = null;
            var message = change.IsFaulted ? $"The change failed: {change.Exception?.GetBaseException().Message}" : change.Result.Message;
            Read();
            Status = message;
            _keepStatus = true;
        }
    }

    private bool _keepStatus;

    /// <summary>N: the form for a new variable.</summary>
    public void BeginNew()
    {
        _editing = null;
        VariableName = string.Empty;
        Value = string.Empty;
        OpenForm();
    }

    /// <summary>E: the form for the highlighted variable's value.</summary>
    public bool BeginEdit()
    {
        if (_current is not { } row)
        {
            return false;
        }
        _editing = row.Name;
        VariableName = row.Name;
        Value = row.Value;
        OpenForm();
        return true;
    }

    /// <summary>The form's Enter: checked, then set on a task. False, with the reason, when the name or value is refused.</summary>
    public bool Commit()
    {
        if (_change is not null)
        {
            Status = "A change is still running.";
            return false;
        }
        var name = (_editing ?? VariableName).Trim();
        var windows = OperatingSystem.IsWindows();
        var problem = (_editing is null
                ? _scope == VariableScope.Session ? SessionEnvironment.ValidateName(name) : SystemSettingsValidator.ValidateVariableName(name, windows)
                : null)
            ?? SystemSettingsValidator.ValidateVariableValue(Value, windows);
        if (problem is not null)
        {
            Status = problem;
            return false;
        }
        var value = Value;
        var scope = _scope;
        _select = name;
        _change = scope == VariableScope.Session
            ? Task.Run(() => _session.Set(name, value))
            : _settings.SetEnvironmentVariableAsync(scope == VariableScope.Machine ? EnvironmentScope.Machine : EnvironmentScope.User, name, value);
        Status = $"Setting {name}…";
        CloseForm();
        return true;
    }

    public void CloseForm()
    {
        _formOpen = false;
        _editing = null;
        OnPropertyChanged(nameof(FormHeading));
        OnPropertyChanged(nameof(IsEditingExisting));
    }

    public void AskDelete()
    {
        if (_current is not { } row)
        {
            return;
        }
        _pendingDelete = row;
        Status = $"Remove {row.Name} from the {_scope.ToString().ToLowerInvariant()} environment? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_pendingDelete is not { } row)
        {
            return;
        }
        _pendingDelete = null;
        if (!yes)
        {
            Status = "Kept.";
            return;
        }
        if (_change is not null)
        {
            Status = "A change is still running.";
            return;
        }
        var index = _rows.ToList().IndexOf(row);
        _select = (_rows.ElementAtOrDefault(index + 1) ?? _rows.ElementAtOrDefault(index - 1))?.Name;
        var scope = _scope;
        _change = scope == VariableScope.Session
            ? Task.Run(() => _session.Remove(row.Name))
            : _settings.RemoveEnvironmentVariableAsync(scope == VariableScope.Machine ? EnvironmentScope.Machine : EnvironmentScope.User, row.Name);
        Status = $"Removing {row.Name}…";
    }

    private void OpenForm()
    {
        _formOpen = true;
        OnPropertyChanged(nameof(FormHeading));
        OnPropertyChanged(nameof(IsEditingExisting));
        Status = _editing is null ? "Type the name and the value; Enter sets it, Esc cancels." : "Type the new value; Enter sets it, Esc cancels.";
    }

    private void Show()
    {
        var keep = _select ?? _current?.Name;
        _select = null;
        Rows = [.. _all
            .Where(v => _filter.Length == 0 || v.Name.Contains(_filter, StringComparison.OrdinalIgnoreCase) || v.Value.Contains(_filter, StringComparison.OrdinalIgnoreCase))
            .OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
            .Select(v => new VariableRow(v.Name, v.Value))];
        _current = Rows.FirstOrDefault(row => row.Name == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
    }
}
