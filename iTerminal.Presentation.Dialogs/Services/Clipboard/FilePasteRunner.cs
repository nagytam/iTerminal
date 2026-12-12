using iConsole.Data;
using iTerminal.Presentation.Factories;
using iConsole.Services;
using iConsole.Controls;
using iConsole.Interfaces;
using iConsole.Tasks;
using iTerminal.Application.Services;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Commands;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Services;
using iTerminal.Presentation.Services.Clipboard;

namespace iTerminal.Presentation.Dialogs.Clipboard;

/// <summary>Runs a paste as a move (a cut) or a copy: the transfer command with its progress window and conflict prompts.</summary>
public sealed class FilePasteRunner(
    TaskManager taskManager,
    ProgressWindowFactory progressWindowFactory,
    IErrorPromptService errorPromptService,
    IConflictPromptService conflictPromptService,
    FileSystemResolver fileSystemResolver,
    IContentModelService contentModelService) : IFilePasteRunner
{
    public Task StartAsync(bool cut, Control host, IReadOnlyList<Url> sources, IReadOnlyList<Url> targets, Url targetFolder)
    {
        TransferCommand transfer = cut
            ? new MoveCommand(taskManager, progressWindowFactory, errorPromptService, conflictPromptService, fileSystemResolver, contentModelService)
            : new CopyCommand(taskManager, progressWindowFactory, errorPromptService, conflictPromptService, fileSystemResolver, contentModelService);
        return transfer.StartAsync(host, sources, targets, targetFolder, FileConflictMode.Legacy);
    }
}
