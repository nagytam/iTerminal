using iConsole.Jobs;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.SystemInfo;
using System.Diagnostics;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// Keeps <see cref="BatteryStatusService"/> up to date for the menu bar's Battery indicator. The read is local and
/// instant (the operating system's power status, or the battery's sysfs entry on Linux), so it runs on the job's own
/// thread every <see cref="Interval"/>; the indicator reads the stored value and never waits for it.
/// </summary>
public class BatteryJob(BatteryStatusService batteryStatus, ISystemProbeFactory probeFactory) : Job
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly BatteryStatusService _batteryStatus = batteryStatus;
    private readonly ISystemProbeFactory _probeFactory = probeFactory;

    /// <summary>How long after start the first read goes out.</summary>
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

        ISystemProbes? probes = null;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                probes ??= _probeFactory.Create();
                _batteryStatus.Report(Read(probes));
            }
            catch (Exception exception)
            {
                // No battery, or the operating system refused the read: the indicator stays hidden.
                _batteryStatus.Report(null);
                Debug.WriteLine($"{nameof(BatteryJob)}.{nameof(RunAsync)} failed: {exception}");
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

    /// <summary>The first battery the machine lists, or <c>null</c> when it lists none.</summary>
    internal static BatteryReading? Read(ISystemProbes probes)
    {
        IReadOnlyList<string> names = probes.BatteryNames();
        return names.Count > 0 ? probes.ReadBattery(names[0]) : null;
    }
}
