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
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Controls;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The local users and groups: listed, filtered, and created, edited and deleted through prompts. Its layout is in <c>UsersAndGroupsDialog.xaml</c>.</summary>
public sealed partial class UsersAndGroupsDialog : XamlDialog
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
    private readonly IUserGroupService _userGroupService;
    private readonly IPromptService _promptService;

    private readonly Button _newButton;
    private readonly Button _editButton;
    private readonly Button _deleteButton;
    private readonly Button _passwordButton;
    private readonly Button _addToGroupButton;
    private readonly Button _removeFromGroupButton;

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

    public UsersAndGroupsDialog(IThemeService themeService, IServiceProvider services, IUserGroupService userGroupService, IPromptService promptService)
        : base(UiText.Get("Dialog.UserGroupTitle", "User and group manager"), themeService)
    {
        _userGroupService = userGroupService;
        _promptService = promptService;
        InitializeComponent(services);
        Listings.Options = [UiText.Get("UserGroup.TabUsers", "Users"), UiText.Get("UserGroup.TabGroups", "Groups")];
        Listings.ValueChanged += (_, _) => SetListing((Listing)Listings.SelectedIndex);
        FilterBox.Label = UiText.Get("UserGroup.Filter", "Filter");
        FilterBox.Placeholder = UiText.Get("UserGroup.FilterPlaceholder", "name or full name");
        Accounts.ColumnSeparator = " │ ";
        Accounts.EmptyText = UiText.Get("UserGroup.Loading", "Loading local accounts...");
        Bar.ScrollableModel = Accounts.ScrollableModel;
        StatusLabel.Text = UiText.Get("UserGroup.Loading", "Loading local accounts...");
        FilterBox.ValueChanged += (_, _) => Rebuild(SelectedName);

        FilterBox.Submitted += (_, _) => Accounts.SetFocus();

        _newButton = CreateButton(UiText.Get("UserGroup.ButtonNew", "New"), () => _ = CreateAsync(), () => !_busy);
        _editButton = CreateButton(UiText.Get("UserGroup.ButtonEdit", "Edit"), () => _ = EditAsync(), () => CanActOnSelection);
        _deleteButton = CreateButton(UiText.Get("UserGroup.ButtonDelete", "Delete"), () => _ = DeleteAsync(), () => CanActOnSelection);
        _passwordButton = CreateButton(UiText.Get("UserGroup.ButtonPassword", "Password"), () => _ = SetPasswordAsync(), () => CanActOnSelectedUser);
        _addToGroupButton = CreateButton(UiText.Get("UserGroup.ButtonAddToGroup", "Add to group"), () => _ = ChangeMembershipAsync(add: true), () => CanActOnSelectedUser);
        _removeFromGroupButton = CreateButton(UiText.Get("UserGroup.ButtonRemoveFromGroup", "Remove from group"), () => _ = ChangeMembershipAsync(add: false), () => CanActOnSelectedUser);

        // The list goes in first: the dialog opens on the first control it can focus, and the keys that act on the
        // selection belong to the list, not to the filter or the segmented control.
        Board.Add(_newButton);
        Board.Add(_editButton);
        Board.Add(_deleteButton);
        Board.Add(_passwordButton);
        Board.Add(_addToGroupButton);
        Board.Add(_removeFromGroupButton);
    }

    protected override IControl? InitialFocus => Accounts;

    protected override Size? PreferredSize => new Size(DialogWidth, DialogHeight);


    private sealed record Outcome(
        long Generation,
        IReadOnlyList<LocalUser>? Users,
        IReadOnlyList<LocalGroup>? Groups,
        string Message,
        bool IsError,
        bool Busy);

    public sealed record AccountRow(string Name, string FullName);

    private Button CreateButton(string title, Action run, Func<bool> enabled) =>
        new(title, new ActionCommand(title, run, enabled), ThemeService);

    private string? SelectedName => Accounts.SelectedRow?.Name;

    private bool CanActOnSelection => !_busy && Accounts.SelectedRow is not null;

    private bool CanActOnSelectedUser => CanActOnSelection && _listing == Listing.Users;

    public override Task ShowAsync()
    {
        _generation++;
        _listing = Listing.Users;
        Listings.SelectedIndex = 0;
        FilterBox.Text = string.Empty;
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

        Surface.Place(Listings, 1, 1, 24, 1);

        Surface.Place(SummaryLabel, 27, 1, Math.Max(1, width - 28), 1);

        Surface.Place(FilterBox, 1, 2, Math.Max(1, width - 2), 1);
        FilterBox.ScrollableModel.ViewSize = FilterBox.ViewSize;

        // The table runs from the header row (3) down to the row above the status line; the scroll bar sits on the frame.
        Surface.Place(Accounts, 1, 3, Math.Max(1, width - 2), tableRows);
        Accounts.ScrollableModel.ViewSize = new Size(Accounts.ViewSize.Width, Math.Max(1, tableRows - 1));
        ConfigureColumns();

        Surface.Place(Bar, width - 1, 3, 1, tableRows);

        Surface.Place(StatusLabel, 1, height - 6, Math.Max(1, width - 2), 1);

        LayoutButtons(height - 5, _newButton, _editButton, _deleteButton, _passwordButton);
        LayoutButtons(height - 4, _addToGroupButton, _removeFromGroupButton);

        Surface.Place(Done, 1, height - 2, Math.Max(1, width - 2), 1);

        base.OnInitializeLayout();
    }

    private static void LayoutButtons(int row, params Button[] buttons)
    {
        int x = 1;
        foreach (Button button in buttons)
        {
            int width = button.Title.Length + ButtonPadding;
            Surface.Place(button, x, row, width, 1);
            x += width + ButtonGap;
        }
    }

    private void ConfigureColumns()
    {
        int width = Math.Max(1, (int)Accounts.ViewSize.Width);
        Accounts.Columns.Clear();
        if (_listing == Listing.Users)
        {
            Accounts.Columns.Add(new ColumnDefinition<AccountRow>(UiText.Get("UserGroup.ColumnName", "Name"), NameColumnWidth, row => row.Name));
            Accounts.Columns.Add(new ColumnDefinition<AccountRow>(
                UiText.Get("UserGroup.ColumnFullName", "Full name"),
                Math.Max(4, width - NameColumnWidth - ColumnSeparatorWidth),
                row => row.FullName));
        }
        else
        {
            Accounts.Columns.Add(new ColumnDefinition<AccountRow>(UiText.Get("UserGroup.ColumnGroup", "Group"), width, row => row.Name));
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
        if (FilterBox.IsFocused && keyEvent.ConsoleKey is ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return await Accounts.HandleKeyEventAsync(keyEvent);
        }

        if (Accounts.IsFocused && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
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

    private void SetListing(Listing listing)
    {
        if (_listing == listing)
        {
            return;
        }

        _listing = listing;
        if (Listings.SelectedIndex != (int)listing)
        {
            Listings.SelectedIndex = (int)listing;
        }

        ConfigureColumns();
        Accounts.ScrollableModel.CursorPosition.Y = 0;
        FilterBox.Text = string.Empty;
        Rebuild(keepName: null);
    }

    private void Rebuild(string? keepName)
    {
        string filter = FilterBox.Text;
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

        int cursor = Accounts.CursorRow;
        Accounts.Rows.ReplaceAll(shown);

        int found = keepName is null ? -1 : shown.FindIndex(row => row.Name == keepName);
        Accounts.ScrollableModel.CursorPosition.Y = found >= 0 ? found : Math.Clamp(cursor, 0, Math.Max(0, shown.Count - 1));
        Accounts.ScrollableModel.ScrollToVisible();

        Accounts.EmptyText = EmptyText(filter);
        SummaryLabel.Text = string.Format(UiText.Get("UserGroup.Shown", "{0} of {1} shown"), shown.Count, total);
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

    private async Task EditAsync()
    {
        if (SelectedName is not { } name) return;
        if (_listing == Listing.Users)
        {
            string fullName = Accounts.SelectedRow?.FullName ?? string.Empty;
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
        StatusLabel.Text = text;
        StatusLabel.ForegroundColor = isError ? ThemeService.CurrentColorScheme.Error : ThemeService.CurrentColorScheme.Foreground;
    }

    internal Button ButtonForTest(string title) => new[]
    {
        _newButton, _editButton, _deleteButton, _passwordButton, _addToGroupButton, _removeFromGroupButton,
    }.Single(button => button.Title == title);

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
