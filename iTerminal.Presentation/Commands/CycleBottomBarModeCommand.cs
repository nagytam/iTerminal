using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Controls.Contents;

namespace iTerminal.Presentation.Commands;

public class CycleBottomBarModeCommand(Content? content) : Command
{
    public override string Title => "AI bar / terminal bar / shell";
    public override string Description => "Move the bar under the panels through the AI prompt, the terminal command line, the shell pane and an open PowerShell session, in turn.";

    // Ctrl+B. The shell pane passes it on rather than sending it to the program (see IsCycleKey), so it reaches this command
    // from the AI bar, the command line and the shell alike.
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.B, false, false, true);

    /// <summary>
    /// True for the cycle chord. The embedded shell takes every key a program might use, so it asks this before it forwards one:
    /// without that, Ctrl+B typed in the shell was sent to the program (readline's backward-char) and never cycled the bar.
    /// </summary>
    public static bool IsCycleKey(Key keyEvent) =>
        keyEvent.ConsoleKey == ConsoleKey.B && keyEvent.Control && !keyEvent.Shift && !keyEvent.Alt;

    public override Task ExecuteAsync(object? args)
    {
        content?.CycleBottomBarMode();
        return Task.CompletedTask;
    }
}
