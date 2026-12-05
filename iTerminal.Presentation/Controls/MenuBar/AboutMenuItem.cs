using iConsole.Commands;
using iConsole.Controls;
using iConsole.Dialogs;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Jobs;

namespace iTerminal.Presentation.Controls.MenuBar;

public class AboutMenuItem : MenuItem
{
    public AboutMenuItem(
        HelpDialog helpDialog,
        AboutDialog aboutDialog,
        IThemeService themeService,
        CommandPaletteDialog? commandPaletteDialog = null,
        UpdateCheckJob? updateCheckJob = null)
        : base("Help", null, [], themeService)
    {
        HotKeyChar = 'H';
        AddMenuItem(new MenuItem("Help\tF1",  new HelpDialogCommand(helpDialog), [], themeService));
        if (commandPaletteDialog is not null)
        {
            AddMenuItem(new MenuItem("Command Palette\tShift+F1", new CommandPaletteDialogCommand(commandPaletteDialog), [], themeService));
        }
        AddMenuItem(new MenuItem("-", null, [], themeService));
        if (updateCheckJob is not null)
        {
            AddMenuItem(new MenuItem(UiText.Get("Menu.CheckForUpdates", "Check for Updates"), new CheckForUpdatesCommand(updateCheckJob), [], themeService));
            AddMenuItem(new MenuItem("-", null, [], themeService));
        }
        AddMenuItem(new MenuItem("About\tCtrl+Shift+Alt+F1", new AboutDialogCommand(aboutDialog), [], themeService));
    }
}

