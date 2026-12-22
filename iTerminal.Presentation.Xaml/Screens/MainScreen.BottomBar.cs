using iConsole.Controls;
using iConsole.Data;
using iConsole.Layouts;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Shell;
using iTerminal.Domain.Model.Workspaces;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Screens;

/// <summary>
/// What is under the panels: the AI bar, the command line with its log, or the shell pane, one at a time; and the command log over the
/// whole screen.
/// </summary>
public sealed partial class MainScreen
{
    private enum BottomBar
    {
        Ai,
        CommandLine,
        Shell,
    }

    /// <summary>The rows of the command line's bar, the default bar height.</summary>
    private const int BarRows = 5;

    private BottomBar _bar;
    private BottomBar _barBeforeShell;
    private bool _fullLog;
    private IControl? _focusBeforeShell;
    private IControl? _focusBeforeLog;
    private EmbeddedTerminalPane? _shellPane;
    private PanelSide _shellSide;
    /// <summary>The panel that had the focus last; Esc in the AI bar gives the focus back to it.</summary>
    private PanelSide _chatReturnSide;
    private (int Ai, int Log, int Shell) _barRows = (1, BarRows, 6);

    /// <summary>What is under the panels, as a workspace saves it.</summary>
    public WorkspaceBar CurrentBar => (_fullLog, _bar) switch
    {
        (true, _) => WorkspaceBar.FullTerminal,
        (false, BottomBar.CommandLine) => WorkspaceBar.Terminal,
        (false, BottomBar.Shell) => WorkspaceBar.Shell,
        _ => WorkspaceBar.Ai,
    };

    /// <summary>Puts a workspace's bar back. The caller sets the focus on a panel afterwards.</summary>
    public void RestoreBar(WorkspaceBar bar)
    {
        if ((bar == WorkspaceBar.FullTerminal) != _fullLog)
        {
            ToggleCommandLog();
        }
        if (bar != WorkspaceBar.FullTerminal)
        {
            ShowBottomBar(bar switch
            {
                WorkspaceBar.Terminal => BottomBar.CommandLine,
                WorkspaceBar.Shell => BottomBar.Shell,
                _ => BottomBar.Ai,
            });
        }
    }

    /// <summary>The shell of a new session: the drive's own where the panel shows one that has it, else the user's in the panel's folder.</summary>
    public ShellLaunch ChooseShellLaunch()
    {
        var configured = Services.GetService<iTerminal.Application.Services.ISettingsService>()?.Get(ShellLaunch.ShellSettingKey);
        return (ViewModel.DriveOf(_shellSide) as IShellLaunchSource)?.GetShellLaunch(configured)
            ?? ShellLaunch.Local(ViewModel.LocalFolderOf(_shellSide), configured);
    }

    /// <summary>Ctrl+Shift+P: the shell in the bottom slot; with the shell focused, back to what was there and where the focus was.</summary>
    public void ToggleEmbeddedShell()
    {
        if (_fullLog)
        {
            return;
        }
        if (_bar != BottomBar.Shell)
        {
            RememberBeforeShell();
            ShowBottomBar(BottomBar.Shell);
        }
        else if (_shellPane is { IsFocused: true })
        {
            _bar = _barBeforeShell;
            LayoutBottomRows();
            Focus(_focusBeforeShell);
        }
        else
        {
            _shellPane?.SetFocus();
        }
    }

    /// <summary>Ctrl+B. The PowerShell session is a stop of its own while one is open and not the one shown.</summary>
    public void CycleBottomBar()
    {
        if (_fullLog)
        {
            return;
        }
        var powerShell = _shellPane is not null && _shellPane.IndexOfSession(ShellLaunch.IsPowerShell) >= 0
            && !_shellPane.ActiveSessionMatches(ShellLaunch.IsPowerShell);
        var hasShell = Services.GetService<iConsole.Pty.IPseudoTerminalService>() is { IsSupported: true };
        switch (_bar)
        {
            case BottomBar.Ai:
                ShowBottomBar(BottomBar.CommandLine);
                break;
            case BottomBar.CommandLine when hasShell:
                RememberBeforeShell();
                ShowBottomBar(BottomBar.Shell);
                break;
            default:
                if (powerShell)
                {
                    _shellPane!.ActivateSession(_shellPane.IndexOfSession(ShellLaunch.IsPowerShell));
                    ShowBottomBar(BottomBar.Shell);
                }
                else
                {
                    ShowBottomBar(BottomBar.Ai);
                }
                break;
        }
    }

    /// <summary>Ctrl+Shift+O: the command log over the whole screen; closing it returns the focus to where it was.</summary>
    public void ToggleCommandLog()
    {
        if (!_fullLog)
        {
            _focusBeforeLog = Focused();
            _fullLog = true;
            LayoutBottomRows();
            Log.SetFocus();
        }
        else
        {
            _fullLog = false;
            LayoutBottomRows();
            Focus(_focusBeforeLog);
        }
    }

