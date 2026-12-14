using iConsole.Data;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Presentation.Xaml.Screens;

namespace iTerminal.Presentation.Xaml.Commands;

/// <summary>Shift+F9 starts or stops the container under the cursor of the docker drive; Ctrl+Shift+F9 restarts it.</summary>
public sealed class ContainerCommand(MainScreen screen, bool restart) : PanelCommand(screen)
{
    public override string Title => restart ? "Restart container" : "Start / stop container";
    public override string Description => "Start or stop the container under the cursor, or restart it.";

    public override Key? Key { get; init; } = new(ConsoleKey.F9, true, false, restart);

    public override bool CanExecute() => base.CanExecute() && Screen.ViewModel.DriveOf(Screen.ActiveSide) is ContentModelDockerDrive;

    protected override Task OpenAsync()
    {
        if (ActiveOperableEntry() is { } entry)
        {
            Screen.ViewModel.RunContainer(Screen.ActiveSide, entry, restart);
        }
        return Task.CompletedTask;
    }
}

/// <summary>The transport keys of a music drive.</summary>
public sealed class MusicCommand(MainScreen screen, MusicAction action, string title, Key key) : PanelCommand(screen)
{
    public override string Title => title;
    public override string Description => "Open the music library or a music panel.";

    public override Key? Key { get; init; } = key;

    public override bool CanExecute() => base.CanExecute() && Screen.ViewModel.DriveOf(Screen.ActiveSide) is ContentModelMusicBase;

    protected override Task OpenAsync()
    {
        Screen.ViewModel.PerformMusic(Screen.ActiveSide, action);
        return Task.CompletedTask;
    }

    /// <summary>The keys of the application's music panels.</summary>
    public static IReadOnlyList<MusicCommand> All(MainScreen screen) =>
    [
        new(screen, MusicAction.PlayPause, "Play or pause", new(ConsoleKey.Spacebar, false, false, false)),
        new(screen, MusicAction.Next, "Next track", new(ConsoleKey.RightArrow, true, false, true)),
        new(screen, MusicAction.Previous, "Previous track", new(ConsoleKey.LeftArrow, true, false, true)),
        new(screen, MusicAction.Stop, "Stop", new(ConsoleKey.DownArrow, true, false, true)),
        new(screen, MusicAction.SeekBackward, "Rewind 5 seconds", new(ConsoleKey.LeftArrow, false, true, false)),
        new(screen, MusicAction.SeekForward, "Forward 5 seconds", new(ConsoleKey.RightArrow, false, true, false)),
        new(screen, MusicAction.CycleRepeat, "Repeat mode", new(ConsoleKey.UpArrow, false, true, false)),
        new(screen, MusicAction.ToggleShuffle, "Shuffle", new(ConsoleKey.DownArrow, false, true, false)),
    ];
}
