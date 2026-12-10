using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Application.Services.SoftwareUpdates;

namespace iTerminal.Presentation.Dialogs.SoftwareUpdates;

/// <summary>
/// The operating system's pending updates: Windows Update on Windows, the package manager's upgrades on Linux. The list
/// is read when the dialog opens and on F5; Enter (or Install updates) installs them all through the system's own tool.
/// Every service call runs on a background task and the dialog only reads its snapshot on the UI thread, so the keys
/// never wait for the update source.
/// </summary>
public class SoftwareUpdatesDialog : Dialog
{
    private const int PreferredWidth = 80;
    private const int PreferredHeight = 20;
    private const int MinimumHeight = 10;
    private const int ListTop = 3;

    /// <summary>What the dialog shows, replaced whole by every background step so a reader never sees half of a change.</summary>
    private sealed record State(
        bool Checking,
        bool Installing,
        string Headline,
        string RestartNote,
        IReadOnlyList<SoftwareUpdate> Updates,
        IReadOnlyList<DeferredUpdate> Deferred,
        string Result,
        bool ResultIsError);

    private sealed class UpdateListBox : ListBox<SoftwareUpdate>
    {
        public UpdateListBox(IListBoxModel<SoftwareUpdate> listModel, IThemeService themeService)
            : base(listModel, themeService)
        {
            ListModel.TransformItem = TransformUpdate;
        }

        private ListItem<SoftwareUpdate> TransformUpdate(SoftwareUpdate update, CancellationToken cancellationToken) =>
            new(update) { Value = $" {FormatRow(update)}", IsEnabled = true };
    }

    private readonly ISoftwareUpdateService _service;
    private readonly ConcurrentObservableCollection<SoftwareUpdate> _items = new();
    private readonly UpdateListBox _listBox;
    private readonly Button _installButton;
    private readonly Button _checkButton;
    private readonly Lock _stateLock = new();
    private State _state;
    private State _shown;
    private int _generation;

    public SoftwareUpdatesDialog(ISoftwareUpdateService service, IThemeService themeService)
        : base(nameof(SoftwareUpdatesDialog), themeService)
    {
        _service = service;
        Title = UiText.Get("Dialog.SoftwareUpdates", "Software updates");
        _state = new State(false, false, string.Empty, string.Empty, [], [], string.Empty, false);
        _shown = _state;

        _listBox = new UpdateListBox(new ListBoxModel<SoftwareUpdate>(_items), themeService);
        var installCommand = new InstallCommand();
        var checkCommand = new CheckCommand();
        AddCommand(installCommand);
        AddCommand(checkCommand);
        _installButton = new Button(UiText.Get("Button.InstallUpdates", "Install updates"), installCommand, themeService);
        _checkButton = new Button(UiText.Get("SoftwareUpdates.CheckAgain", "Check again"), checkCommand, themeService);
        AddControl(_listBox);
        AddControl(_installButton);
        AddControl(_checkButton);
    }

    /// <summary>The check started last. Nothing waits on it; it exists so a test can.</summary>
    public Task CheckTask { get; private set; } = Task.CompletedTask;

    /// <summary>The install started last, if any. Nothing waits on it; it exists so a test can.</summary>
    public Task InstallTask { get; private set; } = Task.CompletedTask;

    /// <summary>The updates the dialog shows now.</summary>
    public IReadOnlyList<SoftwareUpdate> Updates => _shown.Updates;

    /// <summary>Whether a check or an install is running.</summary>
    public bool IsBusy => _shown.Checking || _shown.Installing;

    /// <summary>The line under the title: what the last check found.</summary>
    public string Headline => _shown.Headline;

