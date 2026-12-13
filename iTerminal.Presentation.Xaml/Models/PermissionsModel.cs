using iConsole.Data;
using iTerminal.Application.Services.AccessControl;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the access control list.</summary>
public sealed record AclRow(AclEntry Entry)
{
    public override string ToString() =>
        $"{(Entry.Kind == AclKind.Allow ? "allow" : "deny "),-6} {Entry.Rights,-16} {Entry.Principal}{(Entry.Inherited ? "  (inherited)" : string.Empty)}{(Entry.Scope is { } scope ? "  " + scope : string.Empty)}";

    public bool Equals(AclRow? other) => other is not null && other.Entry.Principal == Entry.Principal && other.Entry.Kind == Entry.Kind && other.Entry.Inherited == Entry.Inherited;

    public override int GetHashCode() => HashCode.Combine(Entry.Principal, Entry.Kind, Entry.Inherited);
}

/// <summary>A choice of allow or deny.</summary>
public sealed record AclKindChoice(AclKind Kind)
{
    public override string ToString() => Kind == AclKind.Allow ? "allow" : "deny";
}

/// <summary>
/// Security > Permissions: who may do what to the file or folder under the cursor (<see cref="IAccessControlService"/>): the access control
/// list, the owner, and whether the parent's entries flow down. Space gives the chosen entry the next of the rights that can be written,
/// Ins adds an entry, Del removes one after a y, I turns inheritance on or off where the system allows it, R reads the list again.
/// Inherited entries are shown but not changed. Every read and write runs on a background task, and only the latest one's answer is shown.
/// </summary>
public sealed class PermissionsModel(IAccessControlService service, string path) : ObservableModel
{
    private AclInfo? _info;
    private IReadOnlyList<AclRow> _rows = [];
    private AclRow? _current;
    private string _heading = System.IO.Path.GetFileName(path);
    private string _status = "Reading…";
    private Task<AclInfo>? _work;
    private string? _done;
    private AclEntry? _pendingRemove;
    private int _generation;
    private int _workGeneration;

    public string FilePath => path;

    public AclInfo? Info => _info;

    public string Heading
    {
        get => _heading;
        private set => Set(ref _heading, value);
    }

    public IReadOnlyList<AclRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public AclRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingRemove is not null;

    public static IReadOnlyList<AclKindChoice> Kinds { get; } = [new(AclKind.Allow), new(AclKind.Deny)];

    public static string Footer => "Space next rights  Ins add  Del remove  I inheritance  O owner  R read again  Esc close";

    public void Read() => Run(() => { }, null);

    /// <summary>Space: the chosen explicit entry gets the next preset (after the last, the first).</summary>
    public void CycleRights()
    {
        if (_info is not { } info || _current?.Entry is not { Inherited: false } entry || info.Presets.Count == 0)
        {
            Status = "An inherited entry is changed on the folder it comes from.";
            return;
        }
        var index = info.Presets.ToList().IndexOf(entry.Rights);
        var next = info.Presets[(index + 1) % info.Presets.Count];
        Run(() => service.Set(path, entry.Principal, entry.Kind, next, info.IsFolder), $"{entry.Principal}: {next}.");
    }

    /// <summary>Adds (or replaces) an explicit entry; the add form calls it.</summary>
    public void Add(string principal, AclKind kind, string preset)
    {
        var folder = _info?.IsFolder ?? false;
        Run(() => service.Set(path, principal, kind, preset, folder), $"Added {principal}: {preset}.");
    }

    public void AskRemove()
    {
        if (_current?.Entry is not { Inherited: false } entry)
        {
            Status = "An inherited entry is removed on the folder it comes from.";
            return;
        }
        _pendingRemove = entry;
        Status = $"Remove the entry of {entry.Principal}? (y/n)";
    }

    public void Answer(bool yes)
    {
        var entry = _pendingRemove;
        _pendingRemove = null;
        if (yes && entry is not null)
        {
            Run(() => service.Remove(path, entry.Principal, entry.Kind), $"Removed {entry.Principal}.");
        }
        else
        {
            Status = "Kept.";
        }
    }

