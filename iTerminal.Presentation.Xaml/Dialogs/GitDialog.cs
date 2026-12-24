using iConsole.Controls;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Layouts;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+G: the git client. Its layout is in <c>GitDialog.xaml</c>.</summary>
public sealed partial class GitDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;
    private bool _helpVisible;
    private int _helpScroll;

    public GitDialog(IThemeService themeService, IServiceProvider services, GitModel model)
        : base("Git", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public GitModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => UnstagedList;

    // The dialog fills 95 % of its parent, centred, so the menu bar and the status line stay visible.
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.95;

    public override void OnIdle()
    {
        ViewModel.Tick();
        SyncFocus();
        // Outside a repository the lists have nothing to show: the reason takes the body.
        bool inRepository = ViewModel.InRepository;
        if (Lists.IsVisible != inRepository)
        {
            Lists.IsVisible = inRepository;
        }
        // The help replaces the whole body, and the body comes back when it is closed.
        ShowOnly(HelpPanel, _helpVisible, HeadingLine, Columns, FooterLine);
        ApplySectionRows();
        ApplyColumnSplit();
        UpdateDetailTitle();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (_helpVisible)
        {
            // Any key closes the help, Esc included; the arrows and the page keys scroll it first.
            if (keyEvent.KeyPressType == KeyPressType.Down)
            {
                HandleHelpKey(keyEvent.ConsoleKey);
            }
            return true;
        }

        // A key that would act while an action runs is not acted on, and the status line says so.
        bool typing = keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.Spacebar
            || (!keyEvent.Control && !keyEvent.Alt && char.IsLetterOrDigit(keyEvent.KeyChar));
        if (keyEvent.KeyPressType == KeyPressType.Down && typing && ViewModel.IsBusy && !ViewModel.IsAsking)
        {
            ViewModel.SayStillWorking();
        }

        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            if (ViewModel.IsAsking)
            {
                if (char.ToLowerInvariant(keyEvent.KeyChar) is 'y' or 'n')
                {
                    ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                }
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    ViewModel.Activate();
                    return true;
                // The Page keys scroll the patch from any panel.
                case ConsoleKey.PageUp:
                    Patch.MoveBy(-Patch.PageRows);
                    return true;
                case ConsoleKey.PageDown:
                    Patch.MoveBy(Patch.PageRows);
                    return true;
                case ConsoleKey.F1:
                    ShowHelp();
                    return true;
            }
            if (await HandleCharacterAsync(keyEvent.KeyChar))
            {
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private const int SectionCount = 5;
    private const int PreferredCommitRows = 10;
    private const int MinActiveSectionRows = 3;
    private string _appliedRows = string.Empty;
    private int _appliedWidth = -1;

    /// <summary>
    /// Sizes the five lists from what they hold: the section being worked in gets its rows first, the others
    /// get the rows they hold, and the spare rows go to the history (or to the unstaged list when there is no history). A clean
    /// staging area then costs one row instead of a fifth of the column.
    /// </summary>
    private void ApplySectionRows()
    {
        int height = (int)Lists.ViewSize.Height;
        if (!ViewModel.InRepository || height <= 0)
        {
            return;
        }
        var counts = ViewModel.SectionRowCounts;
        int active = (int)ViewModel.Section;
        var key = $"{height}:{active}:{string.Join(',', counts)}";
        if (key == _appliedRows)
        {
            return;
        }
        _appliedRows = key;

        var want = new[] { counts[0], counts[1], counts[2], Math.Min(counts[3], PreferredCommitRows), counts[4] };
        var rows = new int[SectionCount];
        var available = height - SectionCount;
        if (available <= 0)
        {
            for (var i = 0; i < SectionCount; i++)
            {
                rows[i] = Math.Max(0, height / SectionCount - 1);
            }
        }
        else
        {
            rows[active] = Math.Min(want[active] > 0 ? Math.Min(want[active], MinActiveSectionRows) : 1, available);
            available -= rows[active];
            var granted = true;
            while (available > 0 && granted)
            {
                granted = false;
                for (var i = 0; i < SectionCount && available > 0; i++)
                {
                    if (rows[i] < want[i])
                    {
                        rows[i]++;
                        available--;
                        granted = true;
                    }
                }
            }
            rows[counts[3] > 0 ? 3 : 0] += available;
        }

        // The slack list takes what is left, so a resize still fills the column; the others keep the rows they were given.
        var slack = counts[3] > 0 ? 3 : 0;
        IControl[] lists = [UnstagedList, StagedList, BranchesList, CommitsList, StashesList];
        for (var i = 0; i < SectionCount; i++)
        {
            Lists.SetRule(lists[i], i == slack ? SizeRule.Fill() : SizeRule.Fixed(rows[i]));
        }
    }

    /// <summary>
    /// Splits the columns: the lists take 42 % of the interior, rounded down, and the patch takes the rest after one
    /// column.
    /// </summary>
    private void ApplyColumnSplit()
    {
        var width = (int)Columns.ViewSize.Width;
        if (width <= 0 || width == _appliedWidth)
        {
            return;
        }
        _appliedWidth = width;
        Columns.SetRule(Lists, SizeRule.Fixed(Math.Max(24, width * 42 / 100)));
    }

    /// <summary>
    /// Writes the heading of the details pane: the title, and the reader's place in a patch longer than the pane ("33/135"),
    /// with the leading space its section bands have. The place moves as the patch scrolls, so it is set on each
    /// idle rather than bound.
    /// </summary>
    private void UpdateDetailTitle()
    {
        var width = (int)DetailTitle.ViewSize.Width;
        if (width <= 0)
        {
            return;
        }
        var total = Patch.ListModel.ListItems.Count;
        var rows = Math.Max(1, (int)Patch.ViewSize.Height);
        var position = total > rows
            ? $"  {Math.Min(total, (int)Patch.ScrollableModel.ScrollPosition.Y + rows)}/{total}"
            : string.Empty;
        var text = " " + (ViewModel.DetailTitle.Shrink(Math.Max(1, width - position.Length - 2)) ?? string.Empty) + position;
        if (DetailTitle.Text != text)
        {
            DetailTitle.Text = text;
        }
    }

    /// <summary>
    /// Tells the model which list has the focus, and whether the details pane has it: Tab moves the focus between the five lists and the
    /// pane; Tab moves between its panels. The pane leaves the section where it was.
    /// </summary>
    private void SyncFocus()
    {
        ViewModel.FocusDetail(Patch.IsFocused);
        if (UnstagedList.IsFocused)
        {
            ViewModel.Focus(GitSection.Unstaged);
        }
        else if (StagedList.IsFocused)
        {
            ViewModel.Focus(GitSection.Staged);
        }
        else if (BranchesList.IsFocused)
        {
            ViewModel.Focus(GitSection.Branches);
        }
        else if (CommitsList.IsFocused)
        {
            ViewModel.Focus(GitSection.Commits);
        }
        else if (StashesList.IsFocused)
        {
            ViewModel.Focus(GitSection.Stashes);
        }
    }

    /// <summary>The key hints of the key bar and the help: the keys the dialog answers.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.IsAsking)
        {
            yield return ("Y", "Confirm");
            yield return ("N / Esc", "Cancel");
            yield break;
        }

        yield return ("Tab", "Next section (changes, branches, log, stashes, detail)");
        yield return ("Enter/Space", "Stage or unstage, check out, pop, or show the commit");
        yield return ("s / u", "Stage or unstage the file");
        yield return ("a", "Stage or unstage everything, or apply the stash");
        yield return ("d", "Discard the file's changes (asks first)");
        yield return ("c", "Commit what is staged");
        yield return ("C", "Amend the last commit");
        yield return ("n", "New branch");
        yield return ("m", "Merge the branch");
        yield return ("D", "Delete the branch (asks first)");
        yield return ("f", "Fetch");
        yield return ("p / P", "Pull / push");
        yield return ("S", "Stash the changes");
        yield return ("x", "Drop the stash (asks first)");
        yield return ("A", "Abort the merge, while one is in progress");
        yield return ("r", "Refresh");
        yield return ("PageUp/PageDown", "Scroll the patch");
        yield return ("?", "Help");
    }

    /// <summary>The key rows of the ? help: a caption is a line without indent, a row is its keys and what they do.</summary>
    private static readonly string[] HelpRows =
    [
        "MOVING AROUND",
        HelpRow("Tab / Shift+Tab", "Next / previous panel (the diff pane is one of them)"),
        HelpRow("Up / Down", "Move within the focused panel"),
        HelpRow("PgUp / PgDn", "Scroll the diff pane, from any panel"),
        HelpRow("Home / End", "Top / bottom of the diff, with the diff pane focused"),
        HelpRow("? or F1", "This help"),
        HelpRow("Esc", "Close it, then close the dialog"),
        string.Empty,
        "ANY PANEL",
        HelpRow("r", "Reload everything from disk"),
        HelpRow("f", "Fetch all remotes and prune"),
        HelpRow("p / P", "Pull / Push  (a branch with no upstream is published and tracked)"),
        HelpRow("c", "Commit what is staged"),
        HelpRow("C", "Amend the last commit, its message pre-filled"),
        HelpRow("S", "Stash everything, untracked files included"),
        HelpRow("n", "New branch from HEAD"),
        HelpRow("A", "Abort the merge in progress (shown only while one is)"),
        string.Empty,
        "UNSTAGED — the working tree",
        HelpRow("Space / Enter / s", "Stage the file under the cursor"),
        HelpRow("a", "Stage everything, untracked files included"),
        HelpRow("d", "Discard the file's changes; deletes it if untracked. Asks first."),
        "  Conflicted files are marked ! and shown here only. Staging one marks it resolved.",
        string.Empty,
        "STAGED — what the next commit will contain",
        HelpRow("Space / Enter / u", "Unstage the file under the cursor"),
        HelpRow("a", "Unstage everything"),
        string.Empty,
        "BRANCHES",
        HelpRow("Space / Enter", "Check out. On a remote branch, create a local one tracking it."),
        HelpRow("m", "Merge into the current branch"),
        HelpRow("D", "Delete, merged or not. Asks first."),
        "  Grey rows are remote-tracking branches.",
        string.Empty,
        "COMMITS",
        HelpRow("Up / Down", "Show that commit's full patch in the diff pane"),
        string.Empty,
        "STASHES",
        HelpRow("Space / Enter", "Pop (apply and drop)"),
        HelpRow("a", "Apply, keeping the stash"),
        HelpRow("x", "Drop it. Asks first."),
    ];

    private static string HelpRow(string keys, string description) => "  " + keys.PadRight(21) + description;

    /// <summary>?, or F1: the Git key rows replace the body until a key closes them.</summary>
    private void ShowHelp()
    {
        _helpVisible = true;
        _helpScroll = 0;
        UpdateHelp();
    }

    /// <summary>Puts the rows from the scroll position into the help body, and says whether more lie below.</summary>
    private void UpdateHelp()
    {
        var rows = Math.Max(1, (int)HelpBody.ViewSize.Height);
        // Each row is drawn one column in.
        HelpBody.Lines = HelpRows.Skip(_helpScroll).Select(row => " " + row).ToArray();
        var more = _helpScroll + rows < HelpRows.Length ? "  more below (Down/PgDn)" : string.Empty;
        HelpFooter.Text = " Any other key closes this help." + more;
    }

    private void ScrollHelp(int delta)
    {
        var rows = Math.Max(1, (int)HelpBody.ViewSize.Height);
        _helpScroll = Math.Clamp(_helpScroll + delta, 0, Math.Max(0, HelpRows.Length - rows));
        UpdateHelp();
    }

    private void HandleHelpKey(ConsoleKey key)
    {
        switch (key)
        {
            case ConsoleKey.UpArrow:
                ScrollHelp(-1);
                return;
            case ConsoleKey.DownArrow:
                ScrollHelp(1);
                return;
            case ConsoleKey.PageUp:
                ScrollHelp(-10);
                return;
            case ConsoleKey.PageDown:
                ScrollHelp(10);
                return;
            case ConsoleKey.Home:
                _helpScroll = 0;
                UpdateHelp();
                return;
        }

        _helpVisible = false;
    }

    /// <summary>Sets the help panel's visibility and the body's opposite, and only where it differs: an unchanged visibility is not set again.</summary>
    private static void ShowOnly(IControl help, bool helpShown, params IControl[] body)
    {
        if (help.IsVisible != helpShown)
        {
            help.IsVisible = helpShown;
        }
        foreach (var control in body)
        {
            if (control.IsVisible == helpShown)
            {
                control.IsVisible = !helpShown;
            }
        }
    }

    private async Task<bool> HandleCharacterAsync(char key)
    {
        switch (key)
        {
            case '?':
                ShowHelp();
                return true;
            case 'p':
                ViewModel.Pull();
                return true;
            case 'P':
                ViewModel.Push();
                return true;
            case 'S':
                await PromptAsync("Stash", "Message (may be left empty)", string.Empty, ViewModel.Stash);
                return true;
            case 'C':
                await PromptAsync("Amend", "New message of the last commit", await ViewModel.LastMessageAsync(), text => ViewModel.Commit(text, amend: true));
                return true;
            case 'D':
                ViewModel.DeleteBranch();
                return true;
            case 'A':
                ViewModel.AbortMerge();
                return true;
            case 'r':
                ViewModel.Refresh();
                return true;
            case 's' or 'u':
                ViewModel.ToggleStage();
                return true;
            case 'd':
                ViewModel.Discard();
                return true;
            case 'c':
                await PromptAsync("Commit", "Message", string.Empty, text => ViewModel.Commit(text, amend: false));
                return true;
            case 'f':
                ViewModel.Fetch();
                return true;
            case 'n':
                await PromptAsync("New branch", "Name", string.Empty, ViewModel.NewBranch);
                return true;
            case 'm':
                ViewModel.Merge();
                return true;
            case 'a':
                ViewModel.All();
                return true;
            case 'x':
                ViewModel.Drop();
                return true;
            default:
                return false;
        }
    }

    private Task PromptAsync(string title, string label, string text, Action<string> accept) =>
        ShowDialogAsync(new PromptDialog(_theme, _services, title, new PromptModel(label, text), accept));
}
