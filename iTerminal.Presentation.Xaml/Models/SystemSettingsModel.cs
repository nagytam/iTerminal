using iTerminal.Application.Services.SystemSettings;

namespace iTerminal.Presentation.Xaml.Models;

public enum SettingsSection
{
    Computer,
    Environment,
    TimeZone,
}

/// <summary>
/// One row of a section: what it shows, the key it changes and the value the box is filled with. A note row (the blank line and the
/// restart note of the Computer section) only shows text: Enter does nothing on it. The cursor's row carries the original's pointer
/// (<c>▶</c> in column 0); the pointer is not part of the row's identity, so the list keeps its cursor when the pointer moves.
/// </summary>
public sealed record SettingRow(string Text, string Key, string Value, bool IsNote = false)
{
    /// <summary>True on the row under the cursor: drawn with the pointer.</summary>
    public bool Pointed { get; init; }

    public bool Equals(SettingRow? other) =>
        other is not null && Text == other.Text && Key == other.Key && Value == other.Value && IsNote == other.IsNote;

    public override int GetHashCode() => HashCode.Combine(Text, Key, Value, IsNote);

    /// <summary>The row as the list draws it: a note is indented, a row has the pointer or a blank in column 0, as the original does.</summary>
    public override string ToString() => IsNote ? "  " + Text : (Pointed ? "▶ " : "  ") + Text;
}

