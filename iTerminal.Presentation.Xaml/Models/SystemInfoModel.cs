using System.Globalization;
using System.Runtime.InteropServices;
using iConsole.Data;
using iTerminal.Application.Services.SystemInfo;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Ctrl+F11: the system report. It probes nothing itself: while the dialog is open it holds a watch on the sampler
/// (<see cref="ISystemSampler"/>), and on the idle passes formats the latest snapshot it published, so a slow probe never holds up a key.
/// </summary>
public sealed class SystemInfoModel(ISystemSampler sampler) : ObservableModel
{
    private const int LabelWidth = 22;
    private IDisposable? _watch;
    private SystemSnapshot? _shown;
    private bool _shownFailing;
    private IReadOnlyList<string> _lines = ["Collecting…"];
    private string? _current;

    public IReadOnlyList<string> Lines
    {
        get => _lines;
        private set => Set(ref _lines, value);
    }

    public string? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public static string Footer => "Up/Down PgUp/PgDn scroll  Esc close";

    public void Start() => _watch ??= sampler.Watch();

    public void Stop()
    {
        _watch?.Dispose();
        _watch = null;
    }

    /// <summary>On the idle passes: the report again when the sampler has published a new snapshot.</summary>
    public void Tick()
    {
        var snapshot = sampler.Current;
        var failing = sampler.PassFailing;
        if (snapshot is null)
        {
            Lines = [failing ? "Collecting… (the system is not answering)" : "Collecting…"];
            return;
        }
        if (ReferenceEquals(snapshot, _shown) && failing == _shownFailing)
        {
            return;
        }
        _shown = snapshot;
        _shownFailing = failing;
        var at = _lines.ToList().IndexOf(_current ?? string.Empty);
        Lines = Report(snapshot, failing);
        Current = _lines[Math.Clamp(at, 0, _lines.Count - 1)];
    }

    /// <summary>The report's lines: the figures people open it for first, then the detail.</summary>
    public static IReadOnlyList<string> Report(SystemSnapshot s, bool failing)
    {
        var lines = new List<string>();
        if (failing)
        {
            lines.Add("(The last pass failed: the figures may be out of date.)");
        }
        lines.Add("Summary");
        lines.Add(Row("Processor load", Value(s.CpuLoadPercent, Percent)));
        lines.Add(Row("Memory used", MemoryUsed(s)));
        lines.Add(Row("Graphics load", Value(s.GpuLoadPercent, Percent)));
        lines.Add(string.Empty);
        lines.Add("Operating system");
        lines.Add(Row("Description", Value(s.OperatingSystem, v => v)));
        lines.Add(Row("Architecture", Value(s.Architecture, v => v)));
        lines.Add(Row("Framework", Value(s.Framework, v => v)));
        lines.Add(Row("Machine name", Environment.MachineName));
        lines.Add(Row("Process", RuntimeInformation.ProcessArchitecture + (Environment.Is64BitProcess ? ", 64-bit" : ", 32-bit")));
        lines.Add(string.Empty);
        lines.Add("Processor");
        lines.Add(Row("Model", Value(s.CpuModel, v => v)));
        lines.Add(Row("Logical processors", Value(s.LogicalProcessors, v => v.ToString(CultureInfo.CurrentCulture))));
        lines.Add(string.Empty);
        lines.Add("Memory");
        lines.Add(Row("Physical (total)", Value(s.PhysicalMemoryTotal, v => Gigabytes((long)v))));
        lines.Add(Row("Available", Value(s.PhysicalMemoryAvailable, v => Gigabytes((long)v))));
        lines.Add(string.Empty);
        lines.Add("Graphics");
        if (s.Gpus is { State: ProbeState.Ok, Value: { Count: > 0 } gpus })
        {
            lines.AddRange(gpus.Select(gpu => Row(gpu.Name, gpu.VideoMemoryBytes is { } memory ? Gigabytes(memory) : "not reported")));
        }
        else
        {
            lines.Add("  " + Word(s.Gpus.State));
        }
        lines.Add(string.Empty);
        lines.Add("Drives");
        if (s.DriveNames.State != ProbeState.Ok)
        {
            lines.Add("  " + Word(s.DriveNames.State));
        }
        foreach (var drive in s.Drives)
        {
            lines.Add(drive.Value is { State: ProbeState.Ok, Value: { IsReady: true } d }
                ? Row(drive.Name, $"{Gigabytes(d.FreeBytes)} free of {Gigabytes(d.TotalBytes)}  {d.Format}  {d.DriveType}")
                : Row(drive.Name, Word(drive.Value.State)));
        }
        lines.Add(string.Empty);
        lines.Add("Network interfaces");
        if (s.Interfaces is { State: ProbeState.Ok, Value: { } interfaces })
        {
            foreach (var nic in interfaces)
            {
                lines.Add(Row(nic.Name, $"{nic.Type}, {nic.Status}"));
                lines.AddRange(nic.Addresses.Select(address => "    " + address));
            }
        }
        else
        {
            lines.Add("  " + Word(s.Interfaces.State));
        }
        return lines;
    }

    private static string Row(string label, string value) => "  " + (label + ":").PadRight(LabelWidth) + " " + value;

    private static string Value<T>(Probed<T> probe, Func<T, string> format) =>
        probe.State == ProbeState.Ok && probe.Value is { } value ? format(value) : Word(probe.State);

    private static string Word(ProbeState state) => state switch
    {
        ProbeState.NotReported => "not reported",
        ProbeState.NotAnswering => "not answering",
        ProbeState.Measuring => "measuring…",
        _ => "none",
    };

    private static string Percent(double value) => value.ToString("N0", CultureInfo.CurrentCulture) + " %";

    private static string Gigabytes(long bytes) => (bytes / 1024.0 / 1024 / 1024).ToString("N1", CultureInfo.CurrentCulture) + " GB";

    private static string MemoryUsed(SystemSnapshot s) =>
        s.PhysicalMemoryTotal is { State: ProbeState.Ok, Value: > 0 } total && s.PhysicalMemoryAvailable is { State: ProbeState.Ok } available
            ? $"{Gigabytes((long)(total.Value - available.Value))} of {Gigabytes((long)total.Value)} ({(total.Value - available.Value) * 100.0 / total.Value:N0} %)"
            : Word(s.PhysicalMemoryTotal.State);
}
