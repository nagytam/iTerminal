using iConsole.Commands;
using iConsole.Data;
using iTerminal.Core.Controls.Contents;

namespace iTerminal.Core.Commands;

/// <summary>
/// Shows the embedded terminal under the file panels and gives it the focus; with it focused, hides it again. The shell keeps
/// running while the pane is hidden.
/// </summary>
public class ToggleEmbeddedTerminalCommand(Content? content) : Command
{
    public override string Title => "Embedded terminal";
    public override string Description => "Show or hide a shell under the file panels. It keeps running while hidden; with the pane focused, this key hides it.";

    // Ctrl+Shift+P: no other binding uses it, and the pane passes it on rather than sending it to the shell.
    public override Key? Key { get; init; } = new Key(ConsoleKey.P, true, false, true);

    public static bool IsToggleKey(Key keyEvent) =>
        keyEvent.ConsoleKey == ConsoleKey.P && keyEvent.Shift && !keyEvent.Alt && keyEvent.Control;

    public override Task ExecuteAsync(object? args)
    {
        content?.ToggleEmbeddedTerminal();
        return Task.CompletedTask;
    }
}
