using iTerminal.Presentation.Services.DialogCommands;
using iConsole.Data;
using iTerminal.Presentation.Dialogs.ToDo;

namespace iTerminal.Presentation.Commands;

[CommandKind(DialogCommandKind.ToDoListDialog)]
public class ToDoListDialogCommand(ToDoListDialog toDoListDialog) : ShowDialogCommand<ToDoListDialog>(toDoListDialog)
{
    public override string Title => "To-do list";
    public override string Description => "Open the task list: subjects, due dates and priorities, with done tasks kept below.";

    // Ctrl+Y. Key constructor order is (consoleKey, shift, alt, control).
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.Y, false, false, true);
}
