using iTerminal.Application.Services.BackgroundStart;
using iConsole.Localization;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Controls.Progress;
using iConsole.Controls.Wizard;
using iConsole.Data;
using iConsole.Display;
using iConsole.Dialogs;
using iConsole.Helper;
using iConsole.Services;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// The components iTerminal downloads rather than ships, and the way to install or update them. It opens
/// at start-up when something is missing or newer than what is installed, and from Tools at any time.
/// Each dependency takes three rows — its name, its state, and a note or problem — so the dialog keeps
/// the same size while an install runs and the list changes under it.
///
/// <para>The dialog opens as a wizard with one page per dependency, in list order: the first page is the first
/// dependency. Each page says what it is, what is installed, and for the ones that need work a tick for whether to
/// include it. When anything needs work, a last page sums up what Finish will install. The wizard's header and step
/// indicator say where you are. Enter moves on and installs on the last page, Backspace or Left goes back, Space ticks,
/// S skips the ticked versions. Once an install has started the dialog shows the plain list with the install log.</para>
///
/// <para>The dialog is only shown when something is missing or can be updated: at start-up when it is offered, and from
/// Tools only while <see cref="HasWork"/> (the command is unavailable otherwise).</para>
/// </summary>
public class RuntimeDependencyDialog : Dialog
{
    private const int PreferredWidth = 78;
    private const int LogRows = 3;
    private const int RowsPerDependency = 3;
    private const int FixedRows = 10; // Borders, intro, blanks, the log and the hint.

    private readonly IRuntimeDependencyService _service;
    private readonly HashSet<string> _unticked = [];
    private Wizard? _wizard;
    private bool _wizardActive;

    private readonly IBackgroundStartService? _backgroundStart;

    public RuntimeDependencyDialog(IRuntimeDependencyService service, IThemeService themeService, IBackgroundStartService? backgroundStart = null)
        : base(iConsole.Localization.UiText.Get("Dialog.RuntimeDependencies", "Runtime dependencies"), themeService)
    {
        _service = service;
        _backgroundStart = backgroundStart;
        Title = iConsole.Localization.UiText.Get("Dialog.RuntimeDependencies", "Runtime dependencies");
    }

    /// <summary>
    /// Whether anything is left to install or update. False until the first build has landed, so the Tools
    /// command that reads it never waits for the probe (which starts programs and walks the PATH).
    /// </summary>
    public bool HasWork => _service.IsReady && _service.Statuses.Any(status => status.State != RuntimeDependencyState.Installed);

    /// <summary>The dependencies that have something to install or update, in list order. The dialog lists only these.</summary>
    private List<RuntimeDependencyStatus> Actionable() =>
        _service.Statuses.Where(status => status.State != RuntimeDependencyState.Installed).ToList();

    /// <summary>Whether a dependency is ticked for installing. Everything that needs work starts ticked.</summary>
    internal bool IsTicked(string id) => !_unticked.Contains(id);

    /// <summary>The ids Enter would install: the ones that need work and are still ticked.</summary>
    private List<string> TickedIds() => Actionable().Where(status => IsTicked(status.Id)).Select(status => status.Id).ToList();

