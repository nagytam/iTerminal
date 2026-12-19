using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Ctrl+Shift+T: the watch.</summary>
public sealed class WatchCommand(MainScreen screen) : iConsole.Commands.Command
{
    public override string Title => "Watch";

    public override string Description => "Open the watch: a world clock, alarms, a stopwatch and timers.";

    public override Key? Key { get; init; } = new(ConsoleKey.T, true, false, true);

    public override Task ExecuteAsync(object? args)
    {
        var services = screen.Services;
        return screen.ShowDialogAsync(new Dialogs.WatchDialog(services.GetRequiredService<IThemeService>(), services,
            services.GetRequiredService<iConsole.Services.IDateTimeProviderService>(), services.GetRequiredService<WatchStore>(),
            services.GetRequiredService<WatchTimers>(), services.GetRequiredService<WatchStopwatch>()));
    }
}
