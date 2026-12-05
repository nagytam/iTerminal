using System.Diagnostics;
using iConsole.Jobs;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Jobs;

public class SettingsSynchronizationJob(ISettingsService settingsService) 
    : Job
{
    private ISettingsService _settingsService { get; set; } = settingsService;

    protected override Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            WriteIfDirty();
            if (!cancellationToken.IsCancellationRequested)
            {
                // WaitHandle.WaitOne returns immediately once cancellationToken fires, unlike
                // Thread.Sleep, so shutdown (e.g. F10 Quit) isn't stalled waiting out the interval.
                cancellationToken.WaitHandle.WaitOne(1000);
            }
        }
        return Task.CompletedTask;
    }

    private void WriteIfDirty()
    {
        try
        {
            if (_settingsService.IsDirty)
            {
                _settingsService.Write();
            }
        }
        catch (Exception exception)
        {
            // Kept running: the next pass tries again. Traced, so settings that cannot be saved are not lost silently.
            Debug.WriteLine($"{nameof(SettingsSynchronizationJob)}.{nameof(WriteIfDirty)} failed: {exception}");
        }
    }

    public override void OnAfterStop()
    {
        WriteIfDirty();
    }
}
