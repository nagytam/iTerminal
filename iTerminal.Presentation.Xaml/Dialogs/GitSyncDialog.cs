using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Ctrl+Shift+G: git sync. Its layout is in <c>GitSyncDialog.xaml</c>.</summary>
public sealed partial class GitSyncDialog : XamlDialog
{
    public GitSyncDialog(IThemeService themeService, IServiceProvider services, GitSyncModel model)
        : base("Git sync", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public GitSyncModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => BranchList;

    /// <summary>Opens maximized, as the original does: the branch and conflict lists get the whole screen.</summary>
    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    ViewModel.Sync();
                    return true;
                case ConsoleKey.M:
                    ViewModel.NextMode();
                    return true;
                case ConsoleKey.P:
                    ViewModel.TogglePush();
                    return true;
                case ConsoleKey.C:
                    ViewModel.AskCleanup();
                    return true;
                case ConsoleKey.F5:
                    ViewModel.Reload();
                    return true;
                case ConsoleKey.F6:
                    ViewModel.SwitchToMain();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
