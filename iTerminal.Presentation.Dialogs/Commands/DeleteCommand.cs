using iConsole.Localization;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Factories;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Helper;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Tasks;

namespace iTerminal.Presentation.Commands;

public class DeleteCommand(
    IContentModelService contentModelService,
    TaskManager taskManager,
    ProgressWindowFactory progressWindowFactory,
    IErrorPromptService errorPromptService,
    FileSystemResolver fileSystemResolver)
    : Command
{
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.Enter, false, false, false);

    public override async Task ExecuteAsync(object? args)
    {
        if (Control?.Parent is DeleteDialog deleteDialog)
        {
            // A delete is only meaningful with a panel behind it: the dialog's Url is whatever that
            // panel's cursor was on. Without one Enter used to do nothing at all, with the dialog left
            // open and no word why.
            if (contentModelService.GetLastContentModel() is null)
            {
                deleteDialog.ErrorMessage.Text = UiText.Get("Msg.NoPanelDelete", "There is no panel to delete from.");
                return;
            }

            if (deleteDialog.IsMultiple)
            {
                try
                {
                    await RunBatchAsync(deleteDialog);
                    deleteDialog.Close();
                    deleteDialog.Reset();
                }
                catch (Exception exception)
                {
                    deleteDialog.ErrorMessage.Text = exception.Message;
                }
            }
            else
            {
                var deleteUrl = new Url(deleteDialog.Url);
                var moveToRecycleBin = deleteDialog.MoveToRecycleBin;
                var recursive = deleteDialog.Recursive;

                try
                {
                    var target = ResolveFileSystem(deleteUrl);
                    var (discoveryTask, task) = CreateTasks(target, deleteUrl, recursive, moveToRecycleBin);

                    // Re-read the folder rather than moving the cursor up a row and calling it
                    // deleted: the row above is not where the cursor belongs (the entry that took
                    // the deleted one's place is), and the guess was made even when the delete
                    // failed. Update() clamps the cursor against the shorter listing on its own.
                    // Subscribed before the task is queued — a single small file is regularly gone
                    // before Add returns.
                    PanelRefreshHelper.RefreshWhenFinished(task, contentModelService, deleteUrl);

                    if (discoveryTask is not null)
                    {
                        await taskManager.Add(discoveryTask);
                    }
                    await taskManager.Add(task);
                    var progressWindow = progressWindowFactory.Create(task);
                    await deleteDialog.ShowPopUpWindowAsync(progressWindow);

                    TransferCommand.ConsumeMarks(deleteDialog.SourceModel);
                    deleteDialog.Close();
                    deleteDialog.Reset();
                }
                catch (Exception exception)
                {
                    deleteDialog.ErrorMessage.Text = exception.Message;
                }
            }
        }
    }

    /// <summary>
    /// The marked rows, one delete step each, run in order as one <see cref="BatchOperationTask"/>.
    /// A folder is deleted recursively only when the box says so; otherwise only an empty one goes,
    /// and the rest are listed as failures rather than stopping the files after them.
    /// </summary>
    private async Task RunBatchAsync(DeleteDialog deleteDialog)
    {
        var moveToRecycleBin = deleteDialog.MoveToRecycleBin;
        var recursive = deleteDialog.Recursive;
        var steps = new List<BatchStep>();
        foreach (var url in deleteDialog.Urls)
        {
            var target = ResolveFileSystem(url);
            var (discoveryTask, task) = CreateTasks(target, url, recursive && url.PathType == PathType.Folder, moveToRecycleBin);
            steps.Add(new BatchStep(FocusedEntry.NameOf(url), task, discoveryTask));
        }

        var batch = new BatchOperationTask(UiText.Get("Task.Delete", "Delete"), steps);
        PanelRefreshHelper.RefreshWhenFinished(batch, contentModelService, deleteDialog.Urls[0]);
        TransferCommand.ConsumeMarks(deleteDialog.SourceModel);

        await taskManager.Add(batch);
        var progressWindow = progressWindowFactory.Create(batch);
        await deleteDialog.ShowPopUpWindowAsync(progressWindow);
    }

    /// <summary>
    /// A recursive delete of a local folder with the bin ticked goes to the Trash (or Recycle Bin) whole:
    /// one rename of the tree, instead of a file-by-file walk that trashes every file and every emptied
    /// folder on its own. Remote, memory and archive drives keep the walk, and so does a delete with the
    /// bin unticked, which the per-item progress and cancel are for. A folder link is still just removed
    /// (<see cref="iTerminal.Presentation.Services.FileSystemService"/>.DeleteFolder takes the link before the bin).
    /// </summary>
    internal static bool WholeFolderToTrash(Url url, bool recursive, bool moveToRecycleBin) =>
        url.PathType == PathType.Folder
        && recursive
        && moveToRecycleBin
        && url.ContainerType == ContainerType.FileSystem;

    private (FolderDeleteDiscoveryTask? DiscoveryTask, ContentModelDeleteTask PrimaryTask) CreateTasks(IFileSystem target, Url deleteUrl, bool recursive, bool moveToRecycleBin)
    {
        // Only a folder walked file by file has a discovery task; the whole-folder trash is one task too.
        if (deleteUrl.PathType != PathType.Folder || !recursive || WholeFolderToTrash(deleteUrl, recursive, moveToRecycleBin))
        {
            return (null, new ContentModelDeleteTask(target, deleteUrl, recursive, moveToRecycleBin, discoveryTask: null, errorPromptService));
        }

        var discoveryTask = new FolderDeleteDiscoveryTask(target, deleteUrl);
        var primaryTask = new ContentModelDeleteTask(target, deleteUrl, recursive, moveToRecycleBin, discoveryTask, errorPromptService);
        return (discoveryTask, primaryTask);
    }

    private IFileSystem ResolveFileSystem(Url url) => fileSystemResolver.Resolve(url, operation: "Delete");
}
