using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>The watchlist's letter keys act only on the watchlist: in the add flow the letters are typing.</summary>
public abstract class WatchlistCommand(StocksDialog dialog, ConsoleKey key) : Command
{
    protected StocksDialog Dialog => dialog;

    public override Key? Key { get; init; } = new(key, false, false, false);

    public override bool CanExecute() => base.CanExecute() && !dialog.ViewModel.IsAdding;
}

/// <summary>a: adds a stock.</summary>
public sealed class AddStockCommand(StocksDialog dialog) : WatchlistCommand(dialog, ConsoleKey.A)
{
    public override string Title => "Add";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.BeginAdding();
        return Task.CompletedTask;
    }
}

/// <summary>d or Delete: removes the stock under the cursor, after a y/n.</summary>
public sealed class RemoveStockCommand(StocksDialog dialog, ConsoleKey key) : WatchlistCommand(dialog, key)
{
    public override string Title => "Remove";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.AskRemove();
        return Task.CompletedTask;
    }
}

/// <summary>r: fetches the quotes now.</summary>
public sealed class RefreshQuotesCommand(StocksDialog dialog) : WatchlistCommand(dialog, ConsoleKey.R)
{
    public override string Title => "Refresh";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Refresh();
        return Task.CompletedTask;
    }
}
