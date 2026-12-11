using iConsole.Jobs;
using iTerminal.Application.Services.Music;
using System.Diagnostics;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// Keeps <see cref="AudioMenuState"/> up to date for the menu bar's audio widget. Listing the devices may run a child
/// program, so it happens here on the job's thread, every <see cref="Interval"/>; a device plugged in or out shows in
/// the widget within that time.
/// </summary>
public class AudioDeviceJob(AudioMenuState audioMenuState, IAudioDeviceService outputService, IAudioInputDeviceService inputService) : Job
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private readonly AudioMenuState _audioMenuState = audioMenuState;
    private readonly IAudioDeviceService _outputService = outputService;
    private readonly IAudioInputDeviceService _inputService = inputService;

    /// <summary>How long after start the first listing goes out.</summary>
    public TimeSpan FirstReadDelay { get; init; } = TimeSpan.FromSeconds(2);

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(FirstReadDelay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                _audioMenuState.Report(_outputService.GetDevices(), _inputService.GetDevices());
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"{nameof(AudioDeviceJob)}.{nameof(RunAsync)} failed: {exception}");
            }

            try
            {
                await Task.Delay(Interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
