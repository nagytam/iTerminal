using iConsole.Controls;
using iConsole.Data;
using iConsole.Layouts;
using iConsole.Services;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Shell;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Extensions;
using System.Diagnostics;
using iConsole.Interfaces;

namespace iTerminal.Presentation.Controls.Contents;

public class Content : Window, IContent
{
    public const string Left = "LeftPanel";
    public const string Right = "RightPanel";

    private readonly FilePanel? _leftPanel;
    private readonly FilePanel? _rightPanel;
    private readonly IBottomBar? _aiPromptBar;
    private readonly TerminalPanel? _terminalPanel;
    private readonly EmbeddedTerminalPane? _embeddedPane;
    private readonly int _barHeight;
    private bool _showTerminalPanel = false;
    private bool _panelZoomed;
    private FilePanel? _zoomedPanel;
    private BottomBarMode _bottomBarMode = BottomBarMode.Ai;

    /// <summary>What had focus when the full-screen terminal was opened, so closing it goes back there.</summary>
    private iConsole.Controls.IControl? _focusBeforeTerminal;

    /// <summary>What had focus when the shell was opened from the bottom slot, so Ctrl+Shift+P goes back there.</summary>
    private iConsole.Controls.IControl? _focusBeforeEmbedded;

    /// <summary>The bottom-slot mode that Ctrl+Shift+P returns to when it leaves the shell.</summary>
    private BottomBarMode _modeBeforeShell = BottomBarMode.Ai;

    /// <summary>Where a new shell and the shell's own place come from; null when there is no shell.</summary>
    private readonly InteractiveShellCommand? _shellCommand;

    public Content(
        FilePanelFactory filePanelFactory,
        TerminalPanel terminalPanel,
        IContentModelService contentModelService,
        IThemeService themeService,
        IBottomBarContribution? bottomBar = null,
        InteractiveShellCommand? shellCommand = null,
        ISettingsService? settingsService = null,
        INotificationService? notificationService = null,
        EmbeddedTerminalPane? embeddedTerminal = null,
        IPopoverService? popoverService = null)
        : base(themeService)
    {
        Name = nameof(Content);
        _leftPanel = filePanelFactory?.Create(Left);
        _rightPanel = filePanelFactory?.Create(Right);
        _aiPromptBar = bottomBar?.Bar;
        _terminalPanel = terminalPanel;
        _embeddedPane = embeddedTerminal;
        _shellCommand = shellCommand;
        _barHeight = bottomBar?.BarHeight ?? 5;

        if (_leftPanel is not null) AddControl(_leftPanel);
        if (_rightPanel is not null) AddControl(_rightPanel);
        if (_aiPromptBar is not null)
        {
            AddControl(_aiPromptBar);
            _aiPromptBar.PreferredHeightChanged += OnBarHeightChanged;
        }
        if (terminalPanel is not null) AddControl(terminalPanel);
        if (_embeddedPane is not null)
        {
            AddControl(_embeddedPane);
            _embeddedPane.IsVisible = false;
        }

        AddCommand(new SwitchPanelsCommand(contentModelService));
        AddCommand(new SameFolderInOtherPanelCommand(contentModelService));
        if (settingsService is not null)
        {
            AddCommand(new ToggleHiddenFilesCommand(contentModelService, settingsService, notificationService));
        }
        if (settingsService is not null)
        {
            AddCommand(new ReverseSortCommand(contentModelService, settingsService));
        }
        AddCommand(new ToggleTerminalCommand(this));
        AddCommand(new ToggleEmbeddedTerminalCommand(this));
        AddCommand(new TogglePanelZoomCommand(this));
        if (shellCommand is not null)
        {
            AddCommand(shellCommand);
        }
        AddCommand(new CycleBottomBarModeCommand(this));
        if (popoverService is not null)
        {
            AddCommand(new SwitchBottomBarCommand(this, popoverService, themeService));
        }

        _leftPanel?.SetFocus();
        if (_terminalPanel is not null) _terminalPanel.IsVisible = false;
    }

