using iConsole.Commands;
using iConsole.Data;

namespace iConsole.Xaml.Test.Samples.Commands;

/// <summary>
/// The Greet button's command. The button takes its title and its hot key (F2) from here, and runs
/// <see cref="GreeterViewModel.Greet"/> when it is pressed.
/// </summary>
public sealed class GreetCommand(GreeterViewModel viewModel) : Command
{
    public override string Title => "Greet";

    public override Key? Key { get; init; } = new(ConsoleKey.F2, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        viewModel.Greet();
        return Task.CompletedTask;
    }
}
