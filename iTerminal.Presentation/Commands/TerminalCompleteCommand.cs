using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Controls.Terminals;

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Tab on the terminal command line: completes the word at the end of the line, or cycles the candidates a previous Tab
/// listed. With no word to complete, or a command running, it moves the focus on, as the terminal panel's Tab always did.
/// Run by the terminal panel's own key, and by the hot-key bar's button, which has no panel of its own and finds the
/// focused one.
/// </summary>
public class TerminalCompleteCommand : Command
{
    public override string Title => "Complete word";
    public override string Description =>
        "Complete the word at the end of the terminal command line, or cycle the candidates; with no word, move the focus on.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.Tab, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        var panel = Control as TerminalPanel ?? Control?.GetRootControl().GetFocusedControl() as TerminalPanel;
        if (panel is null)
        {
            return Task.CompletedTask;
        }

        if (!panel.CompleteCommandLine())
        {
            panel.OnHandleTabForward();
        }
        return Task.CompletedTask;
    }
}
