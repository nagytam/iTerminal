using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.SystemSettingsDialog)]
public class SystemSettingsDialogCommand(SystemSettingsDialog systemSettingsDialog) : ShowDialogCommand<SystemSettingsDialog>(systemSettingsDialog)
{
    public override string Title => "System settings";
    public override string Description => "Change the computer name, workgroup, environment variables and time zone.";

    // Key ctor is (consoleKey, shift, alt, control).
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F10, true, false, true);
}