    /// <summary>The result of the last install, or the line that says one is running.</summary>
    public string Result => _shown.Result;

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        StartCheck();
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            int width = (int)Math.Max(30, Math.Min(PreferredWidth, Parent.ViewSize.Width));
            int height = (int)Math.Max(MinimumHeight, Math.Min(PreferredHeight, Parent.ViewSize.Height));
            CenterInParent(new Size(width, height));
        }

        int inner = (int)ViewSize.Width - 2;
        int bottom = (int)ViewSize.Height - 2;
        int listHeight = Math.Max(1, bottom - 4 - ListTop + 1);
        _listBox.Position = new Position(1, ListTop);
        _listBox.ViewSize = new Size(Math.Max(1, inner), listHeight);

        _installButton.Position = new Position(2, bottom);
        _installButton.ViewSize = new Size(_installButton.Title.Length + 4, 1);
        _checkButton.Position = new Position((int)(2 + _installButton.ViewSize.Width + 2), bottom);
        _checkButton.ViewSize = new Size(_checkButton.Title.Length + 4, 1);

        base.OnInitializeLayout();
    }

    /// <summary>
    /// Applies what the background steps published. Runs on the UI thread, so the list model is only touched here; a
    /// change of snapshot repaints the dialog at once.
    /// </summary>
    public override void OnIdle()
    {
        // The snapshot goes in before the base runs: the list model rebuilds its rows on its own idle pass, and
        // a rebuild that comes first would show the rows one idle late.
        ApplySnapshot();
        base.OnIdle();
    }

    private void ApplySnapshot()
    {
        State latest;
        lock (_stateLock)
        {
            latest = _state;
        }

        if (ReferenceEquals(latest, _shown))
        {
            return;
        }

        bool updatesChanged = !ReferenceEquals(latest.Updates, _shown.Updates);
        _shown = latest;
        if (updatesChanged)
        {
            _items.ReplaceAll([.. latest.Updates]);
        }

        _listBox.EmptyText = latest.Checking
            ? UiText.Get("SoftwareUpdates.Checking", "Checking for updates…")
            : UiText.Get("SoftwareUpdates.NoUpdates", "No updates are waiting.");
        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("SoftwareUpdates.HintInstall", "Install the updates"));
        yield return ("F5", UiText.Get("SoftwareUpdates.HintCheck", "Check again"));
        yield return ("Esc", UiText.Get("Common.Close", "Close"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
        {
            #pragma warning disable S6966 // Install starts the installation on its own task, so the key handler returns at once.
            Install();
            #pragma warning restore S6966
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.F5 && plain)
        {
            StartCheck();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Reads the pending updates again on a background task. A check overtaken by a newer one is dropped.</summary>
    public void StartCheck()
    {
        if (!_service.IsSupported)
        {
            Publish(state => state with { Headline = UiText.Get("SoftwareUpdates.Unsupported", "No supported update service was found on this system.") });
            return;
        }

        int generation;
        lock (_stateLock)
        {
            if (_state.Installing)
            {
                return;
            }

            generation = Interlocked.Increment(ref _generation);
        }

        Publish(state => state with
        {
            Checking = true,
            Headline = string.Format(UiText.Get("SoftwareUpdates.CheckingFrom", "Checking {0} for updates…"), _service.DisplayName),
            Updates = [],
            Deferred = [],
        });
        CheckTask = Task.Run(() => CheckAsync(generation));
    }

    /// <summary>Installs every update listed. Does nothing while a check or an install runs, or when nothing is listed.</summary>
    public void Install()
    {
        lock (_stateLock)
        {
            if (_state.Checking || _state.Installing || _state.Updates.Count == 0 || !_service.IsSupported)
            {
                return;
            }
        }

        InstallTask = Task.Run(InstallAsync);
    }

    private async Task CheckAsync(int generation)
    {
        SoftwareUpdateCheck check;
        try
        {
            check = await _service.CheckAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            check = SoftwareUpdateCheck.Fail(exception.Message);
        }

        lock (_stateLock)
        {
            if (generation != _generation)
            {
                return;
            }

            _state = _state with
            {
                Checking = false,
                Headline = HeadlineFor(_service.DisplayName, check),
                RestartNote = check.RestartPending ? UiText.Get("SoftwareUpdates.RestartPending", "A restart is needed to finish the updates already installed.") : string.Empty,
                Updates = check.Updates,
                Deferred = check.Deferred,
            };
        }
    }

    private async Task InstallAsync()
    {
        Publish(state => state with
        {
            Installing = true,
            Result = string.Format(UiText.Get("SoftwareUpdates.Installing", "Installing with {0}…"), _service.DisplayName),
            ResultIsError = false,
        });

        SoftwareUpdateResult result;
        try
        {
            result = await _service.InstallAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            result = new SoftwareUpdateResult(false, exception.Message);
        }

        Publish(state => state with { Installing = false, Result = result.Message, ResultIsError = !result.Success });

        // A finished install on the terminal changed the list: read it again. A started one has not finished yet.
        if (_service.InstallFinishesInline)
        {
            StartCheck();
        }
    }

    private void Publish(Func<State, State> change)
    {
        lock (_stateLock)
        {
            _state = change(_state);
        }
    }

    /// <summary>The line under the title for a finished check.</summary>
    internal static string HeadlineFor(string displayName, SoftwareUpdateCheck check)
    {
        if (!check.Success)
        {
            return string.Format(UiText.Get("SoftwareUpdates.CheckFailed", "The check failed: {0}"), check.Error);
        }

        return check.Updates.Count == 0
            ? string.Format(UiText.Get("SoftwareUpdates.UpToDate", "{0}: the system is up to date."), displayName)
            : string.Format(UiText.Get("SoftwareUpdates.Found", "{0}: {1} update(s) waiting to be installed."), displayName, check.Updates.Count);
    }

    /// <summary>The line for updates the source lists that the install does not take yet (a phased rollout or kept back).</summary>
    internal static string DeferredNote(IReadOnlyList<DeferredUpdate> deferred) =>
        string.Format(UiText.Get("SoftwareUpdates.Deferred", "{0} more are not installed by the upgrade yet (a phased rollout or kept back)."), deferred.Count);

    /// <summary>One list row: the name, the version change when the source reports one, and where it comes from.</summary>
    internal static string FormatRow(SoftwareUpdate update)
    {
        string change = update.CurrentVersion.Length > 0 && update.NewVersion.Length > 0
            ? $"{update.CurrentVersion} -> {update.NewVersion}"
            : update.NewVersion;
        return change.Length == 0
            ? $"{update.Name}  [{update.Source}]"
            : $"{update.Name}  {change}  [{update.Source}]";
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        int innerWidth = (int)ViewSize.Width - 2;
        int height = (int)ViewSize.Height;
        if (innerWidth <= 0 || height < MinimumHeight)
        {
            return;
        }

        ColorScheme colorScheme = ThemeService.CurrentColorScheme;
        WriteRow(buffer, colorScheme, innerWidth, 1, _shown.Headline, colorScheme.Foreground);
        string note = string.Join("  ", new[] { _shown.RestartNote, _shown.Deferred.Count > 0 ? DeferredNote(_shown.Deferred) : string.Empty }.Where(text => text.Length > 0));
        WriteRow(buffer, colorScheme, innerWidth, 2, note, _shown.RestartNote.Length > 0 ? Color.Yellow : colorScheme.DisabledForeground);
        WriteRow(buffer, colorScheme, innerWidth, height - 4, _shown.Result, _shown.ResultIsError ? Color.Red : colorScheme.DisabledForeground);
    }

    private void WriteRow(IBuffer buffer, ColorScheme colorScheme, int innerWidth, int row, string text, Color color)
    {
        string clipped = text.Length > innerWidth ? text.Cut(innerWidth) : text;
        buffer.Write(
            ZOrder,
            new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + row),
            new Size(innerWidth, 1),
            new ConxelString(clipped.ExpandRight(innerWidth), color, colorScheme.Background));
    }

    private sealed class InstallCommand : Command
    {
        public override string Title => UiText.Get("Button.InstallUpdates", "Install updates");
        public override string Description => UiText.Get("SoftwareUpdates.InstallDescription", "Install every update listed, through the system's own tool.");

        public override Task ExecuteAsync(object? args)
        {
            (Control as SoftwareUpdatesDialog ?? Control?.Parent as SoftwareUpdatesDialog)?.Install();
            return Task.CompletedTask;
        }
    }

    private sealed class CheckCommand : Command
    {
        public override string Title => "Check again";
        public override string Description => UiText.Get("SoftwareUpdates.CheckDescription", "Read the pending updates again.");

        public override Task ExecuteAsync(object? args)
        {
            (Control as SoftwareUpdatesDialog ?? Control?.Parent as SoftwareUpdatesDialog)?.StartCheck();
            return Task.CompletedTask;
        }
    }
}
