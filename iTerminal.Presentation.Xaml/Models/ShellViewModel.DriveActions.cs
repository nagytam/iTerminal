using iTerminal.Application.Services.Docker;
using iTerminal.Application.Services.Recycle;
using iTerminal.Presentation.Model.ContentModels;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// What a drive's rows do besides opening: a recycled item is restored, a music row plays, a container is started and stopped. The
/// drive's own content model does the work, as in the application's panels, and what it reports goes to the status line.
/// </summary>
public sealed partial class ShellViewModel
{
    /// <summary>Enter on a row that is not opened as a folder; false when the drive has nothing to do with it.</summary>
    private bool ActivateOnDrive(PanelSide side, FileEntry entry)
    {
        switch (DriveOf(side))
        {
            case ContentModelRecycleDrive recycle when RowOf(recycle, entry) is RecycledEntry recycled:
                recycle.Restore([recycled.Url]);
                Status = recycle.StatusMessage;
                _ = recycle.RestoreTask.ContinueWith(_ => Relist(recycle.StatusMessage), TaskScheduler.Default);
                return true;
            case ContentModelMusicBase music when RowOf(music, entry) is MusicEntry { Kind: not MusicEntryKind.Folder } row:
                music.Activate(row);
                Status = music.StatusMessage;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Starts a stopped container and stops a running one, or restarts it.</summary>
    public void RunContainer(PanelSide side, FileEntry entry, bool restart)
    {
        if (DriveOf(side) is not ContentModelDockerDrive docker || RowOf(docker, entry) is not DockerContainerEntry container)
        {
            return;
        }
        var action = restart ? DockerContainerAction.Restart : container.IsRunning ? DockerContainerAction.Stop : DockerContainerAction.Start;
        docker.RunContainerAction(container, action);
        Status = docker.StatusMessage;
        _ = docker.ContainerActionTask.ContinueWith(_ => Status = docker.StatusMessage, TaskScheduler.Default);
    }

    /// <summary>A transport key of the music drive.</summary>
    public void PerformMusic(PanelSide side, MusicAction action)
    {
        if (DriveOf(side) is ContentModelMusicBase music)
        {
            music.Perform(action);
            Status = music.StatusMessage;
        }
    }

    private static iConsole.Interfaces.IEntry? RowOf(iConsole.Interfaces.IContentModel drive, FileEntry entry) =>
        entry.Url is { } url ? drive.Entries.AsSnapshot().FirstOrDefault(row => row.Url.FullUrl == url.FullUrl && row.Name == entry.Name) : null;
}
