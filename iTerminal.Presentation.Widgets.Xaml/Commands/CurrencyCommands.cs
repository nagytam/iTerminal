using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>F5 in the currency converter: downloads the rates on a background task.</summary>
public sealed class RefreshRatesCommand(CurrencyModel model) : Command
{
    public override string Title => "Refresh rates";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        model.StartRefresh();
        return Task.CompletedTask;
    }
}

/// <summary>F6 in the currency converter: swaps the two currencies.</summary>
public sealed class SwapCurrenciesCommand(CurrencyModel model) : Command
{
    public override string Title => "Swap";

    public override Key? Key { get; init; } = new(ConsoleKey.F6, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        model.Swap();
        return Task.CompletedTask;
    }
}
