using iConsole.Jobs;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services.Music;
using System.Diagnostics;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// Keeps <see cref="AudioMenuState"/> up to date for the menu bar's audio widget and its sound control. Every
/// <see cref="Interval"/> it publishes what the output service already knows, which reads a cache and costs nothing. Every
/// <see cref="ScanInterval"/> it asks the system again: the output service re-probes in the background, and the microphones
/// are listed here, on the job's thread, because listing them runs child programs. A device plugged in or out shows within
/// one scan.
/// </summary>
public class AudioDeviceJob(AudioMenuState audioMenuState, IAudioDeviceService outputService, IAudioInputDeviceService inputService) : Job
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan DefaultScanInterval = TimeSpan.FromMinutes(1);

    private readonly AudioMenuState _audioMenuState = audioMenuState;
    private readonly IAudioDeviceService _outputService = outputService;
    private readonly IAudioInputDeviceService _inputService = inputService;

    /// <summary>How long after start the first listing goes out.</summary>
    public TimeSpan FirstReadDelay { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>How long between two scans of the system for devices.</summary>
    public TimeSpan ScanInterval { get; init; } = DefaultScanInterval;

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

        IReadOnlyList<AudioDevice> inputs = [];
        var scanned = false;
        var nextScan = DateTime.UtcNow;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.UtcNow >= nextScan)
                {
                    if (scanned)
                    {
                        _outputService.Refresh();
                    }
                    inputs = _inputService.GetDevices();
                    scanned = true;
                    nextScan = DateTime.UtcNow + ScanInterval;
                }
                _audioMenuState.Report(_outputService.GetDevices(), inputs);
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
