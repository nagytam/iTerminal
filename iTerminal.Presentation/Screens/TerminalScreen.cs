using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Drivers;
using iConsole.Layouts;
using iConsole.Services;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Presentation.Controls.StatusBar;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Dialogs.Git;
using iTerminal.Presentation.Dialogs.PasswordManager;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Application.Hosting;
using iTerminal.Presentation.Hosting;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using System.Collections.Generic;

namespace iTerminal.Presentation.Screens;

public class TerminalScreen : iConsole.Screens.Screen
{
    private readonly IConsoleDriver _consoleDriver;
    private readonly MenuBar? _menuBar;
    private readonly Content? _content;
    private readonly TerminalStatusBar? _statusBar;
    private readonly StartupWarningService _startupWarningService;
    private readonly IDatabaseLocation? _databaseLocation;
    private readonly GitClientDialog? _gitClientDialog;
    private readonly NetworkBrowserDialog? _networkBrowserDialog;
    private readonly ISettingsService _settingsService;
    private readonly ToastHost? _toastHost;
    private readonly RuntimeDependencyDialog? _runtimeDependencyDialog;

    public TerminalScreen(
        IConsoleDriver consoleDriver,
        TerminalMenuBar menuBar,
        Content content,
        TerminalStatusBar statusBar,
        IThemeService themeService,
        StartupWarningService startupWarningService,
        GitClientDialog gitClientDialog,
        NetworkBrowserDialog networkBrowserDialog,
        ISettingsService settingsService,
        ToastHost? toastHost = null,
        RuntimeDependencyDialog? runtimeDependencyDialog = null,
        ToolTipHost? toolTipHost = null,
        HoverPanelHost? hoverPanelHost = null,
        iConsole.Graphics.SixelOverlay? sixelOverlay = null,
        IDatabaseLocation? databaseLocation = null,
        ScreenSavers.ScreenSaverOverlay? screenSaverOverlay = null)
        : base(consoleDriver, themeService)
    {
        _databaseLocation = databaseLocation;
        _consoleDriver = consoleDriver ?? NullConsoleDriver.Instance;
        Title = ApplicationInfo.Title;
        _menuBar = menuBar;
        _content = content;
        _statusBar = statusBar;
        _startupWarningService = startupWarningService;
        _gitClientDialog = gitClientDialog;
        _networkBrowserDialog = networkBrowserDialog;
        _settingsService = settingsService;
        _toastHost = toastHost;
        _runtimeDependencyDialog = runtimeDependencyDialog;
        if (menuBar is not null)
        {
            AddControl(menuBar);
        }
        if (content is not null)
        {
            AddControl(content);
        }
        if (statusBar is not null)
        {
            AddControl(statusBar);
        }
        // The Sixel feature flag is a setting, read each time a picture is about to be drawn.
        iConsole.Graphics.TerminalGraphics.EnabledSource = () => settingsService?.GetAsBool(iTerminal.Domain.Data.Settings.SixelEnabled, true) ?? true;
        AddControl(new SplashDialog(themeService, sixelOverlay, iTerminal.Application.Hosting.ApplicationInfo.Version));
        if (toastHost is not null)
        {
            AddControl(toastHost);
        }
        // Last, so a tooltip is drawn over everything else on the screen.
        if (toolTipHost is not null)
        {
            AddControl(toolTipHost);
        }
        // Hover panels after the tooltips, so a panel is drawn over a tip.
        if (hoverPanelHost is not null)
        {
            AddControl(hoverPanelHost);
        }
        // Last of all: the screen saver covers everything, and while it runs it is the control that takes the keys.
        if (screenSaverOverlay is not null)
        {
            AddControl(screenSaverOverlay);
        }
    }

    /// <summary>
    /// A click on a toast goes to the toast. The toasts are drawn over the panels, and the base
    /// implementation offers a click to the children in the order they were added — the panel under
    /// the toast would take it first.
    /// </summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (_toastHost is not null && await _toastHost.HandleMouseEventAsync(mouseEvent))
        {
            return true;
        }

        return await base.HandleMouseEventAsync(mouseEvent);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Global shortcut: Ctrl+G opens the Git client regardless of which panel has focus.
        // Handled here, before delegating to the focused child, because a focused terminal
        // otherwise swallows the key in its catch-all input handler. When another modal dialog
        // is already open the input router targets that dialog instead of the screen, so this
        // intercept correctly does not fire inside other dialogs.
        if (_gitClientDialog is not null
            && keyEvent.ConsoleKey == ConsoleKey.G
            && keyEvent.Control && !keyEvent.Shift && !keyEvent.Alt)
        {
            await ShowDialogAsync(_gitClientDialog);
            return true;
        }

