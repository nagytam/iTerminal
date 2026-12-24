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

    private int _pasting;

    /// <summary>
    /// Starts a paste of planned files, from any thread: the copy or move runs on a worker, and its progress window opens on the next idle
    /// pass. One paste runs at a time; a second is refused in the status line. What the plan left out is named in the result.
    /// </summary>
    internal void StartPaste(bool move, IReadOnlyList<ShellViewModel.PastePair> pairs, IReadOnlyList<string> leftOut)
    {
        var note = leftOut.Count > 0 ? $" {leftOut.Count} left out: {leftOut[0]}." : string.Empty;
        if (pairs.Count == 0)
        {
            ViewModel.Status = leftOut.Count > 0 ? leftOut[0] : "There is nothing to paste.";
            return;
        }
        if (Interlocked.Exchange(ref _pasting, 1) != 0)
        {
            ViewModel.Status = "A paste is already running.";
            return;
        }
        var progress = new TransferProgressModel("Paste", move ? "Moving" : "Copying");
        ShowTransferProgressOnIdle(progress);
        _ = Task.Run(async () =>
        {
            try
            {
                await ViewModel.PasteTransferAsync(pairs, move, progress, note);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                await ShowErrorAsync(move ? "Move" : "Copy", exception.Message);
            }
            finally
            {
                progress.Finish();
                Interlocked.Exchange(ref _pasting, 0);
            }
        });
    }
}
