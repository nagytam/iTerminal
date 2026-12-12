using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.Watch;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.WatchDialog)]
public class WatchDialogCommand(WatchDialog watchDialog) : ShowDialogCommand<WatchDialog>(watchDialog)
{
    public override string Title => "Watch";
    public override string Description => "Open the watch: a world clock, alarms, a stopwatch and timers.";

    // Ctrl+Shift+T. Key constructor order is (consoleKey, shift, alt, control).
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.T, true, false, true);
}
