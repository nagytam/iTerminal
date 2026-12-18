using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Shift+Alt+F1 and the bar's [Calendar]: the date, time and time zone pop-up, with the world map. Not while it is shown.</summary>
public sealed class DateTimeCommand(MainScreen screen) : Command
{
    public override string Title => "Date, time and time zone";

    public override string Description => "Show the local and UTC date and time, the time zone and its offset, with a world map.";

    public override Key? Key { get; init; } = new(ConsoleKey.F1, true, true, false);

    public override bool CanExecute() => !screen.IsDateTimePopUpShown;

    public override Task ExecuteAsync(object? args)
    {
        screen.ShowDateTimePopUp();
        return Task.CompletedTask;
    }
}
