using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iConsole.Localization;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Presentation.Tasks;

/// <summary>
/// Moves a single file between two <see cref="IFileSystem"/> implementations: the shared engine
/// (<see cref="ContentModelFileTransferTask"/>) streams the content across and then deletes the
/// source, or delegates to <see cref="IFileSystem.MoveAsync"/> when both ends are the same drive.
/// </summary>
public class ContentModelMoveFileTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, FileConflictResolver resolver, IErrorPromptService? errorPromptService = null, TransferVerifier? verifier = null)
    : ContentModelFileTransferTask(source, target, sourceUrl, targetUrl, resolver, errorPromptService, verifier)
{
    protected override string Verb => UiText.Get("Verb.Move", "Move");
    protected override string ProgressVerb => UiText.Get("Verb.Moving", "Moving");
    protected override bool DeletesSource => true;

    protected override Task SameFileSystemTransferAsync(IFileSystem fileSystem, Url sourceUrl, Url targetUrl, bool overwrite) =>
        fileSystem.MoveAsync(sourceUrl, targetUrl, overwrite);
}
