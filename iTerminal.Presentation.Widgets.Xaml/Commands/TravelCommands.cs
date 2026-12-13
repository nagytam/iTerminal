using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>Enter in the search box: the search F6 or F7 chose. Declines Enter elsewhere, so a stop's Enter shows its departures.</summary>
public sealed class SearchTimetableCommand(TravelDialog dialog) : Command
{
    public override string Title => "Search";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.IsQueryFocused;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.Search();
        return Task.CompletedTask;
    }
}

/// <summary>Enter on a stop: its next departures.</summary>
public sealed class ShowDeparturesCommand(TravelDialog dialog) : Command
{
    public override string Title => "Departures";

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.ShowDepartures();
        return Task.CompletedTask;
    }
}

/// <summary>F5: the stops near the home place.</summary>
public sealed class StopsNearHomeCommand(TravelDialog dialog) : Command
{
    public override string Title => "Near home";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.NearHome();
        return Task.CompletedTask;
    }
}

/// <summary>F6 (a place) and F7 (a stop by name): the search box, emptied.</summary>
public sealed class BeginTimetableSearchCommand(TravelDialog dialog, ConsoleKey key, bool stopName) : Command
{
    public override string Title => stopName ? "Stop" : "Place";

    public override Key? Key { get; init; } = new(key, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.BeginSearch(stopName);
        return Task.CompletedTask;
    }
}

/// <summary>F8: imports every configured timetable again.</summary>
public sealed class UpdateTimetablesCommand(TravelDialog dialog) : Command
{
    public override string Title => "Update";

    public override Key? Key { get; init; } = new(ConsoleKey.F8, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.Update();
        return Task.CompletedTask;
    }
}
