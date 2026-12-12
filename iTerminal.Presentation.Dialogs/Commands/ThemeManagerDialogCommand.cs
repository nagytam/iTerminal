using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.ThemeManagerDialog)]
public class ThemeManagerDialogCommand(ThemeManagerDialog themeManagerDialog) : ShowDialogCommand<ThemeManagerDialog>(themeManagerDialog)
{
    public override string Title => "Themes";
    public override string Description => "Choose the colour theme.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F6, false, true, false);
}
