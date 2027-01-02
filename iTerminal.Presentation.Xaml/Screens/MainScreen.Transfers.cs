using iConsole.Tasks;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Screens;

public sealed partial class MainScreen
{
    private TransferProgressModel? _queuedTransfer;

    /// <summary>
    /// Opens a running copy's or move's progress window on the next idle pass. The command that starts it is still inside the dialog it
    /// was given, and a window opened there would stack on a dialog that is closing.
    /// </summary>
    internal void ShowTransferProgressOnIdle(TransferProgressModel progress) => _queuedTransfer = progress;

    private ConflictPromptDialog? _conflictPrompt;

    /// <summary>
    /// Opens an overwrite question on the next idle pass, from any thread. It is opened there, as the progress window is, so the two have
    /// one order: a progress window never opens over a question that waits for an answer and takes its keys.
    /// </summary>
    internal void ShowConflictPromptOnIdle(ConflictPromptDialog prompt) => PostToIdle(() =>
    {
        _conflictPrompt = prompt;
        _ = ShowDialogAsync(prompt);
    });

    private void ShowQueuedTransferProgress()
    {
        if (_conflictPrompt is { IsAnswered: false } || _queuedTransfer is not { } progress)
        {
            return;
        }
        _queuedTransfer = null;
        // A copy that failed or ended before the idle pass has nothing left to show, and its own message must not be covered.
        if (progress.Finished)
        {
            return;
        }
        _ = ShowDialogAsync(new TransferProgressDialog(ThemeService, Services, progress));
    }

    /// <summary>
    /// Queues a copy, move or paste: it runs as a <see cref="TransferRunTask"/> in the Task Manager's queue, one transfer at a time, and its
    /// progress window opens when it starts. A failure is reported as for any file operation.
    /// </summary>
    internal void EnqueueTransfer(string title, TransferProgressModel progress, Func<PauseGate, Task> body)
    {
        var task = new TransferRunTask(title, progress, gate => RunReportingAsync(() => body(gate), title), () => ShowTransferProgressOnIdle(progress));
        Services.GetRequiredService<TaskManager>().Add(task);
    }

    /// <summary>
    /// Queues a paste of planned files, from any thread. The paste verifies each copy when the "verify after copy" setting is on, the same box
    /// the copy and move dialog keeps. What the plan left out is named in the result.
    /// </summary>
    internal void StartPaste(bool move, IReadOnlyList<ShellViewModel.PastePair> pairs, IReadOnlyList<string> leftOut)
    {
        var note = leftOut.Count > 0 ? $" {leftOut.Count} left out: {leftOut[0]}." : string.Empty;
        if (pairs.Count == 0)
        {
            ViewModel.Status = leftOut.Count > 0 ? leftOut[0] : "There is nothing to paste.";
            return;
        }
        var verify = Services.GetService<iTerminal.Application.Services.ISettingsService>()?.GetAsBool(iTerminal.Domain.Data.Settings.TransferVerifyAfterCopy) ?? false;
        var progress = new TransferProgressModel("Paste", move ? "Moving" : "Copying");
        EnqueueTransfer("Paste", progress, gate => ViewModel.PasteTransferAsync(pairs, move, progress, note, verify, gate));
    }
}
