using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Controls.ScrollBar;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Localization;
using iConsole.Prompts;
using iConsole.Services;
using iTerminal.Application.Services.UsersAndGroups;

namespace iTerminal.Presentation.Dialogs.UsersAndGroups;

/// <summary>
/// The local users and groups, in a grid with a scroll bar, and the actions as buttons under it.
///
/// <list type="bullet">
/// <item>The filter box is always on screen. The arrow keys, Page Up and Page Down go to the list from it, and Enter moves to the list.</item>
/// <item>Left and Right on the list switch between users and groups; the segmented control above the filter does the same with the mouse.</item>
/// <item>Every action is a button, enabled when it applies to the selection. The letter keys and Insert and Delete work while the list has
/// the focus, so typing into the filter never runs an action.</item>
/// <item>Account changes run on a background task. The worker only stores its answer under a lock, and <see cref="OnIdle"/> applies it on
/// the UI thread, so the control tree is never touched from another thread.</item>
/// </list>
/// </summary>
public sealed class UserGroupManagerDialog : Dialog
{
    private enum Listing
    {
        Users,
        Groups,
    }

    private const int DialogWidth = 80;
    private const int DialogHeight = 26;
    private const int NameColumnWidth = 22;
    private const int ColumnSeparatorWidth = 3;
    private const int ButtonGap = 2;
    private const int ButtonPadding = 4;

    private readonly Lock _sync = new();
    private readonly ConcurrentObservableCollection<AccountRow> _rows = [];
    private readonly IUserGroupService _userGroupService;
    private readonly IPromptService _promptService;

    private readonly SegmentedControl _listingControl;
    private readonly TextBox _filterBox;
    private readonly Table<AccountRow> _table;
    private readonly ScrollBar _scrollBar;
    private readonly Label _summary;
    private readonly Label _status;
    private readonly Button _newButton;
    private readonly Button _editButton;
    private readonly Button _deleteButton;
    private readonly Button _passwordButton;
    private readonly Button _addToGroupButton;
    private readonly Button _removeFromGroupButton;
    private readonly CloseButton _closeButton;

    // Written by background tasks under _sync, applied on the UI thread in OnIdle.
    private Outcome? _outcome;
    private long _generation;

    // UI thread only.
    private IReadOnlyList<LocalUser> _users = [];
    private IReadOnlyList<LocalGroup> _groups = [];
    private Listing _listing;
    private bool _loaded;
    private bool _busy;
    private bool _statusIsError;

    public UserGroupManagerDialog(
        IUserGroupService userGroupService,
        IPromptService promptService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService)
        : base(nameof(UserGroupManagerDialog), themeService)
    {
        _userGroupService = userGroupService;
        _promptService = promptService;
        Title = UiText.Get("Dialog.UserGroupTitle", "User and group manager");

        _listingControl = new SegmentedControl(themeService)
        {
            Options = [UiText.Get("UserGroup.TabUsers", "Users"), UiText.Get("UserGroup.TabGroups", "Groups")],
        };
        _listingControl.ValueChanged += (_, _) => SetListing((Listing)_listingControl.SelectedIndex);

        _filterBox = new TextBox(beepService, dateTimeProviderService, themeService)
        {
            Label = UiText.Get("UserGroup.Filter", "Filter"),
            Placeholder = UiText.Get("UserGroup.FilterPlaceholder", "name or full name"),
        };
        _filterBox.ValueChanged += (_, _) => Rebuild(SelectedName);

        _table = new Table<AccountRow>(_rows, themeService)
        {
            ColumnSeparator = " │ ",
            EmptyText = UiText.Get("UserGroup.Loading", "Loading local accounts..."),
        };
        _scrollBar = new ScrollBar(themeService) { ScrollableModel = _table.ScrollableModel };
        _filterBox.Submitted += (_, _) => _table.SetFocus();
        _summary = new Label(string.Empty, themeService);
        _status = new Label(UiText.Get("UserGroup.Loading", "Loading local accounts..."), themeService);

        _newButton = CreateButton(UiText.Get("UserGroup.ButtonNew", "New"), () => _ = CreateAsync(), () => !_busy);
        _editButton = CreateButton(UiText.Get("UserGroup.ButtonEdit", "Edit"), () => _ = EditAsync(), () => CanActOnSelection);
        _deleteButton = CreateButton(UiText.Get("UserGroup.ButtonDelete", "Delete"), () => _ = DeleteAsync(), () => CanActOnSelection);
        _passwordButton = CreateButton(UiText.Get("UserGroup.ButtonPassword", "Password"), () => _ = SetPasswordAsync(), () => CanActOnSelectedUser);
        _addToGroupButton = CreateButton(UiText.Get("UserGroup.ButtonAddToGroup", "Add to group"), () => _ = ChangeMembershipAsync(add: true), () => CanActOnSelectedUser);
        _removeFromGroupButton = CreateButton(UiText.Get("UserGroup.ButtonRemoveFromGroup", "Remove from group"), () => _ = ChangeMembershipAsync(add: false), () => CanActOnSelectedUser);
        _closeButton = new CloseButton(themeService);

        // The list goes in first: the dialog opens on the first control it can focus, and the keys that act on the
        // selection belong to the list, not to the filter or the segmented control.
        AddControl(_table);
        AddControl(_filterBox);
        AddControl(_listingControl);
        AddControl(_scrollBar);
        AddControl(_summary);
        AddControl(_status);
        AddControl(_newButton);
        AddControl(_editButton);
        AddControl(_deleteButton);
        AddControl(_passwordButton);
        AddControl(_addToGroupButton);
        AddControl(_removeFromGroupButton);
        AddControl(_closeButton);
    }

