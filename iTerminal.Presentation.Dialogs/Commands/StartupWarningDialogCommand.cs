using iTerminal.Presentation.Dialogs;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;
using iConsole.Localization;
using iTerminal.Presentation.Services.DialogCommands;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// The start-up warnings, shown once the splash is gone. The dialog is built here from the warnings it is given, so the
/// screen does not name the dialog.
/// </summary>
[CommandKind(DialogCommandKind.StartupWarningDialog)]
public class StartupWarningDialogCommand(IReadOnlyList<string> warnings, IThemeService themeService, Func<string?>? stopOtherInstance = null) : Command
{
    public override string Title => "Warning";

    // Started by the screen after the splash, never from a menu or a hot key.
    public override Key? Key { get; init; } = null;

    public override async Task ExecuteAsync(object? args)
    {
        if (Control is null)
        {
            return;
        }

        await Control.ShowDialogAsync(new StartupWarningDialog(warnings, themeService, stopOtherInstance));
    }
}
