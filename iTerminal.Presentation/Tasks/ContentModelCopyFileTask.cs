using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iConsole.Localization;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Application.Services.Checksums;

namespace iTerminal.Presentation.Tasks;

/// <summary>
/// Copies a single file between two <see cref="IFileSystem"/> implementations. See
/// <see cref="ContentModelFileTransferTask"/> for the shared streaming engine.
/// </summary>
public class ContentModelCopyFileTask(IFileSystem source, IFileSystem target, Url sourceUrl, Url targetUrl, FileConflictResolver resolver, IErrorPromptService? errorPromptService = null, TransferVerifier? verifier = null)
    : ContentModelFileTransferTask(source, target, sourceUrl, targetUrl, resolver, errorPromptService, verifier)
{
    protected override string Verb => UiText.Get("Verb.Copy", "Copy");
    protected override string ProgressVerb => UiText.Get("Verb.Copying", "Copying");
    protected override bool DeletesSource => false;

    protected override Task SameFileSystemTransferAsync(IFileSystem fileSystem, Url sourceUrl, Url targetUrl, bool overwrite) =>
        fileSystem.CopyAsync(sourceUrl, targetUrl, overwrite);
}
