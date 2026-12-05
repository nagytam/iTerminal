using iConsole.Localization;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Checksums;
using iTerminal.Presentation.Tasks;

namespace iTerminal.Presentation.Commands;

/// <summary>Runs the Move dialog's primary action. See <see cref="TransferCommand"/>.</summary>
public class MoveCommand(
    TaskManager taskManager,
    ProgressWindowFactory progressWindowFactory,
    IErrorPromptService errorPromptService,
    IConflictPromptService conflictPromptService,
    FileSystemResolver fileSystemResolver,
    IContentModelService contentModelService,
    IChecksumService? checksumService = null,
    RenameUndoService? renameUndo = null)
    : TransferCommand(taskManager, progressWindowFactory, errorPromptService, conflictPromptService, fileSystemResolver, contentModelService, checksumService, renameUndo)
{
    protected override string OperationName => UiText.Get("Verb.Move", "Move");

    protected override bool RemovesSource => true;

    protected override BackgroundTask CreateFileTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, FileConflictResolver resolver, TransferVerifier? verifier) =>
        new ContentModelMoveFileTask(source, target, sourceUrl, targetUrl, resolver, ErrorPromptService, verifier);

    protected override TransferTask CreateFolderTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, bool overwrite, FolderDiscoveryTask? discoveryTask, TransferVerifier? verifier) =>
        new ContentModelMoveFolderTask(source, target, sourceUrl, targetUrl, overwrite, discoveryTask, ErrorPromptService, verifier);
}