    public Task ShowBottomBarMenuAsync()
    {
        var items = BottomBarMenuItems();
        // Above the bottom slot, where the menu does not cover the bar it is switching.
        ShowContextMenu(items, new Position(2, Math.Max(0, (int)ViewSize.Height - items.Count - 4)));
        return Task.CompletedTask;
    }

    /// <summary>The bars, then the shells, then the full-screen log, what is shown marked with a bullet.</summary>
    private List<ContextMenuItem> BottomBarMenuItems()
    {
        var items = new List<ContextMenuItem>();
        void Add(string title, bool? current, Action action) => items.Add(new ContextMenuItem(current switch { true => "• " + title, false => "  " + title, _ => title })
        {
            Execute = () =>
            {
                action();
                return Task.CompletedTask;
            },
        });
        void ShowBar(BottomBar bar) => ShowBarFromMenu(bar);

        Add(UiText.Get("BottomBar.AiBar", "AI bar"), !_fullLog && _bar == BottomBar.Ai, () => ShowBar(BottomBar.Ai));
        Add(UiText.Get("BottomBar.CommandLine", "Command line"), !_fullLog && _bar == BottomBar.CommandLine, () => ShowBar(BottomBar.CommandLine));
        if (Services.GetService<iConsole.Pty.IPseudoTerminalService>() is { IsSupported: true })
        {
            items.Add(ContextMenuItem.Separator());
            var sessions = _shellPane?.Sessions() ?? [];
            for (var index = 0; index < sessions.Count; index++)
            {
                var position = index;
                var title = string.Format(UiText.Get("BottomBar.Shell", "Shell {0}: {1}"), index + 1, sessions[index].Title);
                if (sessions[index].HasEnded)
                {
                    title += " " + UiText.Get("EmbeddedTerminal.TabEnded", "(ended)");
                }
                Add(title, !_fullLog && _bar == BottomBar.Shell && sessions[index].IsActive, () =>
                {
                    _shellPane!.ActivateSession(position);
                    ShowBar(BottomBar.Shell);
                });
            }

            var choices = ChooseShellLaunch().WorkingDirectory is not null ? ShellLaunch.InstalledLocalShells() : [];
            if (choices.Count == 0)
            {
                Add(UiText.Get("BottomBar.NewShell", "New shell"), null, () => NewShellSession(null));
            }
            foreach (var choice in choices)
            {
                Add(string.Format(UiText.Get("BottomBar.NewShellWith", "New {0}"), choice.Name), null, () => NewShellSession(choice));
            }
            for (var index = 0; index < sessions.Count; index++)
            {
                if (sessions[index].HasEnded)
                {
                    var position = index;
                    Add(string.Format(UiText.Get("BottomBar.CloseShell", "Close shell {0}: {1}"), index + 1, sessions[index].Title), null,
                        () => _shellPane!.CloseEndedSession(position));
                }
            }
        }
        items.Add(ContextMenuItem.Separator());
        Add(UiText.Get("BottomBar.FullScreenLog", "Full-screen command log"), _fullLog, () =>
        {
            if (!_fullLog)
            {
                ToggleCommandLog();
            }
        });
        return items;
    }

    /// <summary>The bar menu's choice of a bar: the full-screen log is left, and the shell remembers what it covers.</summary>
    private void ShowBarFromMenu(BottomBar bar)
    {
        _fullLog = false;
        if (bar == BottomBar.Shell && _bar != BottomBar.Shell)
        {
            RememberBeforeShell();
        }
        ShowBottomBar(bar);
    }

    /// <summary>The bar menu's New shell, and the assistant's: a pane with no session yet starts one by itself when shown.</summary>
    private void NewShellSession(ShellChoice? choice)
    {
        var first = _shellPane is null;
        EnsureShellPane();
        if (!first || choice is not null)
        {
            _shellPane?.NewSession(choice);
        }
        ShowBarFromMenu(BottomBar.Shell);
    }

    /// <summary>
    /// The assistant's open_shell: starts the named installed shell, or this place's own with <c>default</c>, in the bottom slot. The
    /// answer says what happened, for the model to read. Called on the idle pass.
    /// </summary>
    internal string StartShellForAssistant(string name)
    {
        var wanted = (name ?? string.Empty).Trim();
        if (Services.GetService<iConsole.Pty.IPseudoTerminalService>() is not { IsSupported: true })
        {
            return "Cannot start a shell: this system cannot run a terminal inside the window.";
        }
        if (wanted.Length == 0 || string.Equals(wanted, "default", StringComparison.OrdinalIgnoreCase))
        {
            NewShellSession(null);
            return "Started this place's own shell in the bottom bar.";
        }
        IReadOnlyList<ShellChoice> choices = ChooseShellLaunch().WorkingDirectory is not null ? ShellLaunch.InstalledLocalShells() : [];
        if (choices.Count == 0)
        {
            return $"Cannot start {wanted} here: no local shell is offered for this place, which runs its own shell. Use default.";
        }
        ShellChoice? choice = ShellChoiceMatcher.Find(choices, wanted);
        if (choice is null)
        {
            return $"No installed shell is called '{wanted}'. Installed here: {string.Join(", ", choices.Select(candidate => candidate.Name))}.";
        }
        NewShellSession(choice);
        return $"Started {choice.Name} in the bottom bar.";
    }