    /// <summary>
    /// The bottom bar's height: the configured one, except an AI bar with no model behind it, which
    /// needs a single row — the panels get the rest. The terminal bar always keeps its height.
    /// </summary>
    internal int BarHeight =>
        _bottomBarMode == BottomBarMode.Ai && _aiPromptBar is not null
            ? _aiPromptBar.PreferredHeight(_barHeight)
            : _barHeight;

    private void OnBarHeightChanged(object? sender, EventArgs e)
    {
        OnInitializeLayout();
        GetRootControl()?.Refresh();
    }

    /// <summary>What fills the bottom of the screen now; a workspace saves it and puts it back.</summary>
    public iTerminal.Domain.Model.Workspaces.WorkspaceBar CurrentBar
    {
        get
        {
            if (_showTerminalPanel) return iTerminal.Domain.Model.Workspaces.WorkspaceBar.FullTerminal;
            return _bottomBarMode switch
            {
                BottomBarMode.Terminal => iTerminal.Domain.Model.Workspaces.WorkspaceBar.Terminal,
                BottomBarMode.Shell or BottomBarMode.PowerShell => iTerminal.Domain.Model.Workspaces.WorkspaceBar.Shell,
                _ => iTerminal.Domain.Model.Workspaces.WorkspaceBar.Ai,
            };
        }
    }

    /// <summary>The bottom-slot modes that exist here: the shell is only one when its pane was given.</summary>
    private bool HasShell => _embeddedPane is not null;

    /// <summary>
    /// Ctrl+B's next mode: AI prompt, command line, the shell when there is one, the PowerShell session when one is open and
    /// the shell is not already showing it, and back to the AI prompt. A mode the content lacks is skipped.
    /// </summary>
    private BottomBarMode NextBottomBarMode(BottomBarMode mode)
    {
        var afterShell = PowerShellStopAvailable ? BottomBarMode.PowerShell : BottomBarMode.Ai;
        return mode switch
        {
            BottomBarMode.Ai => BottomBarMode.Terminal,
            BottomBarMode.Terminal => HasShell ? BottomBarMode.Shell : afterShell,
            BottomBarMode.Shell => afterShell,
            _ => BottomBarMode.Ai,
        };
    }

    /// <summary>
    /// The PowerShell stop is offered only while a PowerShell session is open in the pane, and the shell is not already on it:
    /// the stop is for the session the user opened (Ctrl+Shift+F, New, PowerShell), not for every installed copy of pwsh.
    /// </summary>
    private bool PowerShellStopAvailable =>
        HasShell && _embeddedPane!.IndexOfSession(ShellLaunch.IsPowerShell) >= 0 && !_embeddedPane.ActiveSessionMatches(ShellLaunch.IsPowerShell);

    /// <summary>True for the modes that show the shell pane: the shell itself and the PowerShell session.</summary>
    private static bool IsShellMode(BottomBarMode mode) => mode is BottomBarMode.Shell or BottomBarMode.PowerShell;

    public void ToggleTerminalPanel()
    {
        if (!_showTerminalPanel)
        {
            iConsole.Controls.IControl?[] candidates = [_leftPanel, _rightPanel, _aiPromptBar, _terminalPanel];
            _focusBeforeTerminal = candidates.FirstOrDefault(c => c is { IsFocused: true });
        }

        _showTerminalPanel = !_showTerminalPanel;
        ApplyVisibility();

        if (_showTerminalPanel)
        {
            _terminalPanel?.SetFocus();
        }
        else
        {
            // Back to where the user was: it always used to be the left panel, so opening the
            // terminal from the right panel and closing it again moved the cursor across.
            var previous = _focusBeforeTerminal is { IsVisible: true } ? _focusBeforeTerminal : _leftPanel;
            previous?.SetFocus();
        }

        OnInitializeLayout();
        StateHasChanged();
    }

    /// <summary>
    /// Ctrl+B: moves the bottom slot to its next mode (AI prompt, command line, shell) and gives that mode the focus. Ignored
    /// while the command log is full screen.
    /// </summary>
    public void CycleBottomBarMode()
    {
        if (_showTerminalPanel) return;
        ShowBottomBarMode(NextBottomBarMode(_bottomBarMode));
    }

