using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.SettingsDialog)]
public class SettingsDialogCommand(SettingsDialog settingsDialog) : ShowDialogCommand<SettingsDialog>(settingsDialog)
{
    public override string Title => "Settings";
    public override string Description => "Open application settings.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F8, true, false, false);
}
