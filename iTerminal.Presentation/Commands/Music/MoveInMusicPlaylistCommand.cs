using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Domain.Model.ContentModels;

namespace iTerminal.Presentation.Commands.Music;

/// <summary>
/// Ctrl+Up and Ctrl+Down move the track under the cursor one place in the playing queue. The cursor
/// follows the track, and nothing on disk changes: the queue is a list of references. Plain arrows
/// keep moving the cursor, as they do everywhere else in the panel.
/// </summary>
public class MoveInMusicPlaylistCommand(
    IContentModel contentModel,
    IContentModelService contentModelService,
    int offset)
    : MusicPanelCommand(contentModel, contentModelService)
{
    public override string Title => offset < 0 ? "Move track up in playlist" : "Move track down in playlist";
    public override string Description =>
        "Move the selected track one place up or down in the playing queue. The file is left alone.";

    public override Key? Key { get; init; } =
        new Key(offset < 0 ? ConsoleKey.UpArrow : ConsoleKey.DownArrow, false, false, true);

    private ContentModelMusicPlaylist? Playlist => FocusedMusicModel as ContentModelMusicPlaylist;

    public override bool CanExecute() =>
        Playlist is not null && FocusedMusicEntry is { Kind: MusicEntryKind.Track };

    public override Task ExecuteAsync(object? args)
    {
        Playlist?.MoveInPlaylist(FocusedMusicEntry, offset);
        return Task.CompletedTask;
    }
}
