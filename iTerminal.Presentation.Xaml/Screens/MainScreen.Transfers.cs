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

    private void ShowQueuedTransferProgress()
    {
        if (_queuedTransfer is not { } progress)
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
}
