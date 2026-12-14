using iConsole.Commands;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Shift+Alt+F1: the date, time and time zone window, with the world map.</summary>
public sealed class DateTimeCommand(MainScreen screen) : Command
{
    public override string Title => "Date, time and time zone";

    public override string Description => "Show the local and UTC date and time, the time zone and its offset, with a world map.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, true, true, false);

    public override async Task ExecuteAsync(object? args)
    {
        var theme = screen.Services.GetRequiredService<IThemeService>();
        await screen.ShowDialogAsync(new Dialogs.DateTimeDialog(theme, screen.Services));
    }
}
