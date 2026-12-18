using iConsole.Buffers;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Ctrl+Shift+G: git sync, opened maximized as the original is. Tab moves the focus through the pull mode, the push tick, the Clean up
/// button and the branch list; Space changes the field in focus, Up and Down change the pull mode when it has the focus and scroll the
/// list otherwise. Its layout is in <c>GitSyncDialog.xaml</c>.
/// </summary>
public sealed partial class GitSyncDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Run the sync: pull, then push");
        yield return ("F5", "Reload the branches and conflicts");
        yield return ("F6", "Switch to the main branch");
        yield return ("Space", "Change the highlighted option: the pull mode, the push or the cleanup");
        yield return ("Up/Down", "Choose the pull mode, or move over the branches");
    }

    // The focus stops, in the original's order.
    private const int PullStop = 0;
    private const int PushStop = 1;
    private const int CleanupStop = 2;
    private const int ListStop = 3;
    private const int StopCount = 4;

    private int _stop = ListStop;
    private int _laidOutWidth = -1;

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
        // The pull mode's box and the rule fill the width the dialog has; the size is known only after the first layout, so they follow it.
        var width = (int)ViewSize.Width;
        if (width != _laidOutWidth && width > 0)
        {
            _laidOutWidth = width;
            ViewModel.Width = width;
            RuleLine.Text = new string('═', Math.Max(0, width - 2));
        }
        base.OnIdle();
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colors = ThemeService.CurrentColorScheme;
        GetColor(colors, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var hints = (" " + UiText.Get("Sync.Hints", "Enter:sync  F5:reload  F6:main  Tab:field  Space:push  ↑↓:scroll  Esc:close") + " ")
            .FitHints(Math.Max(0, width - 4));
        BorderFooter.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, colors, foreground, hints);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        if (ViewModel.IsAsking)
        {
            // y deletes; n or Esc keeps the branches; every other key waits for the answer.
            var answer = char.ToLowerInvariant(keyEvent.KeyChar);
            if (answer == 'y')
            {
                ViewModel.Answer(true);
            }
            else if (answer == 'n' || keyEvent.ConsoleKey == ConsoleKey.Escape)
            {
                ViewModel.Answer(false);
            }
            return true;
        }
        if (keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift && keyEvent.ConsoleKey == ConsoleKey.C)
        {
            ViewModel.AskCleanup();
            return true;
        }
        if (keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            _stop = (_stop + (keyEvent.Shift ? StopCount - 1 : 1)) % StopCount;
            return true;
        }
        if (keyEvent.Alt || keyEvent.Control || keyEvent.Shift)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.Enter:
                ViewModel.Sync();
                return true;
            case ConsoleKey.F5:
                ViewModel.Reload();
                return true;
            case ConsoleKey.F6:
                ViewModel.SwitchToMain();
                return true;
            case ConsoleKey.Spacebar when _stop == PullStop:
                ViewModel.NextMode(1);
                return true;
            case ConsoleKey.Spacebar when _stop == PushStop:
                ViewModel.TogglePush();
                return true;
            case ConsoleKey.Spacebar when _stop == CleanupStop:
                ViewModel.AskCleanup();
                return true;
            case ConsoleKey.UpArrow when _stop == PullStop:
                ViewModel.NextMode(-1);
                return true;
            case ConsoleKey.DownArrow when _stop == PullStop:
                ViewModel.NextMode(1);
                return true;
            case ConsoleKey.UpArrow:
            case ConsoleKey.DownArrow:
            case ConsoleKey.PageUp:
            case ConsoleKey.PageDown:
                return await BranchList.HandleKeyEventAsync(keyEvent);
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
