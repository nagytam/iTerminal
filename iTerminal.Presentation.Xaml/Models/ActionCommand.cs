using iConsole.Commands;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A command a button shows and runs: its title and what it does.</summary>
public sealed class ActionCommand(string title, Action action) : Command
{
    public override string Title => title;

    public override Task ExecuteAsync(object? args)
    {
        action();
        return Task.CompletedTask;
    }
}
