using iConsole.Commands;
using iConsole.Data;

namespace iConsole.Xaml;

/// <summary>
/// A command with a key given in markup: <c>&lt;Button Key="F2" Command="{Command Greet}"/&gt;</c>. It answers to the key and runs
/// the inner command, which keeps its own title, so the log and the button read as before. A command's key is set in its
/// class, so the loader wraps the command rather than changing it. It logs once, as the wrapper.
/// </summary>
public sealed class KeyedCommand(ICommand inner, Key key) : Command
{
    public override string Title => inner.Title;

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => inner.CanExecute();

    // The wrapper's RunAsync logs the run once; the inner command runs without a second log entry.
    public override async Task ExecuteAsync(object? args)
    {
        if (inner is Command command)
        {
            await command.ExecuteAsync(args);
        }
        else
        {
            await inner.RunAsync(args);
        }
    }
}
