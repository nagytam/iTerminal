using System.Globalization;
using iConsole.Data;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the process list; the same process whatever its figures, so the cursor stays on it from one sample to the next.</summary>
public sealed record ProcessRow(ProcessSample Sample, int NameWidth)
{
    public override string ToString()
    {
        var name = Sample.Name.Length > NameWidth ? Sample.Name[..NameWidth] : Sample.Name.PadRight(NameWidth);
        var cpu = Sample.CpuPercent is { } percent ? percent.ToString("N1", CultureInfo.CurrentCulture) + " %" : "-";
        var memory = Sample.WorkingSetBytes is { } bytes ? (bytes / 1024.0 / 1024).ToString("N1", CultureInfo.CurrentCulture) + " MB" : "-";
        return $"{name} {Sample.Id,8} {cpu,8} {memory,11}";
    }

    public bool Equals(ProcessRow? other) => other is not null && other.Sample.Id == Sample.Id;

    public override int GetHashCode() => Sample.Id;
}

/// <summary>What the process list is sorted by.</summary>
public enum ProcessOrder
{
    Cpu,
    Memory,
    Name,
    Id,
}

/// <summary>
/// Alt+F12: the running processes with the processor and memory each uses, sampled about once a second on a background task while the
/// dialog is open. The filter narrows the list by name or id, S changes the order, P pauses it so a row does not move under the cursor, and
/// Delete asks on the status line whether the process under the cursor is ended; only y ends it.
/// </summary>
public sealed class ProcessesModel(Func<IReadOnlyList<ProcessSample>> sample, Func<int, bool> kill) : ObservableModel
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private IReadOnlyList<ProcessSample> _samples = [];
    private IReadOnlyList<ProcessRow> _rows = [];
    private ProcessRow? _current;
    private string _filter = string.Empty;
    private string _status = "Sampling…";
    private ProcessOrder _order = ProcessOrder.Cpu;
    private bool _paused;
    private ProcessSample? _pendingKill;
    private Task<IReadOnlyList<ProcessSample>>? _work;
    private DateTime _lastSample = DateTime.MinValue;
    private int _nameWidth = 40;

    public static string Header(int nameWidth) => $"{"Name".PadRight(nameWidth)} {"PID",8} {"CPU",8} {"Memory",11}";

    public string Columns => Header(_nameWidth);

    public IReadOnlyList<ProcessRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public ProcessRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>A part of the name, or the id.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value ?? string.Empty))
            {
                Layout();
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingKill is not null;

    /// <summary>The list's width: the name takes what the figures leave.</summary>
    public int Width
    {
        set
        {
            var width = Math.Max(10, value - 30);
            if (width != _nameWidth)
            {
                _nameWidth = width;
                OnPropertyChanged(nameof(Columns));
                Layout();
            }
        }
    }

    public static string Footer => "Type to filter  Tab list  S sort  P pause  Del end process  Esc close";

    /// <summary>On the idle passes: a new sample once a second, unless paused; the result when it lands.</summary>
    public void Tick()
    {
        if (_work is { IsCompleted: true } work)
        {
            _work = null;
            if (work.IsCompletedSuccessfully)
            {
                _samples = work.Result;
                Layout();
            }
        }
        if (_work is null && !_paused && DateTime.UtcNow - _lastSample >= Interval)
        {
            _lastSample = DateTime.UtcNow;
            _work = Task.Run(sample);
        }
    }

    public void CycleOrder()
    {
        _order = (ProcessOrder)(((int)_order + 1) % Enum.GetValues<ProcessOrder>().Length);
        Layout();
    }

    public void TogglePause()
    {
        _paused = !_paused;
        Layout();
    }

    /// <summary>Delete: asks whether the process under the cursor is ended.</summary>
    public void AskKill()
    {
        if (_current is null)
        {
            return;
        }
        _pendingKill = _current.Sample;
        Status = $"End {_pendingKill.Name} ({_pendingKill.Id})? (y/n)";
    }

    /// <summary>The answer: y ends it and samples again at once, paused or not.</summary>
    public void Answer(bool yes)
    {
        var target = _pendingKill;
        _pendingKill = null;
        if (!yes || target is null)
        {
            Layout();
            return;
        }
        var ended = kill(target.Id);
        _lastSample = DateTime.MinValue;
        if (_paused && _work is null)
        {
            _work = Task.Run(sample);
        }
        Layout();
        Status = ended ? $"Ended {target.Name} ({target.Id}). " + Status : $"Could not end {target.Name} ({target.Id}): it has ended, or the system refuses.";
    }

    private void Layout()
    {
        IEnumerable<ProcessSample> shown = _samples;
        var filter = _filter.Trim();
        if (filter.Length > 0)
        {
            shown = shown.Where(process => process.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || process.Id.ToString(CultureInfo.InvariantCulture) == filter);
        }
        shown = _order switch
        {
            ProcessOrder.Cpu => shown.OrderByDescending(process => process.CpuPercent ?? 0).ThenBy(process => process.Id),
            ProcessOrder.Memory => shown.OrderByDescending(process => process.WorkingSetBytes ?? 0).ThenBy(process => process.Id),
            ProcessOrder.Name => shown.OrderBy(process => process.Name, StringComparer.OrdinalIgnoreCase).ThenBy(process => process.Id),
            _ => shown.OrderBy(process => process.Id),
        };
        var at = _current;
        var rows = shown.Select(process => new ProcessRow(process, _nameWidth)).ToList();
        Rows = rows;
        Current = (at is null ? null : rows.FirstOrDefault(row => row.Equals(at))) ?? rows.FirstOrDefault();
        if (_pendingKill is null)
        {
            var memory = rows.Sum(row => row.Sample.WorkingSetBytes ?? 0) / 1024.0 / 1024;
            Status = $"{rows.Count} processes, {memory.ToString("N0", CultureInfo.CurrentCulture)} MB.  Sorted by {_order.ToString().ToLowerInvariant()}."
                + (_paused ? "  Paused (P resumes)." : string.Empty);
        }
    }
}
