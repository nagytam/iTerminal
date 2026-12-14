using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Enter: opens the row under the cursor of the active panel.</summary>
public sealed class OpenCommand(MainScreen screen) : Command
{
    public override string Title => "Open";
    public override string Description => "Open the row under the cursor: a folder is entered, a file runs with its program.";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        var entry = screen.ActivePanel.CurrentEntry;
        if (entry is not null)
        {
            screen.ViewModel.Open(screen.ActiveSide, entry);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Backspace: shows the parent of the active panel's folder.</summary>
public sealed class GoUpCommand(MainScreen screen) : Command
{
    public override string Title => "Up";
    public override string Description => "Go up to the parent folder.";

    public override Key? Key { get; init; } = new(ConsoleKey.Backspace, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        screen.ViewModel.GoUp(screen.ActiveSide);
        return Task.CompletedTask;
    }
}
