using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;

namespace iTerminal.Presentation.Commands.Music;

/// <summary>
/// Base for the transport controls that have a key of their own, so they can be used from either music
/// panel without a trip into <c>[Transport]</c>. Each key is a chord the file panel does not use, so a
/// music panel never shadows a file command, and each command stays dormant in any other panel, the way
/// the play and volume keys do.
/// </summary>
public abstract class MusicTransportCommand(
    IContentModel contentModel,
    IContentModelService contentModelService,
    MusicAction action)
    : MusicPanelCommand(contentModel, contentModelService)
{
    public override Task ExecuteAsync(object? args)
    {
        FocusedMusicModel?.Perform(action);
        return Task.CompletedTask;
    }
}

/// <summary>Ctrl+Shift+Right plays the next track of the queue.</summary>
public class NextTrackCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.Next)
{
    public override string Title => "Next track";
    public override string Description => "Play the next track in the playing queue from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.RightArrow, true, false, true);
}

/// <summary>Ctrl+Shift+Left plays the previous track of the queue.</summary>
public class PreviousTrackCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.Previous)
{
    public override string Title => "Previous track";
    public override string Description => "Play the previous track in the playing queue from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.LeftArrow, true, false, true);
}

/// <summary>Ctrl+Shift+Down stops playback.</summary>
public class StopPlaybackCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.Stop)
{
    public override string Title => "Stop";
    public override string Description => "Stop playback from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.DownArrow, true, false, true);
}

/// <summary>Alt+Left steps the playing track back five seconds.</summary>
public class RewindCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.SeekBackward)
{
    public override string Title => "Rewind 5 seconds";
    public override string Description => "Step the playing track back five seconds from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.LeftArrow, false, true, false);
}

/// <summary>Alt+Right steps the playing track forward five seconds.</summary>
public class ForwardCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.SeekForward)
{
    public override string Title => "Forward 5 seconds";
    public override string Description => "Step the playing track forward five seconds from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.RightArrow, false, true, false);
}

/// <summary>Alt+Up cycles the repeat mode of the queue.</summary>
public class CycleRepeatCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.CycleRepeat)
{
    public override string Title => "Repeat mode";
    public override string Description => "Cycle the repeat mode of the playing queue from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.UpArrow, false, true, false);
}

/// <summary>Alt+Down turns shuffle on or off for the queue.</summary>
public class ToggleShuffleCommand(IContentModel contentModel, IContentModelService contentModelService)
    : MusicTransportCommand(contentModel, contentModelService, MusicAction.ToggleShuffle)
{
    public override string Title => "Shuffle";
    public override string Description => "Turn shuffle on or off for the playing queue from either music panel.";

    public override Key? Key { get; init; } = new Key(ConsoleKey.DownArrow, false, true, false);
}
