using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>A key of the map itself: it acts only while the map is on screen, not over the search, the list or the help.</summary>
public abstract class MapBrowseCommand(MapDialog dialog, Key key) : Command
{
    protected MapDialog Dialog => dialog;

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => base.CanExecute() && dialog.ViewModel.IsBrowsing;
}

/// <summary>The arrows: an eighth of the view; with Shift, half of it.</summary>
public sealed class PanMapCommand(MapDialog dialog, Key key, int dx, int dy, bool half) : MapBrowseCommand(dialog, key)
{
    public override string Title => "Pan";

    public override Task ExecuteAsync(object? args)
    {
        var model = Dialog.ViewModel;
        model.Pan(dx * model.Step(horizontal: true, half), dy * model.Step(horizontal: false, half));
        return Task.CompletedTask;
    }
}

/// <summary>PageUp and + zoom in, PageDown and - out.</summary>
public sealed class ZoomMapCommand(MapDialog dialog, Key key, int delta) : MapBrowseCommand(dialog, key)
{
    public override string Title => delta > 0 ? "Zoom in" : "Zoom out";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Zoom(delta);
        return Task.CompletedTask;
    }
}

/// <summary>Home: back to the home place.</summary>
public sealed class HomeViewCommand(MapDialog dialog) : MapBrowseCommand(dialog, new Key(ConsoleKey.Home, false, false, false))
{
    public override string Title => "Home";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Home();
        return Task.CompletedTask;
    }
}

/// <summary>F1: the map's help.</summary>
public sealed class MapHelpCommand(MapDialog dialog) : MapBrowseCommand(dialog, new Key(ConsoleKey.F1, false, false, false))
{
    public override string Title => "Help";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.ShowHelp();
        return Task.CompletedTask;
    }
}

/// <summary>B or F2: the saved places.</summary>
public sealed class SavedPlacesCommand(MapDialog dialog, Key key) : MapBrowseCommand(dialog, key)
{
    public override string Title => "Places";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.OpenPlaces();
        return Task.CompletedTask;
    }
}

/// <summary>R or F5: asks again for the tiles that failed.</summary>
public sealed class RetryTilesCommand(MapDialog dialog, Key key) : MapBrowseCommand(dialog, key)
{
    public override string Title => "Retry";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Retry();
        return Task.CompletedTask;
    }
}

/// <summary>/, G, F6 or Ctrl+F: a search by name or coordinates.</summary>
public sealed class BeginMapSearchCommand(MapDialog dialog, Key key) : MapBrowseCommand(dialog, key)
{
    public override string Title => "Search";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.BeginSearch();
        return Task.CompletedTask;
    }
}

/// <summary>M or Ctrl+D: saves the centre as a place.</summary>
public sealed class SaveMapPlaceCommand(MapDialog dialog, Key key) : MapBrowseCommand(dialog, key)
{
    public override string Title => "Save place";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.SaveCenter();
        return Task.CompletedTask;
    }
}

/// <summary>O: online or offline. Offline never opens a connection.</summary>
public sealed class ToggleMapOnlineCommand(MapDialog dialog) : MapBrowseCommand(dialog, new Key(ConsoleKey.O, false, false, false))
{
    public override string Title => "Online/offline";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.ToggleOnline();
        return Task.CompletedTask;
    }
}

/// <summary>D: saves the tiles of the view, and two zoom levels in, for offline use.</summary>
public sealed class SaveMapOfflineCommand(MapDialog dialog) : MapBrowseCommand(dialog, new Key(ConsoleKey.D, false, false, false))
{
    public override string Title => "Save offline";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.SaveForOffline();
        return Task.CompletedTask;
    }
}

/// <summary>Enter on a place: the map goes there.</summary>
public sealed class GoToPlaceCommand(MapDialog dialog) : Command
{
    public override string Title => "Go";

    public override Task ExecuteAsync(object? args)
    {
        dialog.ViewModel.GoToCurrent();
        return Task.CompletedTask;
    }
}