    /// <summary>Puts <paramref name="mode"/> in the bottom slot and focuses it. The shell starts when it is first shown.</summary>
    private void ShowBottomBarMode(BottomBarMode mode)
    {
        _bottomBarMode = mode;
        ApplyVisibility();

        switch (mode)
        {
            case BottomBarMode.Terminal:
                _terminalPanel?.SetFocus();
                break;
            case BottomBarMode.Shell:
                _embeddedPane?.EnsureStarted();
                _embeddedPane?.SetFocus();
                break;
            case BottomBarMode.PowerShell:
                if (_embeddedPane is not null)
                {
                    var index = _embeddedPane.IndexOfSession(ShellLaunch.IsPowerShell);
                    if (index >= 0) _embeddedPane.ActivateSession(index);
                    _embeddedPane.SetFocus();
                }
                break;
            default:
                _aiPromptBar?.SetFocus();
                break;
        }

        OnInitializeLayout();
        StateHasChanged();
    }

    public void ShowFilePanels()
    {
        _showTerminalPanel = false;
        _bottomBarMode = BottomBarMode.Ai;
        ApplyVisibility();
        _leftPanel?.SetFocus();
        OnInitializeLayout();
        StateHasChanged();
    }

    public void ShowFullTerminal()
    {
        _showTerminalPanel = true;
        ApplyVisibility();
        _terminalPanel?.SetFocus();
        OnInitializeLayout();
        StateHasChanged();
    }

    public void ShowTerminalBar()
    {
        _showTerminalPanel = false;
        ShowBottomBarMode(BottomBarMode.Terminal);
    }

    public void ShowAiBar()
    {
        _showTerminalPanel = false;
        ShowBottomBarMode(BottomBarMode.Ai);
    }

    /// <summary>Shows the shell in the bottom slot and focuses it; a workspace that saved the shell puts it back this way.</summary>
    public void ShowShellBar()
    {
        if (!HasShell) return;
        _showTerminalPanel = false;
        ShowBottomBarMode(BottomBarMode.Shell);
    }

    /// <summary>Whether the command line is on screen: the terminal bar, or the full-screen terminal.</summary>
    public bool IsCommandLineVisible =>
        _terminalPanel is not null && _terminalPanel.IsVisible;

    /// <summary>
    /// Shows the terminal bar when the AI bar is up, without moving focus - what a name copied
    /// from a panel to the command line needs, since the user stays in the panel. A no-op while
    /// the command line is already on screen.
    /// </summary>
    public void RevealCommandLine()
    {
        if (_terminalPanel is null || IsCommandLineVisible)
        {
            return;
        }

        _showTerminalPanel = false;
        _bottomBarMode = BottomBarMode.Terminal;
        ApplyVisibility();
        OnInitializeLayout();
        StateHasChanged();
    }

    /// <summary>
    /// Ctrl+Shift+Z: the focused file panel takes the whole width and the other is hidden (its listing is kept). Toggled
    /// again, both come back. Focus moves to the panel that stays, if it was on the hidden one.
    /// </summary>
    public void ToggleZoomedPanel()
    {
        if (_leftPanel is null || _rightPanel is null)
        {
            return;
        }

        _panelZoomed = !_panelZoomed;
        if (_panelZoomed)
        {
            _zoomedPanel = _rightPanel.IsFocused ? _rightPanel : _leftPanel;
        }
        else
        {
            _zoomedPanel = null;
        }

        ApplyVisibility();
        if (_panelZoomed && _zoomedPanel is not null && !_zoomedPanel.IsFocused)
        {
            _zoomedPanel.SetFocus();
        }

        OnInitializeLayout();
        StateHasChanged();
    }

