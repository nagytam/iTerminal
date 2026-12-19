using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>A key of the station list: it acts only while the list is walked, not over the form, the filter or a question.</summary>
public abstract class RadioListCommand(RadioDialog dialog, Key? key) : Command
{
    protected RadioDialog Dialog => dialog;

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsBrowsing;
}

/// <summary>Enter on a station: plays it.</summary>
public sealed class PlayStationCommand(RadioDialog dialog, Key? key) : RadioListCommand(dialog, key)
{
    public override string Title => "Play";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Play();
        return Task.CompletedTask;
    }
}

/// <summary>Space: pauses or resumes the station on air, or plays the highlighted one.</summary>
public sealed class PausePlaybackCommand(RadioDialog dialog) : RadioListCommand(dialog, new Key(ConsoleKey.Spacebar, false, false, false))
{
    public override string Title => "Pause";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.TogglePlayback();
        return Task.CompletedTask;
    }
}

/// <summary>S: stops the station on air.</summary>
public sealed class StopRadioCommand(RadioDialog dialog) : RadioListCommand(dialog, new Key(ConsoleKey.S, false, false, false))
{
    public override string Title => "Stop";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Stop();
        return Task.CompletedTask;
    }
}

/// <summary>F: marks the station as a favourite, or no longer.</summary>
public sealed class FavouriteStationCommand(RadioDialog dialog) : RadioListCommand(dialog, new Key(ConsoleKey.F, false, false, false))
{
    public override string Title => "Favourite";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.ToggleFavourite();
        return Task.CompletedTask;
    }
}

/// <summary>V: the favourites only; R: the last five played. Again: every station.</summary>
public sealed class StationViewCommand(RadioDialog dialog, ConsoleKey key, bool recent) : RadioListCommand(dialog, new Key(key, false, false, false))
{
    public override string Title => recent ? "Recent" : "Favourites";

    public override Task ExecuteAsync(object? args)
    {
        if (recent)
        {
            Dialog.ViewModel.ToggleRecent();
        }
        else
        {
            Dialog.ViewModel.ToggleFavourites();
        }
        return Task.CompletedTask;
    }
}

/// <summary>N or Insert: a new station; E or F2: the highlighted station changed.</summary>
public sealed class StationFormCommand(RadioDialog dialog, ConsoleKey key, bool change) : RadioListCommand(dialog, new Key(key, false, false, false))
{
    public override string Title => change ? "Change" : "Add";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.OpenForm(change);
        return Task.CompletedTask;
    }
}

/// <summary>D or Delete: asks before the highlighted station goes.</summary>
public sealed class DeleteStationCommand(RadioDialog dialog, ConsoleKey key) : RadioListCommand(dialog, new Key(key, false, false, false))
{
    public override string Title => "Delete";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.AskDelete();
        return Task.CompletedTask;
    }
}
