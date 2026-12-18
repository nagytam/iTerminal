using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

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

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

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

    private async Task<bool> HandleCharacterAsync(char key)
    {
        switch (key)
        {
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
