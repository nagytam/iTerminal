using iTerminal.Application.Services.UsersAndGroups;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A user or a group.</summary>
public sealed record AccountRow(string Name, string FullName)
{
    public override string ToString() => FullName.Length > 0 ? $"{Name,-24} {FullName}" : Name;
}

/// <summary>What the boxes are being filled in for.</summary>
public enum AccountEntry
{
    None,
    Add,
    Edit,
    Password,
    AddMember,
    RemoveMember,
}

/// <summary>
/// The local users and groups. Left/Right switch between them, N adds, E edits, Del asks and deletes, P sets a password, A and R add the
/// user to a group and take them out of it. What a change needs is typed in the boxes and Enter makes it; every call runs on its own task.
/// </summary>
public sealed class UsersAndGroupsModel : ObservableModel
{
    public const string Footer = "←/→ switch  N add  E edit  Del delete  P password  A/R join/leave";

    private readonly IUserGroupService _service;
    private IReadOnlyList<AccountRow> _rows = [];
    private AccountRow? _current;
    private bool _groups;
    private string? _select;
    private AccountEntry _entry;
    private string _name = string.Empty;
    private string _fullName = string.Empty;
    private string _group = string.Empty;
    private string _status = string.Empty;
    private AccountRow? _deleting;
    private Task<IReadOnlyList<AccountRow>>? _listing;
    private Task<UserGroupActionResult>? _change;
    private string? _result;

    public UsersAndGroupsModel(IUserGroupService service)
    {
        _service = service;
        Read();
    }

    public string Heading => _groups ? " Users  [Groups]" : "[Users]  Groups";

    public IReadOnlyList<AccountRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public AccountRow? Current { get => _current; set => Set(ref _current, value); }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string FullName { get => _fullName; set => Set(ref _fullName, value); }

    public string Group { get => _group; set => Set(ref _group, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _deleting is not null;

    public AccountEntry Entry => _entry;

    public void Switch()
    {
        _groups = !_groups;
        _entry = AccountEntry.None;
        _current = null;
        OnPropertyChanged(nameof(Heading));
        Status = string.Empty;
        Rows = [];
        Read();
    }

    /// <summary>Starts an entry; false when it does not apply to what is shown.</summary>
    public bool Begin(AccountEntry entry)
    {
        if (entry != AccountEntry.Add && (_current is null || (_groups && entry != AccountEntry.Edit)))
        {
            return false;
        }
        _entry = entry;
        Name = entry == AccountEntry.Add ? string.Empty : _current!.Name;
        FullName = entry == AccountEntry.Edit ? _current!.FullName : string.Empty;
        Group = string.Empty;
        Status = entry switch
        {
            AccountEntry.Add => _groups ? "Name of the new group, then Enter." : "Name, full name and password, then Enter.",
            AccountEntry.Edit => _groups ? "The group's new name, then Enter." : "The full name, then Enter.",
            AccountEntry.Password => "The new password, then Enter.",
            AccountEntry.AddMember => "The group to join, then Enter.",
            _ => "The group to leave, then Enter.",
        };
        return true;
    }

    public void Cancel()
    {
        _entry = AccountEntry.None;
        Status = string.Empty;
    }

    /// <summary>Enter in a box; the password comes from its box, which is not bound.</summary>
    public void Submit(string password)
    {
        var (entry, name, fullName, group, current) = (_entry, _name.Trim(), _fullName.Trim(), _group.Trim(), _current);
        Func<Task<UserGroupActionResult>>? change = entry switch
        {
            AccountEntry.Add when name.Length > 0 && _groups => () => _service.CreateGroupAsync(name),
            AccountEntry.Add when name.Length > 0 => () => _service.CreateUserAsync(name, fullName, password),
            AccountEntry.Edit when _groups && name.Length > 0 => () => _service.RenameGroupAsync(current!.Name, name),
            AccountEntry.Edit when !_groups => () => _service.UpdateUserAsync(current!.Name, fullName),
            AccountEntry.Password when password.Length > 0 => () => _service.SetPasswordAsync(current!.Name, password),
            AccountEntry.AddMember when group.Length > 0 => () => _service.AddMemberAsync(current!.Name, group),
            AccountEntry.RemoveMember when group.Length > 0 => () => _service.RemoveMemberAsync(current!.Name, group),
            _ => null,
        };
        if (change is null)
        {
            Status = entry == AccountEntry.None ? string.Empty : "Fill in the box first.";
            return;
        }
        _entry = AccountEntry.None;
        // The row just added or renamed is the one the cursor lands on.
        _select = entry == AccountEntry.Add || (entry == AccountEntry.Edit && _groups) ? name : null;
        Apply(change);
    }

    public void AskDelete()
    {
        if (_current is { } row)
        {
            _deleting = row;
            Status = $"Delete the {(_groups ? "group" : "user")} {row.Name}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_deleting is not { } row)
        {
            return;
        }
        _deleting = null;
        Status = string.Empty;
        if (yes)
        {
            var groups = _groups;
            Apply(() => groups ? _service.DeleteGroupAsync(row.Name) : _service.DeleteUserAsync(row.Name));
        }
    }

    public void Read()
    {
        var groups = _groups;
        _listing = Task.Run<IReadOnlyList<AccountRow>>(async () => groups
            ? [.. (await _service.ListGroupsAsync()).Select(group => new AccountRow(group.Name, string.Empty))]
            : [.. (await _service.ListUsersAsync()).Select(user => new AccountRow(user.Name, user.FullName))]);
    }

    public void Tick()
    {
        if (_change is { IsCompleted: true } changed)
        {
            _change = null;
            // Said once the list shows the change: until then the cursor is still on the row it was on.
            _result = changed.IsFaulted ? changed.Exception!.GetBaseException().Message : changed.Result.Message;
            Read();
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsFaulted)
            {
                Status = listed.Exception!.GetBaseException().Message;
                return;
            }
            var keep = _select ?? _current?.Name;
            _select = null;
            Rows = listed.Result;
            _current = Rows.FirstOrDefault(row => row.Name == keep) ?? Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
            if (_result is { } result)
            {
                _result = null;
                Status = result;
            }
        }
    }

    private void Apply(Func<Task<UserGroupActionResult>> change)
    {
        if (_change is null)
        {
            Status = "Working…";
            _change = Task.Run(change);
        }
    }
}
