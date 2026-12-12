using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.ScreenManagerDialog)]
public class ScreenManagerDialogCommand(IThemeService themeService) : Command
{
    public override string Title => "Screen manager";
    public override string Description => "Show and manage open screens.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F12, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        var dialog = new ScreenManagerDialog(themeService);
        if (Control is not null)
        {
            await Control.ShowDialogAsync(dialog);
        }
    }
}