        // Global shortcut: Alt+Shift+F8 opens the Network Browser, same reasoning as Ctrl+G above. Ctrl+N is the
        // Navigate menu's hot key and must reach the menu from a file panel.
        if (_networkBrowserDialog is not null
            && keyEvent.ConsoleKey == ConsoleKey.F8
            && keyEvent.Alt && keyEvent.Shift && !keyEvent.Control)
        {
            await ShowDialogAsync(_networkBrowserDialog);
            return true;
        }

        // Alt+F10 opens the menu bar from the embedded shell, the same reasoning again. A running shell takes every key, Ctrl+F
        // and Ctrl+E included (they are its readline keys), so the menu hot keys never reach the bar from there.
        if (_menuBar is not null
            && keyEvent.ConsoleKey == ConsoleKey.F10
            && keyEvent.Alt && !keyEvent.Shift && !keyEvent.Control)
        {
            _menuBar.OpenFirstMenu();
            return true;
        }

        // Alt+E, Alt+N and Alt+H open the Edit, Navigate and Help menus from the shell. Readline binds Alt+F, Alt+B and
        // Alt+T (word movement and transpose), so those are not taken: File stays on Alt+F10, and Tools is one arrow away.
        // Only while the shell has the focus: from a file panel Alt+letter is type-to-search, and must reach the panel.
        if (_menuBar is not null
            && GetRootControl().GetFocusedControl() is EmbeddedTerminalPane
            && keyEvent.Alt && !keyEvent.Shift && !keyEvent.Control
            && keyEvent.ConsoleKey is ConsoleKey.E or ConsoleKey.N or ConsoleKey.H
            && _menuBar.OpenMenuWithHotKey((char)keyEvent.ConsoleKey))
        {
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override async Task OnInitializeAsync()
    {
        // Before anything is drawn, so the first frame is already in the chosen colours.
        iConsole.Diagnostics.StartupTrace.Mark("terminal-screen-init");
        ThemePersistence.Restore(ThemeService, _settingsService);
        iConsole.Diagnostics.StartupTrace.Mark("theme-restored");

        await base.OnInitializeAsync();
        iConsole.Diagnostics.StartupTrace.Mark("terminal-screen-base-init");

        // The start-up dialogs wait until the splash has been seen and closed. They are shown from a task, so this
        // method returns at once and the splash is not held back.
        _ = ShowStartupDialogsAfterSplashAsync();
    }

    /// <summary>The start-up dialogs open this long after start-up: the splash first, then a short pause.</summary>
    internal static readonly TimeSpan StartupDialogDelay = SplashDialog.DisplayTime + TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Offers the runtime dependencies (a component the features need is missing, or a newer one can be installed;
    /// skipping a version, or installing, keeps it from being offered again), then the start-up warnings. Both
    /// open over the panels once the splash is gone.
    /// </summary>
    private async Task ShowStartupDialogsAfterSplashAsync()
    {
        await Task.Delay(StartupDialogDelay);

        if (_runtimeDependencyDialog is not null && _runtimeDependencyDialog.ShouldOpenAtStartup)
        {
            await ShowDialogAsync(_runtimeDependencyDialog);
        }

        if (_startupWarningService.Warnings.Count > 0)
        {
            // An instance running on the in-memory database was locked out by another one: offer to stop it.
            var dialog = new StartupWarningDialog(
                _startupWarningService.Warnings,
                ThemeService,
                _databaseLocation is { IsInMemory: true } location ? location.StopOtherInstance : null);
            await ShowDialogAsync(dialog);
        }
    }

    public override void OnWindowSizeChanged(object? sender, Size size)
    {
        ViewSize = size;
        OnInitializeLayout();
    }

    public override void OnInitializeLayout()
    {
        Layout.Fill(_consoleDriver, this);
        if (_content is not null)
        {
            _content.ViewSize = new Size(ViewSize.Width, ViewSize.Height - 2);
        }
        base.OnInitializeLayout();
        var controls = new List<IControl>();
        if (_menuBar is not null)
        {
            controls.Add(_menuBar);
        }
        if (_content is not null)
        {
            controls.Add(_content);
        }
        if (_statusBar is not null)
        {
            controls.Add(_statusBar);
        }
        if (controls.Count > 0)
        {
            Layout.StackVertical(controls);
        }
    }
}