    /// <summary>
    /// Ctrl+Shift+P: opens the shell in the bottom slot and focuses it. With the shell focused, it leaves the shell for the mode
    /// it came from and returns the focus to where it was; with the shell shown but not focused, it focuses it. It is not
    /// shown over the full-screen command log.
    /// </summary>
    public void ToggleEmbeddedTerminal()
    {
        if (!HasShell || _showTerminalPanel) return;

        if (!IsShellMode(_bottomBarMode))
        {
            RememberBeforeShell();
            ShowBottomBarMode(BottomBarMode.Shell);
        }
        else if (_embeddedPane!.IsFocused)
        {
            _bottomBarMode = _modeBeforeShell;
            ApplyVisibility();
            var previous = _focusBeforeEmbedded is { IsVisible: true } ? _focusBeforeEmbedded : _leftPanel;
            previous?.SetFocus();
            OnInitializeLayout();
            StateHasChanged();
        }
        else
        {
            _embeddedPane.SetFocus();
        }
    }

    /// <summary>Notes the focus and the bar before the shell is shown, so Ctrl+Shift+P returns to them.</summary>
    private void RememberBeforeShell()
    {
        iConsole.Controls.IControl?[] candidates = [_leftPanel, _rightPanel, _aiPromptBar, _terminalPanel];
        _focusBeforeEmbedded = candidates.FirstOrDefault(c => c is { IsFocused: true });
        _modeBeforeShell = _bottomBarMode;
    }

    /// <summary>Whether the pane holds a shell at all: the switcher lists shells only then.</summary>
    public bool HasShellPane => HasShell;

    /// <summary>The shells in the pane, in tab order, for the switcher.</summary>
    public IReadOnlyList<EmbeddedShellInfo> ShellSessions => _embeddedPane?.Sessions() ?? [];

    /// <summary>
    /// The programs the switcher offers to start in the focused panel's folder: the ones installed here, or none when that
    /// place runs its shell elsewhere (a container, a remote host), since the shell is then that place's own.
    /// </summary>
    public IReadOnlyList<ShellChoice> ShellChoicesHere() =>
        _shellCommand?.ChooseLaunch().WorkingDirectory is not null ? ShellLaunch.InstalledLocalShells() : [];

    /// <summary>Shows the shell at <paramref name="index"/> in the bottom slot and focuses it. A shell that has ended starts again.</summary>
    public void ShowShellSession(int index)
    {
        if (!HasShell || index < 0 || index >= ShellSessions.Count) return;

        if (!IsShellMode(_bottomBarMode) && !_showTerminalPanel) RememberBeforeShell();
        _showTerminalPanel = false;
        _embeddedPane!.ActivateSession(index);
        ShowBottomBarMode(BottomBarMode.Shell);
    }

    /// <summary>Starts another shell (<paramref name="choice"/>, or the place's own when null) and shows it in the bottom slot.</summary>
    public void NewShellSession(ShellChoice? choice)
    {
        if (!HasShell) return;

        if (!IsShellMode(_bottomBarMode) && !_showTerminalPanel) RememberBeforeShell();
        _showTerminalPanel = false;
        _embeddedPane!.NewSession(choice);
        ShowBottomBarMode(BottomBarMode.Shell);
    }

    /// <summary>Removes the ended shell at <paramref name="index"/>; a running one is left alone.</summary>
    public bool CloseEndedShellSession(int index) => HasShell && _embeddedPane!.CloseEndedSession(index);

    /// <summary>The height of the bottom slot while the shell is in it: two fifths of the screen, at least four rows.</summary>
    private int ShellPaneHeight
    {
        get
        {
            var height = (int)ViewSize.Height;
            return Math.Min(height, Math.Max(4, height * 2 / 5));
        }
    }

    public void FocusLeftPanel() => _leftPanel?.SetFocus();
    public void FocusRightPanel() => _rightPanel?.SetFocus();
    public void FocusAiBar() => _aiPromptBar?.SetFocus();
    public void FocusTerminalBar() => _terminalPanel?.SetFocus();

