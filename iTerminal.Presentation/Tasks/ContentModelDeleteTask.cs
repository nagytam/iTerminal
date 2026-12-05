using iConsole.Localization;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;

namespace iTerminal.Presentation.Tasks;

/// <summary>
/// Deletes a file or folder on an <see cref="IFileSystem"/> as a background task instead of
/// blocking the caller's thread. A non-recursive folder delete keeps the existing single-call
/// semantics (only succeeds if empty). A local folder to the bin, recursive, has no discovery task:
/// it is one <c>DeleteFolder</c> call, one rename of the whole tree. Any other recursive folder
/// delete is fed by a separate
/// <see cref="FolderDeleteDiscoveryTask"/> (constructed and added to the
/// <see cref="iConsole.Tasks.TaskManager"/> alongside this task, running concurrently) that this
/// task drains (see <see cref="FolderDeletePipeline"/>) — two visibly separate tasks rather than
/// internal phases of one, so large trees show live progress and can be cancelled instead of
/// blocking on one opaque native call.
/// </summary>
public class ContentModelDeleteTask(
    IFileSystem target,
    Url url,
    bool recursive,
    bool moveToRecycleBin,
    FolderDeleteDiscoveryTask? discoveryTask,
    IErrorPromptService errorPromptService) : TransferTask
{
    public override async Task ExecuteAsync()
    {
        try
        {
            Subject = iTerminal.Presentation.Commands.FocusedEntry.NameOf(url);
            Description = string.Join(Environment.NewLine, UiText.Get("Task.Delete", "Delete"), url.FullName.Shrink(60), UiText.Get("Task.Started", "started"));

            if (target.IsReadOnly)
            {
                throw new NotSupportedException("Cannot delete from a read-only source.");
            }

            IReadOnlyList<(Url Url, string Error)> failedItems = [];

            // A recursive folder with a discovery task is walked file by file. Without one (a folder
            // sent to the Trash whole, see DeleteCommand.WholeFolderToTrash) the folder is handed to
            // DeleteFolder as one call: on the Trash that is one rename of the whole tree.
            // Only a local folder may go whole, and only to the bin: anywhere else a recursive delete is
            // a walk, and the walk needs its discovery task. Refuse rather than remove the tree in one
            // call with no progress and no cancel.
            if (url.PathType == PathType.Folder && recursive && discoveryTask is null
                && (!moveToRecycleBin || url.ContainerType != ContainerType.FileSystem))
            {
                throw new InvalidOperationException("A recursive folder delete needs its discovery task unless it goes whole to the local bin.");
            }

            if (url.PathType == PathType.Folder && recursive && discoveryTask is not null)
            {
                // The discovery task has its own CancellationTokenSource — cancelling this task
                // (e.g. the progress window's Cancel button) must also cancel discovery, or it
                // could block forever writing to a channel nobody's draining anymore.
                using var cancelDiscoveryOnCancel = CancellationToken.Register(discoveryTask.CancellationTokenSource.Cancel);
                failedItems = await FolderDeletePipeline.RunAsync(target, discoveryTask, moveToRecycleBin, errorPromptService, CancellationToken, (deleted, discovered) =>
                {
                    ReportItems(deleted, discovered);
                    Description = deleted == 0
                        ? $"Scanning…{Environment.NewLine}{discovered} file(s) found so far"
                        : $"Deleting {deleted}/{discovered} file(s){Environment.NewLine}{url.FullName.Shrink(60)}";
                });
            }
            else if (url.PathType == PathType.Folder)
            {
                // The cancel is honoured before the call and again inside it, where the drive can stop
                // (a network drive's request). On Windows the shell's recycle of a large tree still runs to its end.
                CancellationToken.ThrowIfCancellationRequested();
                if (!await target.DeleteFolderAsync(url, recursive, moveToRecycleBin, CancellationToken).ConfigureAwait(false))
                {
                    throw new DirectoryNotFoundException($"The folder is no longer there: {url.FullName}");
                }
            }
            else
            {
                await target.DeleteFileAsync(url, moveToRecycleBin, CancellationToken).ConfigureAwait(false);
            }

            Description = FormatFinishedDescription(failedItems);
            ProgressPercentage = 100;
            // A run the user chose to continue past still did not delete everything, so the
            // progress window has to stay up with the list rather than dismiss itself.
            if (failedItems.Count > 0)
            {
                Error = $"{failedItems.Count} item(s) failed.";
            }
        }
        catch (OperationCanceledException)
        {
            Description = string.Join(Environment.NewLine, UiText.Get("Task.Delete", "Delete"), url.FullName.Shrink(60), UiText.Get("Task.Cancelled", "cancelled"));
        }
        catch (Exception ex)
        {
            Description = string.Format(UiText.Get("Task.DeleteFailed", "Delete failed: {0}"), ex.Message);
            Error = ex.Message;
            Failure = ex;
        }
    }

    private string FormatFinishedDescription(IReadOnlyList<(Url Url, string Error)> failedItems)
    {
        var baseDescription = string.Join(Environment.NewLine, UiText.Get("Task.Delete", "Delete"), url.FullName.Shrink(60), UiText.Get("Task.Finished", "finished"));
        if (failedItems.Count == 0)
        {
            return baseDescription;
        }

        var details = string.Join(", ", failedItems.Select(f => $"{f.Url.Name} ({f.Error})"));
        return string.Format(UiText.Get("Task.WithErrors", "{0} with {1} error(s): {2}"), baseDescription, failedItems.Count, details);
    }
}
