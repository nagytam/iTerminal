using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>A market terminal key: one call into the terminal's model.</summary>
public abstract class MarketTerminalCommand(MarketTerminalDialog dialog, ConsoleKey key) : Command
{
    protected MarketTerminalDialog Dialog => dialog;

    public override Key? Key { get; init; } = new(key, false, false, false);
}

/// <summary>Enter: looks the command line up, or shows the monitor's row.</summary>
public sealed class LookUpSecurityCommand(MarketTerminalDialog dialog) : MarketTerminalCommand(dialog, ConsoleKey.Enter)
{
    public override string Title => "Look up";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Submit();
        return Task.CompletedTask;
    }
}

/// <summary>F5: the quotes and the chart again.</summary>
public sealed class RefreshMarketCommand(MarketTerminalDialog dialog) : MarketTerminalCommand(dialog, ConsoleKey.F5)
{
    public override string Title => "Refresh";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Refresh();
        return Task.CompletedTask;
    }
}

/// <summary>F6: watches the security, or stops watching it.</summary>
public sealed class WatchSecurityCommand(MarketTerminalDialog dialog) : MarketTerminalCommand(dialog, ConsoleKey.F6)
{
    public override string Title => "Watch";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.ToggleWatch();
        return Task.CompletedTask;
    }
}

/// <summary>F8: the chart's next period.</summary>
public sealed class ChartPeriodCommand(MarketTerminalDialog dialog) : MarketTerminalCommand(dialog, ConsoleKey.F8)
{
    public override string Title => "Period";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.CycleRange();
        return Task.CompletedTask;
    }
}