    /// <summary>Whether the start-up should open this dialog: something is missing, or newer, and not skipped.</summary>
    public bool ShouldOpenAtStartup => _service.ShouldOfferAtStartup;

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            int width = (int)Math.Max(20, Math.Min(PreferredWidth, Parent.ViewSize.Width));
            int height = (int)Math.Max(FixedRows, Math.Min(FixedRows + RowsPerDependency * Actionable().Count, Parent.ViewSize.Height));
            CenterInParent(new Size(width, height));
        }

        PlaceWizard();
        base.OnInitializeLayout();
    }

    private void PlaceWizard()
    {
        if (_wizard is not null)
        {
            _wizard.Position = new Position(1, 1);
            _wizard.ViewSize = new Size(Math.Max(1, ViewSize.Width - 2), Math.Max(1, ViewSize.Height - 3));
            _wizard.OnInitializeLayout();
        }
    }

    /// <summary>Whether the wizard is what the dialog shows now (rather than the list with the install log).</summary>
    internal bool IsWizardActive => _wizardActive && _wizard is not null;

    /// <summary>The wizard, for a test to inspect.</summary>
    internal Wizard? WizardForTest => _wizard;

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        BuildWizard();

        // An owner that shows the dialog and then initializes its own children runs this a second time on a dialog that is
        // already up. ShowAsync is not called again, so the wizard built just now would stay hidden and the dialog empty.
        if (IsVisible && _wizard is not null)
        {
            await _wizard.ShowAsync();
            _wizard.IsVisible = _wizardActive;
            PlaceWizard();
        }
    }

    public override async Task ShowAsync()
    {
        // Looks for newer versions when the dialog is opened, unless the check is configured to run sooner.
        _backgroundStart?.Request(BackgroundServices.RuntimeDependencyCheck);
        await base.ShowAsync();

        // The base makes every child visible; the wizard shows only while it is the active view.
        if (_wizard is not null)
        {
            _wizard.IsVisible = _wizardActive;
        }
    }

    private void BuildWizard()
    {
        if (_wizard is not null)
        {
            RemoveControl(_wizard);
            _wizard = null;
        }

        _unticked.Clear();
        List<RuntimeDependencyStatus> actionable = Actionable();
        // A dependency skipped for good is listed as usual, but it starts unticked so that Enter leaves it out.
        foreach (RuntimeDependencyStatus status in actionable.Where(status => _service.IsPermanentlySkipped(status.Id)))
        {
            _unticked.Add(status.Id);
        }

        // Always a wizard unless an install is running: an overview first, then one page for every
        // component that needs work, and a last page that sums up what Finish does. Up-to-date components
        // get no page at all.
        _wizardActive = !_service.IsBusy;
        if (!_wizardActive)
        {
            return;
        }

        _wizard = new Wizard(ThemeService);
        // One page for each dependency that needs work. With nothing to do there is nothing to step through, so the
        // overview alone says so.
        if (actionable.Count == 0)
        {
            _wizard.AddStep(new WizardStep("Overview", new RuntimeDependencyOverviewPage(_service, ThemeService)));
        }

        foreach (RuntimeDependencyStatus status in actionable)
        {
            _wizard.AddStep(new WizardStep(status.Name, new RuntimeDependencyStepPage(status.Id, _service, IsTicked, ThemeService)));
        }

        if (actionable.Count > 0)
        {
            // Nothing ticked is allowed: Enter then closes without installing, which is the default for skipped dependencies.
            _wizard.AddStep(new WizardStep("Install", new RuntimeDependencySummaryPage(_service, TickedIds, ThemeService)));
        }

        _wizard.Finished += (_, _) => FinishWizard();
        AddControl(_wizard);
        PlaceWizard();
    }

    private void FinishWizard()
    {
        List<string> ticked = TickedIds();
        _wizardActive = false;
        if (_wizard is not null)
        {
            _wizard.IsVisible = false;
        }

        if (ticked.Count == 0)
        {
            Close();
            return;
        }

        if (ticked.Count == Actionable().Count)
        {
            _service.StartInstall();
        }
        else
        {
            _service.StartInstall(ticked);
        }

        StateHasChanged();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (!IsWizardActive)
        {
            yield return ("Enter", iConsole.Localization.UiText.Get("Common.Close", "Close"));
            yield break;
        }

        yield return ("Enter", UiText.Get("DialogHint.NextStepInstall", "Next step; on the last step, install what is ticked"));
        yield return ("Right", UiText.Get("DialogHint.BrowseNextStep", "Browse to the next step"));
        yield return ("Left/Backspace", UiText.Get("DialogHint.BackPreviousStep", "Back to the previous step"));
        yield return ("Space", UiText.Get("DialogHint.TickComponent", "Tick or untick the component on this step"));
        yield return ("P", UiText.Get("DialogHint.SkipForGood", "Skip the component for good: it stays listed, and Enter leaves it out"));
        yield return ("S", UiText.Get("DialogHint.SkipOffersClose", "Skip the ticked offers and close"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        bool plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;

        if (IsWizardActive && plain && !_service.IsBusy)
        {
            Wizard wizard = _wizard!;
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    await wizard.NextAsync();
                    return true;
                case ConsoleKey.RightArrow:
                    // Right only browses: on the last step "next" is the install, which wants a deliberate Enter.
                    if (!IsOnLastStep)
                    {
                        await wizard.NextAsync();
                    }

                    return true;
                case ConsoleKey.Backspace:
                case ConsoleKey.LeftArrow:
                    wizard.Back();
                    return true;
                case ConsoleKey.Spacebar:
                    // Only a component that has something to install can be left out.
                    if (wizard.CurrentStep?.Content is RuntimeDependencyStepPage page
                        && Actionable().Any(status => status.Id == page.Id)
                        && !_unticked.Remove(page.Id))
                    {
                        _unticked.Add(page.Id);
                    }

                    StateHasChanged();
                    return true;
                case ConsoleKey.P:
                    // Skipped for good is kept between runs; offering it again ticks it again.
                    if (wizard.CurrentStep?.Content is RuntimeDependencyStepPage skipPage
                        && Actionable().Any(status => status.Id == skipPage.Id))
                    {
                        bool skip = !_service.IsPermanentlySkipped(skipPage.Id);
                        _service.SetPermanentlySkipped(skipPage.Id, skip);
                        if (skip)
                        {
                            _unticked.Add(skipPage.Id);
                        }
                        else
                        {
                            _unticked.Remove(skipPage.Id);
                        }
                    }

                    StateHasChanged();
                    return true;
                case ConsoleKey.S:
                    List<string> ticked = TickedIds();
                    if (ticked.Count > 0)
                    {
                        if (ticked.Count == Actionable().Count)
                        {
                            _service.SkipOffers();
                        }
                        else
                        {
                            _service.SkipOffers(ticked);
                        }
                        Close();
                    }

                    return true;
            }
        }
        else if (keyEvent.ConsoleKey == ConsoleKey.Enter && plain)
        {
            if (!_service.IsBusy)
            {
                Close();
            }

            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>
    /// The rows of the dialog, each with its colour. Built from the service's current snapshot on every draw,
    /// so a status or a log line that changed in the background shows on the next idle repaint.
    /// </summary>
    internal List<(string Text, Color Color)> Rows(int innerWidth, ColorScheme scheme)
    {
        List<(string Text, Color Color)> rows =
        [
            (iConsole.Localization.UiText.Get("RuntimeDependency.DataFolderNote", "Components iTerminal downloads into your data folder, rather than shipping them."), scheme.Foreground),
            (string.Empty, scheme.Foreground),
        ];

        foreach (RuntimeDependencyStatus status in Actionable())
        {
            (string glyph, Color glyphColor) = StateMarker(status);
            rows.Add(($"{status.Name} - {status.Purpose}", scheme.Foreground));
            rows.Add(($"{glyph} {RuntimeDependencyStepPage.StateText(status)}", glyphColor));
            rows.Add(status.Problem is not null
                ? ($"  {status.Problem}", Color.DarkRed)
                : ($"  {status.Note}", scheme.DisabledForeground));
        }

        // While a download or a package manager says how far it is, the bar replaces the scrolling output: the bar row
        // and the stage it belongs to. Otherwise the separator row is a sweeping block and the last lines scroll.
        IReadOnlyList<string> log = _service.Log;
        UpdateDialog.UpdateProgress? progress = _service.IsBusy ? RuntimeDependencyProgress.Parse(log) : null;
        if (progress is { } shown)
        {
            (string filled, string empty, string tail) = UpdateDialog.ProgressBar(shown, innerWidth);
            rows.Add((filled + empty + tail, Color.DarkYellow));
            rows.Add((shown.Stage, scheme.Foreground));
            for (int i = 1; i < LogRows; i++)
            {
                rows.Add((string.Empty, scheme.DisabledForeground));
            }
        }
        else
        {
            rows.Add(_service.IsBusy
                ? (ProgressBar.BuildIndeterminateBar(Math.Max(1, Math.Min(innerWidth, 40)), (int)(Environment.TickCount64 / 90)), Color.DarkYellow)
                : (string.Empty, scheme.Foreground));

            for (int i = Math.Max(0, log.Count - LogRows); i < log.Count; i++)
            {
                rows.Add((log[i], scheme.DisabledForeground));
            }

            for (int i = log.Count; i < LogRows; i++)
            {
                rows.Add((string.Empty, scheme.DisabledForeground));
            }
        }

        return rows.Select(row => (row.Text.Length > innerWidth ? row.Text.Cut(innerWidth) : row.Text, row.Color)).ToList();
    }

    /// <summary>Whether Enter on the wizard's current step would install rather than move on.</summary>
    private bool IsOnLastStep => _wizard is { CurrentStep: { } step } wizard && wizard.Steps.Count > 0 && ReferenceEquals(step, wizard.Steps[^1]);

    internal string Hint
    {
        get
        {
            if (_service.IsBusy) return iConsole.Localization.UiText.Get("RuntimeDependency.Footer.Installing", "Installing... Esc:hide this (it keeps going)");
            if (!IsWizardActive) return iConsole.Localization.UiText.Get("RuntimeDependency.Footer.Close", "Enter or Esc:close");

            if (IsOnLastStep)
            {
                return HasWork && TickedIds().Count > 0
                    ? iConsole.Localization.UiText.Get("RuntimeDependency.Footer.InstallWithTick", "Enter:install  Backspace:back  Space:tick  P:skip for good  S:skip version")
                    : iConsole.Localization.UiText.Get("RuntimeDependency.Footer.InstallOnly", "Enter:close  Backspace:back  Esc:close");
            }

            return HasWork
                ? iConsole.Localization.UiText.Get("RuntimeDependency.Footer.NextWithTick", "Enter:next  Backspace:back  Space:tick  P:skip for good  S:skip version")
                : iConsole.Localization.UiText.Get("RuntimeDependency.Footer.NextOnly", "Enter:next  Backspace:back  Esc:close");
        }
    }

    private static (string Glyph, Color Color) StateMarker(RuntimeDependencyStatus status)
    {
        if (status.Problem is not null) return (Alert.GlyphFor(BadgeKind.Error).ToString(), Color.DarkRed);
        if (status.State == RuntimeDependencyState.Installed) return ("✓", Color.DarkGreen);
        return ("●", Color.DarkYellow);
    }

    public override void OnIdle()
    {
        // The busy sweep below moves with the clock, so a running install repaints on its own.
        if (_service.IsBusy)
        {
            StateHasChanged();
        }

        base.OnIdle();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        int innerWidth = (int)ViewSize.Width - 2;
        if (innerWidth <= 0 || ViewSize.Height < 3)
        {
            return;
        }

        ColorScheme colorScheme = ThemeService.CurrentColorScheme;
        List<(string Text, Color Color)> rows = IsWizardActive ? [] : Rows(innerWidth, colorScheme);
        // Stops above the hint row: on a screen too short for every row, the last ones are cut, not the hint.
        for (int i = 0; i < rows.Count && i + 1 < ViewSize.Height - 2; i++)
        {
            WriteRow(buffer, colorScheme, innerWidth, i + 1, rows[i].Text, rows[i].Color);
        }

        string hint = Hint.Length <= innerWidth ? Hint : Hint.Cut(innerWidth);
        WriteRow(buffer, colorScheme, innerWidth, (int)ViewSize.Height - 2, hint, colorScheme.DisabledForeground);
    }

    private void WriteRow(IBuffer buffer, ColorScheme colorScheme, int innerWidth, int row, string text, Color color)
    {
        buffer.Write(
            ZOrder,
            new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + row),
            new Size(innerWidth, 1),
            new ConxelString(text.ExpandRight(innerWidth), color, colorScheme.Background));
    }
}
