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
using iTerminal.Application.Services.Checksums;
using iTerminal.Presentation.Tasks;
#pragma warning disable S1075 // iTerminal's own URLs (not file-system paths) use '/' on every platform.

namespace iTerminal.Presentation.Commands;

/// <summary>
/// Shared engine for the Copy and Move dialog commands: reads source/target/conflict mode from the
/// containing <see cref="TransferDialog"/>, resolves the <see cref="IFileSystem"/> for each end
/// from the URL's <see cref="ContainerType"/>, and enqueues the file or folder transfer task
/// (plus a <see cref="FolderDiscoveryTask"/> for cross-drive folder transfers). File steps ask about
/// an existing target through one <see cref="FileConflictResolver"/> per run; folder steps keep the
/// overwrite flag. Subclasses only supply the operation name and the concrete task types.
/// </summary>
public abstract class TransferCommand(
    TaskManager taskManager,
    ProgressWindowFactory progressWindowFactory,
    IErrorPromptService errorPromptService,
    IConflictPromptService conflictPromptService,
    FileSystemResolver fileSystemResolver,
    IContentModelService contentModelService,
    IChecksumService? checksumService = null,
    RenameUndoService? renameUndo = null)
    : Command
{
    public override Key? Key { get; init; } =
        new Key(ConsoleKey.Enter, false, false, false);

    protected IErrorPromptService ErrorPromptService => errorPromptService;

    /// <summary>Operation name for error messages, e.g. "Copy".</summary>
    protected abstract string OperationName { get; }

    /// <summary>
    /// True when the source is gone once the operation succeeds, which is what decides whether the
    /// source panel has anything new to draw. A copy leaves that folder exactly as it was, and
    /// re-listing it would be a wasted round trip on a remote drive. (A copy back into the source
    /// folder is still covered: source and target then share one parent.)
    /// </summary>
    protected abstract bool RemovesSource { get; }

    protected abstract BackgroundTask CreateFileTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, FileConflictResolver resolver, TransferVerifier? verifier);

    protected abstract TransferTask CreateFolderTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, bool overwrite, FolderDiscoveryTask? discoveryTask, TransferVerifier? verifier);

    /// <summary>The verifier for a run when the dialog's "Verify after copy" box is ticked, else none.</summary>
    private TransferVerifier? VerifierFor(TransferDialog dialog) =>
        checksumService is not null && dialog.VerifyAfterCopy ? new TransferVerifier(checksumService) : null;

    public override async Task ExecuteAsync(object? args)
    {
        if (Control?.Parent is TransferDialog dialog)
        {
            dialog.RememberVerifyChoice();
            TransferVerifier? verifier = VerifierFor(dialog);
            bool isSuccess = false;
            if (dialog.IsMultiple)
            {
                try
                {
                    await RunBatchAsync(dialog, verifier);
                    isSuccess = true;
                }
                catch (Exception exception)
                {
                    dialog.ErrorMessage.Text = exception.Message;
                }

                if (isSuccess)
                {
                    dialog.Close();
                    dialog.Reset();
                }

                return;
            }

            try
            {
                var resolver = new FileConflictResolver(dialog.ConflictMode, conflictPromptService);
                var (discoveryTask, task) = CreateTasks(dialog.SourceUrl, dialog.TargetUrl, resolver, verifier);
                if (task is not null)
                {
                    resolver.CancelRun = () => task.CancellationTokenSource.Cancel();
                    // Subscribed before the task is queued: a small local file copy can be finished
                    // before Add returns, and the panels would then never hear about it.
                    PanelRefreshHelper.RefreshWhenFinished(
                        task,
                        contentModelService,
                        RemovesSource ? dialog.SourceUrl : null,
                        dialog.TargetUrl);
                    RememberMovesForUndoWhenFinished(task, dialog.SourceModel, [(dialog.SourceUrl, dialog.TargetUrl)]);

                    // The discovery task (if any) is added first so it starts walking the tree
                    // immediately; both are independently visible in the task manager, but only
                    // the primary (transfer) task gets a progress window shown here.
                    if (discoveryTask is not null)
                    {
                        await taskManager.Add(discoveryTask);
                    }
                    await taskManager.Add(task);
                    var progressWindow = progressWindowFactory.Create(task);
                    await dialog.ShowPopUpWindowAsync(progressWindow);
                }
                isSuccess = true;
            }
            catch (Exception exception)
            {
                dialog.ErrorMessage.Text = exception.Message;
            }

            if (isSuccess)
            {
                // A single marked row (the cursor elsewhere) is consumed like several are.
                ConsumeMarks(dialog.SourceModel);
                dialog.Close();
                dialog.Reset();
            }
        }
    }

    /// <summary>
    /// Several marked entries into the folder in the box: one step per entry, run in order as one
    /// <see cref="BatchOperationTask"/> under one progress window. The target folder is created
    /// first when it does not exist — on the task's thread, since asking a remote drive is a round
    /// trip this key handler cannot afford. The marks are consumed: they described what to copy,
    /// and left standing they would quietly make the next F5 copy the same rows again.
    /// </summary>
    private async Task RunBatchAsync(TransferDialog dialog, TransferVerifier? verifier)
    {
        var targetFolder = dialog.TargetUrl;
        var resolver = new FileConflictResolver(dialog.ConflictMode, conflictPromptService);
        var steps = new List<BatchStep>();
        var moves = new List<(Url Source, Url Target)>();
        foreach (var sourceUrl in dialog.SourceUrls)
        {
            var targetUrl = dialog.TargetUrlFor(sourceUrl);
            var (discoveryTask, task) = CreateTasks(sourceUrl, targetUrl, resolver, verifier);
            if (task is not null)
            {
                steps.Add(new BatchStep(FocusedEntry.NameOf(sourceUrl), task, discoveryTask));
                moves.Add((sourceUrl, targetUrl));
            }
        }

        if (steps.Count == 0)
        {
            return;
        }

        var target = ResolveFileSystem(targetFolder);
        var batch = new BatchOperationTask(OperationName, steps, async () =>
        {
            var folderUrl = targetFolder.FullUrl.EndsWith('/') || targetFolder.FullUrl.EndsWith('\\')
                ? targetFolder
                : new Url(targetFolder.FullUrl + "/");
            if (!await target.ExistsFolderAsync(folderUrl, CancellationToken.None))
            {
                await target.CreateFolderAsync(folderUrl);
            }
        });

        resolver.CancelRun = () => batch.CancellationTokenSource.Cancel();
        PanelRefreshHelper.RefreshWhenFinished(
            batch,
            contentModelService,
            RemovesSource ? dialog.SourceUrls[0] : null,
            dialog.TargetUrlFor(dialog.SourceUrls[0]));
        RememberMovesForUndoWhenFinished(batch, dialog.SourceModel, moves);

        ConsumeMarks(dialog.SourceModel);

        await taskManager.Add(batch);
        var progressWindow = progressWindowFactory.Create(batch);
        await dialog.ShowPopUpWindowAsync(progressWindow);
    }

    /// <summary>
    /// Copies or moves <paramref name="sources"/> to <paramref name="targets"/> (one URL each, already
    /// named) without a dialog — what Ctrl+V does. One entry is one task, several are one
    /// <see cref="BatchOperationTask"/>; either way a progress window is shown over
    /// <paramref name="host"/> and the panels are re-read when it ends.
    /// </summary>
    internal async Task StartAsync(iConsole.Controls.Control host, IReadOnlyList<Url> sources, IReadOnlyList<Url> targets, Url targetFolder, FileConflictMode mode)
    {
        var resolver = new FileConflictResolver(mode, conflictPromptService);
        if (sources.Count == 1)
        {
            var (discoveryTask, task) = CreateTasks(sources[0], targets[0], resolver, verifier: null);
            if (task is null)
            {
                return;
            }

            resolver.CancelRun = () => task.CancellationTokenSource.Cancel();

            PanelRefreshHelper.RefreshWhenFinished(task, contentModelService, RemovesSource ? sources[0] : null, targets[0]);
            if (discoveryTask is not null)
            {
                await taskManager.Add(discoveryTask);
            }

            await taskManager.Add(task);
            await host.ShowPopUpWindowAsync(progressWindowFactory.Create(task));
            return;
        }

        var steps = new List<BatchStep>();
        for (int i = 0; i < sources.Count; i++)
        {
            var (discoveryTask, task) = CreateTasks(sources[i], targets[i], resolver, verifier: null);
            if (task is not null)
            {
                steps.Add(new BatchStep(FocusedEntry.NameOf(sources[i]), task, discoveryTask));
            }
        }

        if (steps.Count == 0)
        {
            return;
        }

        var target = ResolveFileSystem(targetFolder);
        var batch = new BatchOperationTask(OperationName, steps, async () =>
        {
            var folderUrl = targetFolder.FullUrl.EndsWith('/') || targetFolder.FullUrl.EndsWith('\\')
                ? targetFolder
                : new Url(targetFolder.FullUrl + "/");
            if (!await target.ExistsFolderAsync(folderUrl, CancellationToken.None))
            {
                await target.CreateFolderAsync(folderUrl);
            }
        });

        resolver.CancelRun = () => batch.CancellationTokenSource.Cancel();
        PanelRefreshHelper.RefreshWhenFinished(batch, contentModelService, RemovesSource ? sources[0] : null, targets[0]);
        await taskManager.Add(batch);
        await host.ShowPopUpWindowAsync(progressWindowFactory.Create(batch));
    }

    /// <summary>
    /// For a move made from the dialog, hands Ctrl+Z the moves once the task has ended, as one step (<see cref="RenameUndoService"/>).
    /// Only local moves are remembered, and only those whose target did not exist before: a move that replaced something
    /// cannot be undone, and one that ended up under another name (the Rename conflict choice) would not be found at the
    /// remembered target. The undo still checks every pair again before it moves anything. Subscribed before the task is
    /// queued, because a short move can end before <c>Add</c> returns.
    /// </summary>
    internal void RememberMovesForUndoWhenFinished(BackgroundTask task, IContentModel? model, IReadOnlyList<(Url Source, Url Target)> moves)
    {
        if (!RemovesSource || renameUndo is null || model is null)
        {
            return;
        }

        List<(Url Source, Url Target)> candidates = [];
        foreach (var (source, target) in moves)
        {
            if (source.ContainerType == ContainerType.FileSystem
                && target.ContainerType == ContainerType.FileSystem
                && !model.ExistsFile(target) && !model.ExistsFolder(target))
            {
                candidates.Add((source, target));
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        void OnTaskChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(BackgroundTask.Status) || task.Status == iConsole.Data.TaskStatus.Started)
            {
                return;
            }

            task.PropertyChanged -= OnTaskChanged;
            renameUndo.RememberBatch(model, candidates);
        }

        task.PropertyChanged += OnTaskChanged;
    }

    internal static void ConsumeMarks(IContentModel? model)
    {
        if (model is Model.ContentModels.IMarkableContentModel { MarkedCount: > 0 } marks)
        {
            marks.ClearMarks();
            model.Update();
        }
    }

    internal (FolderDiscoveryTask? DiscoveryTask, BackgroundTask? PrimaryTask) CreateTasks(Url sourceUrl, Url targetUrl, FileConflictResolver resolver, TransferVerifier? verifier)
    {
        // Streams via IFileSystem.StreamToAsync/StreamFromAsync for every drive-type pair (using
        // the drive's native CopyAsync/MoveAsync as a fast path when source and target are the
        // same IFileSystem instance), so there's no need to special-case local-to-local here.
        var source = ResolveFileSystem(sourceUrl);
        var target = ResolveFileSystem(targetUrl);

        // A copy into itself or a folder of its own tree stays with the drive's native call: streaming it
        // would read what it is writing. There is nothing to compare there, so it is not verified.
        if (ReferenceEquals(source, target) && UrlPath.SameOrInside(sourceUrl, targetUrl))
        {
            verifier = null;
        }

        if (sourceUrl.PathType == PathType.File)
        {
            return (null, CreateFileTask(source, target, sourceUrl, targetUrl, resolver, verifier));
        }

        if (sourceUrl.PathType != PathType.Folder)
        {
            return (null, null);
        }

        if (ReferenceEquals(source, target) && verifier is null)
        {
            // One atomic native call — nothing meaningful to discover separately.
            return (null, CreateFolderTask(source, target, sourceUrl, targetUrl, overwrite: resolver.Mode == FileConflictMode.OverwriteAll, discoveryTask: null, verifier: null));
        }

        var folderTargetUrl = targetUrl.FullUrl.EndsWith('/') || targetUrl.FullUrl.EndsWith('\\')
            ? targetUrl
            : new Url(targetUrl.FullUrl + "/");
        var discoveryTask = new FolderDiscoveryTask(source, target, sourceUrl, folderTargetUrl);
        var primaryTask = CreateFolderTask(source, target, sourceUrl, targetUrl, overwrite: resolver.Mode == FileConflictMode.OverwriteAll, discoveryTask, verifier);
        return (discoveryTask, primaryTask);
    }

    private IFileSystem ResolveFileSystem(Url url) => fileSystemResolver.Resolve(url, operation: OperationName);
}
