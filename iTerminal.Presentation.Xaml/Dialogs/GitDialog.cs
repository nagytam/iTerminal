using iConsole.Controls;
using iConsole.Data;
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

    // The original fills 95 % of its parent, centred, so the menu bar and the status line stay visible.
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
        ApplySectionRows();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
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
                case ConsoleKey.PageUp:
                    ViewModel.Scroll(-5);
                    return true;
                case ConsoleKey.PageDown:
                    ViewModel.Scroll(5);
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

    /// <summary>
    /// Sizes the five lists from what they hold, as the original does: the section being worked in gets its rows first, the others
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

    /// <summary>Tells the model which list has the focus; Tab moves the focus between the lists, as the base dialog does.</summary>
    private void SyncFocus()
    {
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

    /// <summary>The key hints of the key bar and the help: the keys the dialog answers, as the original lists them.</summary>
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (ViewModel.IsAsking)
        {
            yield return ("Y", "Confirm");
            yield return ("N / Esc", "Cancel");
            yield break;
        }

        yield return ("Tab", "Next section (changes, branches, log, stashes)");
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

    /// <summary>?: the framework's help over this dialog, with the keys it answers and the commands that run here.</summary>
    private Task ShowHelpAsync()
    {
        var help = _services.GetRequiredService<iConsole.Dialogs.HelpDialog>();
        help.ContextControl = this;
        help.ContextFocus = GetFocusedControl() ?? this;
        return ShowDialogAsync(help);
    }

    private async Task<bool> HandleCharacterAsync(char key)
    {
        switch (key)
        {
            case '?':
                await ShowHelpAsync();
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
