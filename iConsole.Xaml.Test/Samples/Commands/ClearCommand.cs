using iConsole.Commands;
using iConsole.Data;

namespace iConsole.Xaml.Test.Samples.Commands;

/// <summary>
/// The Clear button's command. It is enabled only while there is something to clear, which the button shows by its state;
/// its hot key is F4.
/// </summary>
public sealed class ClearCommand(GreeterViewModel viewModel) : Command
{
    public override string Title => "Clear";

    public override Key? Key { get; init; } = new(ConsoleKey.F4, false, false, false);

    public override bool CanExecute() => viewModel.Name.Length > 0 || viewModel.Greeting.Length > 0;

    public override Task ExecuteAsync(object? args)
    {
        viewModel.Clear();
        return Task.CompletedTask;
    }
}