    private sealed record Outcome(
        long Generation,
        IReadOnlyList<LocalUser>? Users,
        IReadOnlyList<LocalGroup>? Groups,
        string Message,
        bool IsError,
        bool Busy);

    /// <summary>One row of the grid: the account or group name, and the full name for a user.</summary>
    internal sealed record AccountRow(string Name, string FullName);

    private Button CreateButton(string title, Action run, Func<bool> enabled) =>
        new(title, new ActionCommand(title, run, enabled), ThemeService);

    private string? SelectedName => _table.SelectedRow?.Name;

    private bool CanActOnSelection => !_busy && _table.SelectedRow is not null;

    private bool CanActOnSelectedUser => CanActOnSelection && _listing == Listing.Users;

    public override Task ShowAsync()
    {
        _generation++;
        _listing = Listing.Users;
        _listingControl.SelectedIndex = 0;
        _filterBox.Text = string.Empty;
        _loaded = false;
        _busy = true;
        SetStatus(UiText.Get("UserGroup.Loading", "Loading local accounts..."), isError: false);
        StartLoad(_generation);
        ConfigureColumns();
        return base.ShowAsync();
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            CenterInParent(new Size(DialogWidth, DialogHeight));
        }

        int width = (int)ViewSize.Width;
        int height = (int)ViewSize.Height;
        int tableRows = Math.Max(2, height - 9);

        _listingControl.Position = new Position(1, 1);
        _listingControl.ViewSize = new Size(24, 1);

        _summary.Position = new Position(27, 1);
        _summary.ViewSize = new Size(Math.Max(1, width - 28), 1);

        _filterBox.Position = new Position(1, 2);
        _filterBox.ViewSize = new Size(Math.Max(1, width - 2), 1);
        _filterBox.ScrollableModel.ViewSize = _filterBox.ViewSize;

        // The table runs from the header row (3) down to the row above the status line; the scroll bar sits on the frame.
        _table.Position = new Position(1, 3);
        _table.ViewSize = new Size(Math.Max(1, width - 2), tableRows);
        _table.ScrollableModel.ViewSize = new Size(_table.ViewSize.Width, Math.Max(1, tableRows - 1));
        ConfigureColumns();

        _scrollBar.Position = new Position(width - 1, 3);
        _scrollBar.ViewSize = new Size(1, tableRows);

        _status.Position = new Position(1, height - 6);
        _status.ViewSize = new Size(Math.Max(1, width - 2), 1);

        LayoutButtons(height - 5, _newButton, _editButton, _deleteButton, _passwordButton);
        LayoutButtons(height - 4, _addToGroupButton, _removeFromGroupButton);

        _closeButton.Position = new Position(1, height - 2);
        _closeButton.ViewSize = new Size(Math.Max(1, width - 2), 1);

