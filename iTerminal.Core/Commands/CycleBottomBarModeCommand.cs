using iConsole.Commands;
using iConsole.Data;
using iTerminal.Core.Controls.Contents;

namespace iTerminal.Core.Commands;

public class CycleBottomBarModeCommand(Content? content) : Command
{
    public override string Title => "AI bar / terminal bar / shell";
    public override string Description => "Move the bar under the panels through the AI prompt, the terminal command line and the shell pane, in turn.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.B, false, false, true);

    public override Task ExecuteAsync(object? args)
    {
        content?.CycleBottomBarMode();
        return Task.CompletedTask;
    }
}