    private void ApplyVisibility()
    {
        if (_showTerminalPanel)
        {
            if (_leftPanel is not null) _leftPanel.IsVisible = false;
            if (_rightPanel is not null) _rightPanel.IsVisible = false;
            if (_aiPromptBar is not null) _aiPromptBar.IsVisible = false;
            if (_terminalPanel is not null) _terminalPanel.IsVisible = true;
            if (_embeddedPane is not null) _embeddedPane.IsVisible = false;
        }
        else
        {
            if (_leftPanel is not null) _leftPanel.IsVisible = !_panelZoomed || _zoomedPanel == _leftPanel;
            if (_rightPanel is not null) _rightPanel.IsVisible = !_panelZoomed || _zoomedPanel == _rightPanel;
            // Exactly one bottom-slot mode is on screen. The shell keeps its session while it is hidden.
            if (_aiPromptBar is not null) _aiPromptBar.IsVisible = _bottomBarMode == BottomBarMode.Ai;
            if (_terminalPanel is not null) _terminalPanel.IsVisible = _bottomBarMode == BottomBarMode.Terminal;
            if (_embeddedPane is not null) _embeddedPane.IsVisible = IsShellMode(_bottomBarMode);
        }
    }

    public override void OnWindowSizeChanged(object? sender, iConsole.Data.Size size)
    {
        ViewSize = size;
        OnInitializeLayout();
    }

    public override void OnInitializeLayout()
    {
        Debug.Assert(ViewSize.Width >= 0);
        Debug.Assert(ViewSize.Height >= 0);

        if (_showTerminalPanel)
        {
            if (_terminalPanel is not null)
            {
                _terminalPanel.ViewSize = new Size(ViewSize.Width, ViewSize.Height);
                _terminalPanel.Position = new Position(0, 0);
            }
        }
        else
        {
            // The bottom slot is one of: the AI bar, the command line, or the shell pane (which takes two fifths).
            var shellShown = IsShellMode(_bottomBarMode) && _embeddedPane is not null;
            var slotHeight = shellShown ? ShellPaneHeight : BarHeight;
            var panelHeight = Math.Max(0, ViewSize.Height - slotHeight);
            if (_leftPanel is not null)
                _leftPanel.ViewSize = new Size(ViewSize.Width / 2, panelHeight);
            // The remainder, not another half: at an odd width two halves left the last column to
            // nobody, and nothing ever repainted it.
            if (_rightPanel is not null)
                _rightPanel.ViewSize = new Size(ViewSize.Width - ViewSize.Width / 2, panelHeight);
            if (_panelZoomed && _zoomedPanel is not null)
                _zoomedPanel.ViewSize = new Size(ViewSize.Width, panelHeight);

            var slotPosition = new Position(0, panelHeight);
            var slotSize = new Size(ViewSize.Width, slotHeight);
            if (_embeddedPane is not null && shellShown)
            {
                _embeddedPane.ViewSize = slotSize;
                _embeddedPane.Position = slotPosition;
            }

            if (_aiPromptBar is not null)
            {
                _aiPromptBar.ViewSize = new Size(ViewSize.Width, BarHeight);
                _aiPromptBar.Position = slotPosition;
            }
            if (_terminalPanel is not null && _bottomBarMode == BottomBarMode.Terminal)
            {
                _terminalPanel.ViewSize = slotSize;
                _terminalPanel.Position = slotPosition;
            }
            if (_panelZoomed && _zoomedPanel is not null)
                Layout.StackHorizontal([_zoomedPanel]);
            else if (_leftPanel is not null && _rightPanel is not null)
                Layout.StackHorizontal([_leftPanel, _rightPanel]);
        }

        base.OnInitializeLayout();

        // Re-apply inline terminal size after base call because TerminalPanel.OnInitializeLayout
        // auto-sizes itself to the full parent. This override restores the bar dimensions.
        if (!_showTerminalPanel && _bottomBarMode == BottomBarMode.Terminal && _terminalPanel is not null)
        {
            var panelHeight = Math.Max(0, ViewSize.Height - _barHeight);
            _terminalPanel.ViewSize = new Size(ViewSize.Width, _barHeight);
            _terminalPanel.Position = new Position(0, panelHeight);
        }
    }
}
