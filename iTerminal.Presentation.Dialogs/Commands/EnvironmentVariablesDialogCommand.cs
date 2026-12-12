using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.EnvVars;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.EnvironmentVariablesDialog)]
public class EnvironmentVariablesDialogCommand(EnvironmentVariablesDialog environmentVariablesDialog) : ShowDialogCommand<EnvironmentVariablesDialog>(environmentVariablesDialog)
{
    public override string Title => "Environment variables";
    public override string Description => "View, add, change and delete environment variables for this session, the user or the machine.";

    // Ctrl+Shift+H (Ctrl+Shift+E is the file encryption, Ctrl+Shift+X the password manager). Key constructor order is (consoleKey, shift, alt, control).
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.H, true, false, true);
}