/// <summary>
/// Ctrl+Shift+F10: the computer's name, membership and description, the environment variables and the time zone. Left/Right choose the
/// section; a change is typed in the box and asks y/n before it is made. Reads and writes run off the key handler and land in
/// <see cref="Tick"/>.
/// </summary>
public sealed class SystemSettingsModel : ObservableModel
{
    /// <summary>The key hints, in the key bar.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("←/→", "Section"), ("Enter", "Edit"), ("Ins", "Add"), ("Del", "Remove"), ("S", "Scope"), ("F5", "Read again"), ("Esc", "Close"),
    ];

    /// <summary>The line under the heading: what the section is about, as the original's header line says it.</summary>
    public string Note => _section switch
    {
        SettingsSection.Computer => "The name this machine goes by on the network.",
        SettingsSection.Environment => $"Scope: {(_scope == EnvironmentScope.User ? "User" : "Machine (all users)")}  -  "
            + $"{(_load is null ? Rows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) : "reading")} variables",
        _ => $"Current: {_service.CurrentTimeZoneId}",
    };

    /// <summary>The line above the box, in the bottom border: what the keys do in this section.</summary>
    public string BorderHints => _section switch
    {
        SettingsSection.Computer => "←/→:section  Enter:edit  F5:reread  Esc:close",
        SettingsSection.Environment => "←/→:section  Enter:edit  Ins:add  Del:remove  S:scope  Esc:close",
        _ => "←/→:section  Enter:apply  F5:reread  Esc:close",
    };

    /// <summary>The line under the heading: whether iTerminal runs as administrator, which decides whether machine-wide changes are allowed.</summary>
    public string Elevation => _service.IsElevated
        ? "Running as administrator."
        : "Not administrator: machine-wide changes are refused. Ctrl+Shift+A restarts as administrator.";

    private readonly ISystemSettingsService _service;
    private IReadOnlyList<SettingRow> _rows = [];
    private SettingRow? _current;
    private SettingsSection _section;
    private EnvironmentScope _scope = EnvironmentScope.User;
    private string _input = string.Empty;
    private string _status = string.Empty;
    private Task<IReadOnlyList<SettingRow>>? _load;
    private Task<SystemSettingResult>? _apply;
    private Func<Task<SystemSettingResult>>? _asking;

    public SystemSettingsModel(ISystemSettingsService service)
    {
        _service = service;
        Load();
    }

    public string Heading => _section switch
    {
        SettingsSection.Computer => "[Computer]   Environment    Time zone",
        SettingsSection.Environment => $" Computer  [Environment]  Time zone    {_scope} variables",
        _ => " Computer   Environment  [Time zone]",
    };

    public IReadOnlyList<SettingRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(Note));
        }
    }

    /// <summary>The row under the cursor. Moving it moves the pointer, so the rows are drawn again.</summary>
    public SettingRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Rows = Mark(_rows);
            }
        }
    }

    public string Input { get => _input; set => Set(ref _input, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _asking is not null;

    public SettingsSection Section => _section;

    private void SectionChanged()
    {
        OnPropertyChanged(nameof(Note));
        OnPropertyChanged(nameof(BorderHints));
        OnPropertyChanged(nameof(Elevation));
    }

    public void Switch(int step)
    {
        _section = (SettingsSection)(((int)_section + step + 3) % 3);
        SectionChanged();
        OnPropertyChanged(nameof(Heading));
        Status = string.Empty;
        _current = null;
        Rows = [];
        Load();
    }

    public void ToggleScope()
    {
        if (_section != SettingsSection.Environment)
        {
            return;
        }
        _scope = _scope == EnvironmentScope.User ? EnvironmentScope.Machine : EnvironmentScope.User;
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Note));
        _current = null;
        Rows = [];
        Load();
    }

    public void Load()
    {
        var (section, scope) = (_section, _scope);
        _load = Task.Run(async () => await Read(section, scope));
    }

    /// <summary>Enter on a row: true when the value is to be typed in the box; a time zone is asked about at once.</summary>
    public bool Edit()
    {
        if (_current is not { } row)
        {
            return false;
        }
        if (_section == SettingsSection.TimeZone)
        {
            Ask($"Set the time zone to {row.Key}? (y/n)", () => _service.SetTimeZoneAsync(row.Key));
            return false;
        }
        if (row.IsNote)
        {
            return false;
        }
        if (_section == SettingsSection.Computer && row.Key.Length == 0)
        {
            Status = "This cannot be changed here.";
            return false;
        }
        Input = _section == SettingsSection.Environment ? $"{row.Key}={row.Value}" : row.Value;
        return true;
    }

    /// <summary>Ins: true when a new variable is to be typed in the box, as NAME=value.</summary>
    public bool Add()
    {
        if (_section != SettingsSection.Environment)
        {
            return false;
        }
        _current = null;
        OnPropertyChanged(nameof(Current));
        Rows = Mark(_rows);
        Input = string.Empty;
        return true;
    }

    /// <summary>Enter in the box: asks before the change.</summary>
    public void Submit()
    {
        var text = _input;
        if (_section == SettingsSection.Environment)
        {
            var at = text.IndexOf('=');
            if (at <= 0)
            {
                Status = "Type the variable as NAME=value.";
                return;
            }
            var (name, value, scope) = (text[..at], text[(at + 1)..], _scope);
            Ask($"Set {name} for {scope}? (y/n)", () => _service.SetEnvironmentVariableAsync(scope, name, value));
        }
        else if (_section == SettingsSection.Computer && _current is { Key.Length: > 0 } row)
        {
            Ask($"Change the {row.Key} to \"{text}\"? (y/n)", row.Key switch
            {
                "computer name" => () => _service.SetComputerNameAsync(text),
                "description" => () => _service.SetDescriptionAsync(text),
                _ => () => _service.SetMembershipAsync(text),
            });
        }
    }

    public void AskRemove()
    {
        if (_section == SettingsSection.Environment && _current is { } row)
        {
            var scope = _scope;
            Ask($"Remove {row.Key} from {scope}? (y/n)", () => _service.RemoveEnvironmentVariableAsync(scope, row.Key));
        }
    }

    public void Answer(bool yes)
    {
        if (_asking is not { } apply)
        {
            return;
        }
        _asking = null;
        if (!yes)
        {
            Status = "Nothing was changed.";
            return;
        }
        Status = "Working…";
        _apply = Task.Run(apply);
    }

    public void Tick()
    {
        if (_apply is { IsCompleted: true } applied)
        {
            _apply = null;
            Status = applied.IsFaulted ? applied.Exception!.GetBaseException().Message
                : applied.Result.RestartRequired ? $"{applied.Result.Message} Restart to finish." : applied.Result.Message;
            Load();
        }
        if (_load is { IsCompleted: true } loaded)
        {
            _load = null;
            if (loaded.IsFaulted)
            {
                Status = $"Could not read the system settings: {loaded.Exception!.GetBaseException().Message}";
                return;
            }
            var keep = _current?.Key;
            _current = loaded.Result.FirstOrDefault(row => row.Key == keep) ?? loaded.Result.FirstOrDefault();
            Rows = Mark(loaded.Result);
            OnPropertyChanged(nameof(Current));
        }
    }

    /// <summary>The rows with the pointer on the one under the cursor.</summary>
    private IReadOnlyList<SettingRow> Mark(IReadOnlyList<SettingRow> rows) =>
        [.. rows.Select(row => row with { Pointed = _current is not null && row.Equals(_current) })];

    private void Ask(string question, Func<Task<SystemSettingResult>> apply)
    {
        _asking = apply;
        Status = question;
    }

    private async Task<IReadOnlyList<SettingRow>> Read(SettingsSection section, EnvironmentScope scope)
    {
        if (section == SettingsSection.Environment)
        {
            return !_service.SupportsEnvironment(scope)
                ? []
                : [.. (await _service.GetEnvironmentAsync(scope)).Select(each => new SettingRow($"{each.Name} = {each.Value}", each.Name, each.Value))];
        }
        if (section == SettingsSection.TimeZone)
        {
            var current = _service.CurrentTimeZoneId;
            return [.. _service.GetTimeZones().Select(zone => new SettingRow($"{(zone.Id == current ? "●" : " ")} {zone.DisplayName}  [{zone.Id}]", zone.Id, zone.Id))];
        }
        var identity = await _service.GetComputerAsync();
        var membership = identity.IsDomainMember ? "Domain" : "Workgroup";
        return
        [
            new($"{"Computer name",-15}: {identity.ComputerName}", "computer name", identity.ComputerName),
            new($"{membership,-15}: {identity.Membership}", identity.CanChangeMembership ? "workgroup" : string.Empty, identity.Membership),
            new($"{"Description",-15}: {identity.Description}", identity.CanChangeDescription ? "description" : string.Empty, identity.Description),
            new(string.Empty, string.Empty, string.Empty, IsNote: true),
            new("A new computer name or workgroup takes effect after a restart.", string.Empty, string.Empty, IsNote: true),
        ];
    }
}