        base.OnInitializeLayout();
    }

    /// <summary>Lays the buttons out left to right, each as wide as its title, on one row.</summary>
    private static void LayoutButtons(int row, params Button[] buttons)
    {
        int x = 1;
        foreach (Button button in buttons)
        {
            button.Position = new Position(x, row);
            int width = button.Title.Length + ButtonPadding;
            button.ViewSize = new Size(width, 1);
            x += width + ButtonGap;
        }
    }

    /// <summary>
    /// The name column is a fixed width and the full name takes what is left; a group has only a name, so its one column
    /// takes the whole width.
    /// </summary>
    private void ConfigureColumns()
    {
        int width = Math.Max(1, (int)_table.ViewSize.Width);
        _table.Columns.Clear();
        if (_listing == Listing.Users)
        {
            _table.Columns.Add(new ColumnDefinition<AccountRow>(UiText.Get("UserGroup.ColumnName", "Name"), NameColumnWidth, row => row.Name));
            _table.Columns.Add(new ColumnDefinition<AccountRow>(
                UiText.Get("UserGroup.ColumnFullName", "Full name"),
                Math.Max(4, width - NameColumnWidth - ColumnSeparatorWidth),
                row => row.FullName));
        }
        else
        {
            _table.Columns.Add(new ColumnDefinition<AccountRow>(UiText.Get("UserGroup.ColumnGroup", "Group"), width, row => row.Name));
        }
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Type", UiText.Get("UserGroup.HintFilter", "Filter the list"));
        yield return ("Left/Right", UiText.Get("UserGroup.HintSwitch", "Switch between users and groups"));
        yield return ("N / Ins", UiText.Get("UserGroup.HintAdd", "Add a user or group"));
        yield return ("E", UiText.Get("UserGroup.HintEdit", "Edit the selected user or group"));
        yield return ("D / Del", UiText.Get("UserGroup.HintDelete", "Delete the selected account or group"));
        if (_listing == Listing.Users)
        {
            yield return ("P", UiText.Get("UserGroup.HintPassword", "Set the user's password"));
            yield return ("A/R", UiText.Get("UserGroup.HintMembership", "Add or remove group membership"));
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // From the filter, the arrows and paging reach the list, and the rest of the keys are typed into the filter.
        if (_filterBox.IsFocused && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await _table.HandleKeyEventAsync(keyEvent);
        }

        if (_table.IsFocused && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.LeftArrow:
                case ConsoleKey.RightArrow:
                    SetListing(_listing == Listing.Users ? Listing.Groups : Listing.Users);
                    return true;
                case ConsoleKey.Insert:
                    if (!_busy) _ = CreateAsync();
                    return true;
                case ConsoleKey.Delete:
                    if (CanActOnSelection) _ = DeleteAsync();
                    return true;
            }

            switch (char.ToLowerInvariant(keyEvent.KeyChar))
            {
                case 'n':
                    if (!_busy) _ = CreateAsync();
                    return true;
                case 'e':
                    if (CanActOnSelection) _ = EditAsync();
                    return true;
                case 'd':
                    if (CanActOnSelection) _ = DeleteAsync();
                    return true;
                case 'p':
                    if (CanActOnSelectedUser) _ = SetPasswordAsync();
                    return true;
                case 'a':
                    if (CanActOnSelectedUser) _ = ChangeMembershipAsync(add: true);
                    return true;
                case 'r':
                    if (CanActOnSelectedUser) _ = ChangeMembershipAsync(add: false);
                    return true;
            }
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Shows users or groups. The filter starts again, because a name that matched a user rarely matches a group.</summary>
    private void SetListing(Listing listing)
    {
        if (_listing == listing)
        {
            return;
        }

        _listing = listing;
        if (_listingControl.SelectedIndex != (int)listing)
        {
            _listingControl.SelectedIndex = (int)listing;
        }

        ConfigureColumns();
        _table.ScrollableModel.CursorPosition.Y = 0;
        _filterBox.Text = string.Empty;
        Rebuild(keepName: null);
    }

    /// <summary>
    /// Fills the grid from the lists for the current listing and filter. The cursor stays on the same account when it is
    /// still listed, and otherwise keeps its row number, clamped.
    /// </summary>
    private void Rebuild(string? keepName)
    {
        string filter = _filterBox.Text;
        List<AccountRow> shown;
        int total;
        if (_listing == Listing.Users)
        {
            shown = _users.Where(user => Matches(filter, user.Name, user.FullName)).Select(user => new AccountRow(user.Name, user.FullName)).ToList();
            total = _users.Count;
        }
        else
        {
            shown = _groups.Where(group => Matches(filter, group.Name)).Select(group => new AccountRow(group.Name, string.Empty)).ToList();
            total = _groups.Count;
        }

        int cursor = _table.CursorRow;
        _rows.ReplaceAll(shown);

        int found = keepName is null ? -1 : shown.FindIndex(row => row.Name == keepName);
        _table.ScrollableModel.CursorPosition.Y = found >= 0 ? found : Math.Clamp(cursor, 0, Math.Max(0, shown.Count - 1));
        _table.ScrollableModel.ScrollToVisible();

        _table.EmptyText = EmptyText(filter);
        _summary.Text = string.Format(UiText.Get("UserGroup.Shown", "{0} of {1} shown"), shown.Count, total);
    }

    private string EmptyText(string filter)
    {
        if (!_loaded)
        {
            return UiText.Get("UserGroup.Loading", "Loading local accounts...");
        }

        if (filter.Length > 0)
        {
            return UiText.Get("UserGroup.NoMatches", "No accounts match the filter.");
        }

        return _listing == Listing.Users
            ? UiText.Get("UserGroup.NoUsers", "No local users.")
            : UiText.Get("UserGroup.NoGroups", "No local groups.");
    }

    private static bool Matches(string filter, params string[] values) =>
        filter.Length == 0 || values.Any(value => value.Contains(filter, StringComparison.OrdinalIgnoreCase));

    private async Task CreateAsync()
    {
        if (_listing == Listing.Groups)
        {
            string? groupName = await AskText(UiText.Get("UserGroup.GroupName", "Group name"));
            if (groupName is not null)
            {
                StartOperation(() => _userGroupService.CreateGroupAsync(groupName));
            }
            return;
        }

        string? name = await AskText(UiText.Get("UserGroup.UserName", "User name"));
        if (name is null) return;
        string? fullName = await AskText(UiText.Get("UserGroup.FullName", "Full name"));
        if (fullName is null) return;
        string? password = await AskPassword();
        if (password is not null)
        {
            StartOperation(() => _userGroupService.CreateUserAsync(name, fullName, password));
        }
    }

    /// <summary>Edits the full name of the selected user, or renames the selected group.</summary>
    private async Task EditAsync()
    {
        if (SelectedName is not { } name) return;
        if (_listing == Listing.Users)
        {
            string fullName = _table.SelectedRow?.FullName ?? string.Empty;
            string? newFullName = await AskText(string.Format(UiText.Get("UserGroup.EditFullName", "Full name for {0}"), fullName), fullName);
            if (newFullName is not null)
            {
                StartOperation(() => _userGroupService.UpdateUserAsync(name, newFullName));
            }
            return;
        }

        string? newName = await AskText(string.Format(UiText.Get("UserGroup.RenameGroup", "New name for {0}"), name));
        if (newName is not null)
        {
            StartOperation(() => _userGroupService.RenameGroupAsync(name, newName));
        }
    }

    private async Task SetPasswordAsync()
    {
        if (SelectedName is not { } name) return;
        string? password = await AskPassword();
        if (password is not null)
        {
            StartOperation(() => _userGroupService.SetPasswordAsync(name, password));
        }
    }

    private async Task ChangeMembershipAsync(bool add)
    {
        if (SelectedName is not { } name) return;
        string? groupName = await AskText(UiText.Get("UserGroup.GroupName", "Group name"));
        if (groupName is null) return;
        StartOperation(() => add
            ? _userGroupService.AddMemberAsync(name, groupName)
            : _userGroupService.RemoveMemberAsync(name, groupName));
    }

    private async Task DeleteAsync()
    {
        if (SelectedName is not { } name) return;

        Listing listing = _listing;
        bool? confirmed = await _promptService.ConfirmAsync(new ConfirmationPrompt(
            string.Format(UiText.Get("UserGroup.DeleteConfirm", "Delete {0} \"{1}\"?"), listing == Listing.Users ? "user" : "group", name)));
        if (confirmed != true) return;

        StartOperation(() => listing == Listing.Users
            ? _userGroupService.DeleteUserAsync(name)
            : _userGroupService.DeleteGroupAsync(name));
    }

    private Task<string?> AskText(string question, string? defaultValue = null)
    {
        TextPrompt<string> prompt = new(question) { DefaultValue = defaultValue };
        prompt.Validate(value => value.Any(char.IsControl) ? UiText.Get("UserGroup.InvalidText", "Control characters are not allowed.") : null);
        return _promptService.AskAsync(prompt);
    }

    private Task<string?> AskPassword()
    {
        TextPrompt<string> prompt = new(UiText.Get("UserGroup.Password", "Password")) { IsSecret = true };
        prompt.Validate(value => value.Any(c => c is '\r' or '\n' or '\0')
            ? UiText.Get("UserGroup.InvalidPassword", "Password must not contain a line break.")
            : null);
        return _promptService.AskAsync(prompt);
    }

    private void StartLoad(long generation)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                IReadOnlyList<LocalUser> users = await _userGroupService.ListUsersAsync();
                IReadOnlyList<LocalGroup> groups = await _userGroupService.ListGroupsAsync();
                Park(new Outcome(generation, users, groups, string.Empty, false, false));
            }
            catch (Exception exception)
            {
                Park(new Outcome(generation, null, null, exception.Message, true, false));
            }
        });
    }

    private void StartOperation(Func<Task<UserGroupActionResult>> operation)
    {
        long generation = _generation;
        Park(new Outcome(generation, null, null, UiText.Get("UserGroup.Working", "Applying account change..."), false, true));
        _ = Task.Run(async () =>
        {
            try
            {
                UserGroupActionResult result = await operation();
                IReadOnlyList<LocalUser>? users = null;
                IReadOnlyList<LocalGroup>? groups = null;
                if (result.Success)
                {
                    users = await _userGroupService.ListUsersAsync();
                    groups = await _userGroupService.ListGroupsAsync();
                }
                Park(new Outcome(generation, users, groups, result.Message, !result.Success, false));
            }
            catch (Exception exception)
            {
                Park(new Outcome(generation, null, null, exception.Message, true, false));
            }
        });
    }

    private void Park(Outcome outcome)
    {
        lock (_sync)
        {
            _outcome = outcome;
        }
    }

    public override void OnIdle()
    {
        base.OnIdle();
        Outcome? outcome;
        lock (_sync)
        {
            outcome = _outcome;
            _outcome = null;
        }

        if (outcome is null || outcome.Generation != _generation)
        {
            return;
        }

        string? keep = SelectedName;
        if (outcome.Users is not null)
        {
            _users = outcome.Users;
            _loaded = true;
        }

        if (outcome.Groups is not null)
        {
            _groups = outcome.Groups;
        }

        _busy = outcome.Busy;
        SetStatus(outcome.Message, outcome.IsError);
        Rebuild(keep);
    }

    private void SetStatus(string text, bool isError)
    {
        _statusIsError = isError;
        _status.Text = text;
        _status.ForegroundColor = isError ? ThemeService.CurrentColorScheme.Error : ThemeService.CurrentColorScheme.Foreground;
    }

    /// <summary>The account rows, for a test to read.</summary>
    internal IReadOnlyList<AccountRow> RowsForTest => [.. _rows.AsSnapshot()];
    internal void ApplyPendingForTest() => OnIdle();
    internal bool IsBusyForTest => _busy;
    internal bool IsShowingGroupsForTest => _listing == Listing.Groups;
    internal bool StatusIsErrorForTest => _statusIsError;
    internal string StatusForTest => _status.Text;
    internal string SummaryForTest => _summary.Text;
    internal TextBox FilterBoxForTest => _filterBox;
    internal Table<AccountRow> TableForTest => _table;
    internal IReadOnlyList<LocalUser> VisibleUsersForTest() => _users.Where(user => Matches(_filterBox.Text, user.Name, user.FullName)).ToArray();
    internal IReadOnlyList<LocalGroup> VisibleGroupsForTest() => _groups.Where(group => Matches(_filterBox.Text, group.Name)).ToArray();
    internal Button ButtonForTest(string title) => new[]
    {
        _newButton, _editButton, _deleteButton, _passwordButton, _addToGroupButton, _removeFromGroupButton,
    }.Single(button => button.Title == title);

    /// <summary>A button's command: it runs on the UI thread and never blocks it, and it is enabled only when <paramref name="enabled"/> says so.</summary>
    private sealed class ActionCommand(string title, Action run, Func<bool> enabled) : Command
    {
        public override string Title => title;

        public override bool CanExecute() => enabled();

        public override Task ExecuteAsync(object? args)
        {
            run();
            return Task.CompletedTask;
        }
    }
}
