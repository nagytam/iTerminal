using iConsole.Commands;
using iConsole.Data;
using iConsole.Interfaces;

namespace iTerminal.Presentation.Commands;

public class RefreshCommand(IContentModel contentModel) : Command
{
    public override string Title => "Refresh";
    public override string Description => "Reload the current folder content.";

    public override Key? Key { get; init; } =
        new Key(ConsoleKey.R, false, false, true);

    public override Task ExecuteAsync(object? args)
    {
        contentModel?.Refresh(true);
        return Task.CompletedTask;
    }
}
