using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.TaskManagerDialog)]
public class TaskManagerDialogCommand(TaskManagerDialog taskManagerDialog) : ShowDialogCommand<TaskManagerDialog>(taskManagerDialog)
{
    public override string Title => "Task manager";
    public override string Description => "Show background tasks and their progress.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.F9, false, false, false);
}
