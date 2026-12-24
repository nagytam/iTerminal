using iConsole.Desktops;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>
/// Asks what to do about a file already at a copy or move's target in the XAML overwrite dialog, over the desktop's first screen. Prompts
/// are queued one at a time. Cancelling the wait takes the dialog down, so it does not keep the keyboard.
/// </summary>
public sealed class XamlConflictPromptService(IServiceProvider services) : IConflictPromptService
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<(FileConflictChoice Choice, bool ApplyToAll)> ChooseAsync(string title, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var screen = services.GetRequiredService<IDesktop>().Screens[0];
            var dialog = new Dialogs.ConflictPromptDialog(title, message, services.GetRequiredService<IThemeService>(), services);
            if (screen is MainScreen main)
            {
                main.ShowConflictPromptOnIdle(dialog);
            }
            else
            {
                await screen.ShowDialogAsync(dialog);
            }
            try
            {
                return await dialog.WaitForChoiceAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The operation that asked has gone: take its prompt down, or it would keep the keyboard.
                dialog.Abandon();
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }
}
