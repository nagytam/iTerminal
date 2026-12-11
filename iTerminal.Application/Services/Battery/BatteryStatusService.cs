using iTerminal.Application.Services.SystemInfo;

namespace iTerminal.Application.Services.Battery;

/// <summary>
/// The machine's battery as the menu bar's Battery indicator shows it. Written by <c>BatteryJob</c> and read on the UI
/// thread, so the reading is a single volatile value. <see cref="Reading"/> is <c>null</c> on a machine without a battery
/// (a desktop), and until the first read has finished.
/// </summary>
public sealed class BatteryStatusService
{
    private volatile BatteryReading? _reading;

    /// <summary>The latest reading, or <c>null</c> when there is no battery or none has been read yet.</summary>
    public BatteryReading? Reading => _reading;

    /// <summary>True while a battery has been read; the indicator is shown only then.</summary>
    public bool IsAvailable => _reading is not null;

    /// <summary>Records the outcome of a read; <c>null</c> when the machine has no battery.</summary>
    public void Report(BatteryReading? reading) => _reading = reading;
}
