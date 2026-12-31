using iConsole.Desktops;
using iConsole.Services;
using iTerminal.Application.AI;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// The AI's actions are approved in the XAML approval dialog, over the desktop's screen, one request at a time. A request with no actions
/// is refused without asking; a cancelled one closes its dialog.
/// </summary>
public sealed class XamlApprovalService(IServiceProvider services) : IAiActionApprovalService, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<bool> ConfirmAsync(AiActionApprovalRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Actions.Count == 0)
        {
            return false;
        }
        await _gate.WaitAsync(cancellationToken);
        Dialogs.ApprovalDialog? dialog = null;
        try
        {
            var screen = services.GetRequiredService<IDesktop>().Screens.FirstOrDefault()
                ?? throw new InvalidOperationException("No screen is available to approve the AI action.");
            dialog = new Dialogs.ApprovalDialog(services.GetRequiredService<IThemeService>(), services, new Models.ApprovalModel(request));
            await screen.ShowDialogAsync(dialog);
            return await dialog.Result.WaitAsync(cancellationToken);
        }
        finally
        {
            // A dialog already closing publishes its own answer; closing it again from here would pop the focus stack twice.
            if (dialog is not null && !dialog.IsClosing && !dialog.Result.IsCompleted)
            {
                dialog.Close();
            }
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}