    public void ToggleInheritance()
    {
        if (_info is not { CanChangeInheritance: true } info)
        {
            Status = "Inheritance cannot be changed on this system.";
            return;
        }
        Run(() => service.SetInheritance(path, !info.Inherits), info.Inherits ? "The parent's entries no longer flow down." : "The parent's entries flow down again.");
    }

    /// <summary>Changes the owner and group; what is left empty or unchanged is not touched.</summary>
    public void SetOwner(string owner, string group)
    {
        if (_info is not { } info)
        {
            return;
        }
        var newOwner = owner.Trim() is { Length: > 0 } typed && typed != info.Owner ? typed : null;
        var newGroup = info.Group is not null && group.Trim() is { Length: > 0 } typedGroup && typedGroup != info.Group ? typedGroup : null;
        if (newOwner is null && newGroup is null)
        {
            Status = "The owner is unchanged.";
            return;
        }
        Run(() => service.SetOwner(path, newOwner, newGroup), "Owner changed.");
    }

    public void Refuse(string why) => Status = why;

    /// <summary>On the idle passes: the list, once the latest read or write has answered.</summary>
    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        if (_workGeneration != _generation)
        {
            return;
        }
        if (work.IsFaulted)
        {
            Status = work.Exception?.GetBaseException().Message ?? "Failed.";
            return;
        }
        var info = work.Result;
        _info = info;
        Heading = $"{info.Path}   owner {info.Owner}{(info.Group is { } group ? ", group " + group : string.Empty)}"
            + (info.CanChangeInheritance ? info.Inherits ? "   inherits from its folder" : "   does not inherit" : string.Empty);
        var at = _current;
        Rows = [.. info.Entries.Select(entry => new AclRow(entry))];
        // The same entry with new rights is a new record that equals the old one: it replaces it, so the next Space starts from its rights.
        _current = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        Status = _done ?? info.Note ?? $"{info.Entries.Count} entries.";
    }

    private void Run(Action change, string? done)
    {
        var generation = ++_generation;
        _workGeneration = generation;
        _done = done;
        Status = done is null ? "Reading…" : "Writing…";
        _work = Task.Run(() =>
        {
            change();
            return service.Read(path);
        });
    }
}

/// <summary>The owner form.</summary>
public sealed class OwnerModel(string owner, string group) : ObservableModel
{
    private string _owner = owner;
    private string _group = group;

    public string Owner { get => _owner; set => Set(ref _owner, value ?? string.Empty); }

    public string Group { get => _group; set => Set(ref _group, value ?? string.Empty); }

    public static string Footer => "Enter save  Tab next  Esc cancel. Changing the owner needs root or an administrator.";
}

/// <summary>The add form: who, allow or deny, and which rights.</summary>
public sealed class AclEntryModel(IReadOnlyList<string> presets) : ObservableModel
{
    private string _principal = string.Empty;
    private AclKindChoice _kind = PermissionsModel.Kinds[0];
    private string _rights = presets.FirstOrDefault() ?? string.Empty;
    private string _error = string.Empty;

    public IReadOnlyList<string> Presets => presets;

    public string Principal { get => _principal; set => Set(ref _principal, value ?? string.Empty); }

    public AclKindChoice Kind { get => _kind; set { if (value is not null) { Set(ref _kind, value); } } }

    public string Rights { get => _rights; set { if (value is not null) { Set(ref _rights, value); } } }

    public string Error { get => _error; private set => Set(ref _error, value); }

    public static string Hint => "Windows: an account such as BUILTIN\\Users. Unix: user:name, group:name, owner, group, mask or other.";

    public static string Footer => "Enter add  Tab next  Esc cancel";

    public bool Validate()
    {
        if (_principal.Trim().Length == 0)
        {
            Error = "Type who the entry is for.";
            return false;
        }
        return true;
    }
}