    private void RememberBeforeShell()
    {
        _barBeforeShell = _bar;
        _focusBeforeShell = Focused();
        if (IsPanelFocused)
        {
            _shellSide = ActiveSide;
        }
    }

    /// <summary>
    /// Esc in the AI bar with nothing to cancel or clear: the focus goes back to the file panel that had it, as Tab does.
    /// </summary>
    private void LeaveAiBar()
    {
        (_chatReturnSide == PanelSide.Right ? RightPanel : LeftPanel).Activate();
    }

    private IControl? Focused() => AiBar.IsFocused ? AiBar : Log.IsFocused ? Log : RightPanel.IsFocused ? RightPanel : LeftPanel.IsFocused ? LeftPanel : null;

    private void Focus(IControl? control)
    {
        if (control == AiBar && AiBar.IsVisible)
        {
            AiBar.SetFocus();
        }
        else if (control == Log && Log.IsVisible)
        {
            Log.SetFocus();
        }
        else if (control == RightPanel || (control is null && ActiveSide == PanelSide.Right))
        {
            RightPanel.Activate();
        }
        else
        {
            LeftPanel.Activate();
        }
    }

    private bool EnsureShellPane()
    {
        if (_shellPane is not null)
        {
            return true;
        }
        if (Services.GetService<iConsole.Pty.IPseudoTerminalService>() is not { IsSupported: true } terminals)
        {
            ViewModel.Status = "This system cannot run a terminal inside the window; Ctrl+O gives the shell the whole one.";
            return false;
        }
        var launcher = new Commands.PanelShellCommand(this, Services.GetRequiredService<iConsole.Interfaces.IContentModelService>(),
            Services.GetRequiredService<IInteractiveShellService>());
        _shellPane = new EmbeddedTerminalPane(terminals, launcher, ThemeService);
        ShellSlot.Add(_shellPane, SizeRule.Fill(1));
        return true;
    }

    private void ShowBottomBar(BottomBar bar)
    {
        if (bar == BottomBar.Shell && !EnsureShellPane())
        {
            return;
        }
        _bar = bar;
        LayoutBottomRows();
        OnInitializeLayout();
        switch (bar)
        {
            case BottomBar.Ai:
                AiBar.SetFocus();
                break;
            case BottomBar.CommandLine:
                Log.SetFocus();
                break;
            default:
                _shellPane!.SetFocus();
                _shellPane.EnsureStarted();
                break;
        }
    }

    /// <summary>
    /// The rows under the panels: the bar chosen, and the message and command lines only while they have something to say. Showing
    /// the screen makes every child visible, so this is set on each pass.
    /// </summary>
    private void LayoutBottomRows()
    {
        var changed = false;
        void Show(IControl control, bool visible)
        {
            if (control.IsVisible != visible)
            {
                control.IsVisible = visible;
                changed = true;
            }
        }

        Show(Panels, !_fullLog);
        Show(AiBar, !_fullLog && _bar == BottomBar.Ai);
        Show(Log, _fullLog || _bar == BottomBar.CommandLine);
        Show(ShellSlot, !_fullLog && _bar == BottomBar.Shell);
        Show(Status, !_fullLog && ViewModel.Status.Length > 0);
        Show(CommandLine, !_fullLog && _bar != BottomBar.CommandLine && ViewModel.CommandText.Length > 0);

        // The shell takes two fifths of the room between the menu and the key bar, at least four rows. Only while it is shown: a
        // hidden pane's height must not lay the screen out again when the window changes, under an open menu.
        var shellRows = _bar == BottomBar.Shell ? Math.Max(4, ((int)ViewSize.Height - 2) * 2 / 5) : _barRows.Shell;
        var rows = (Ai: AiBar.Rows, Log: _fullLog ? 0 : BarRows, Shell: shellRows);
        if (rows != _barRows)
        {
            _barRows = rows;
            var stack = AiBar.Parent as StackPanel;
            stack?.SetRule(AiBar, SizeRule.Fixed(rows.Ai));
            stack?.SetRule(Log, rows.Log == 0 ? SizeRule.Fill(1) : SizeRule.Fixed(rows.Log));
            stack?.SetRule(ShellSlot, SizeRule.Fixed(rows.Shell));
            changed = true;
        }
        if (changed)
        {
            // The panels take the room the bar leaves, so the whole screen is laid out again.
            OnInitializeLayout();
        }
    }
}
