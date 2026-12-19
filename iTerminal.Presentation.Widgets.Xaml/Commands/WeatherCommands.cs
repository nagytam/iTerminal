using iConsole.Commands;
using iConsole.Data;
using iConsole.Prompts;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>A: finds a new place. From the places, or from the places found.</summary>
public sealed class FindPlaceCommand(WeatherDialog dialog) : Command
{
    public override string Title => "Find";

    public override Key? Key { get; init; } = new(ConsoleKey.A, false, false, false);

    public override bool CanExecute() => base.CanExecute() && !dialog.IsQueryFocused;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.BeginSearch();
        return Task.CompletedTask;
    }
}

/// <summary>
/// D or Delete on a place: asks in the footer, then removes it. The question is answered off the key handler, so the handler returns at
/// once; a second press while it is open is ignored.
/// </summary>
public sealed class RemovePlaceCommand(WeatherDialog dialog, Key key) : Command
{
    private int _asking;

    public override string Title => "Remove";

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsBrowsing;

    public override Task ExecuteAsync(object? args)
    {
        if (dialog.ViewModel.RemoveQuestion() is not { } question || Interlocked.Exchange(ref _asking, 1) == 1)
        {
            return Task.CompletedTask;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                if (await dialog.Prompts.ConfirmAsync(new ConfirmationPrompt(question)) == true)
                {
                    dialog.ViewModel.RemoveCurrent();
                }
            }
            finally
            {
                Interlocked.Exchange(ref _asking, 0);
            }
        });
        return Task.CompletedTask;
    }
}

/// <summary>H: the place under the cursor becomes the home place.</summary>
public sealed class SetHomePlaceCommand(WeatherDialog dialog) : Command
{
    public override string Title => "Home";

    public override Key? Key { get; init; } = new(ConsoleKey.H, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsBrowsing;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.SetHomeFromCurrent();
        return Task.CompletedTask;
    }
}

/// <summary>V: the next hours or the next days.</summary>
public sealed class ToggleForecastViewCommand(WeatherDialog dialog) : Command
{
    public override string Title => "Hourly/daily";

    public override Key? Key { get; init; } = new(ConsoleKey.V, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsBrowsing;

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.ToggleView();
        return Task.CompletedTask;
    }
}

/// <summary>F5: fetches the forecast of the place under the cursor again.</summary>
public sealed class RefreshForecastCommand(WeatherDialog dialog) : Command
{
    public override string Title => "Refresh";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.RefreshCurrent();
        return Task.CompletedTask;
    }
}

/// <summary>Enter in the search: from the query box it searches, from the places found it saves the chosen one.</summary>
public sealed class WeatherEnterCommand(WeatherDialog dialog) : Command
{
    public override string Title => "Search/save";

    public override Key? Key { get; init; } = new(ConsoleKey.Enter, false, false, false);

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsSearching;

    public override Task ExecuteAsync(object? args)
    {
        if (dialog.IsQueryFocused)
        {
            dialog.ViewModel.SubmitSearch();
        }
        else
        {
            dialog.ViewModel.SaveCurrentHit();
        }
        return Task.CompletedTask;
    }
}
