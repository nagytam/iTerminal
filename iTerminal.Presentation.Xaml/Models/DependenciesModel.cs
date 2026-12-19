using iConsole.Data;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A dependency that has something to install or update, ticked or not.</summary>
public sealed record DependencyRow(RuntimeDependencyStatus Status, bool Ticked)
{
    public override string ToString()
    {
        var state = Status.State == RuntimeDependencyState.Missing
            ? $"missing, {Status.TargetVersion ?? "the newest"} would be installed"
            : $"{Status.InstalledVersion} installed, {Status.TargetVersion} is newer";
        return $"{(Ticked ? "▣" : "□")} {Status.Name,-22} {state}";
    }

    public bool Equals(DependencyRow? other) => other is not null && other.Status.Id == Status.Id;

    public override int GetHashCode() => Status.Id.GetHashCode(StringComparison.Ordinal);
}

/// <summary>
/// The components iTerminal downloads rather than ships (<see cref="IRuntimeDependencyService"/>), the ones missing or with a newer
/// version, and installing them. It opens at start-up when one is due to be offered, and from Help while there is anything to do.
/// Everything that needs work starts ticked; Space ticks, Enter installs the ticked ones (the service runs the install on its own
/// task, and the log shows how it goes), S skips the ticked versions until a newer one, P stops offering the dependency under the cursor
/// for good, Esc closes.
/// </summary>
public sealed class DependenciesModel(IRuntimeDependencyService service) : ObservableModel
{
    private const int LogRows = 4;

    private readonly HashSet<string> _unticked = new(StringComparer.Ordinal);
    private IReadOnlyList<DependencyRow> _rows = [];
    private DependencyRow? _current;
    private IReadOnlyList<string> _log = [];
    private string _detail = string.Empty;
    private string _status = string.Empty;
    private IReadOnlyList<RuntimeDependencyStatus>? _seen;
    private bool _wasBusy;

    /// <summary>Whether anything is left to install or update; false until the service's first check has landed.</summary>
    public static bool HasWork(IRuntimeDependencyService service) =>
        service.IsReady && service.Statuses.Any(status => status.State != RuntimeDependencyState.Installed);

    public IReadOnlyList<DependencyRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public DependencyRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                Detail = Describe(value?.Status);
            }
        }
    }

    /// <summary>What the dependency under the cursor is for, and a note or the problem of the last check.</summary>
    public string Detail
    {
        get => _detail;
        private set => Set(ref _detail, value);
    }

    public IReadOnlyList<string> Log
    {
        get => _log;
        private set => Set(ref _log, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Footer => "Space tick  Enter install  S skip these versions  P never offer this  Esc close";

    public IReadOnlyCollection<string> TickedIds => [.. _rows.Where(row => row.Ticked).Select(row => row.Status.Id)];

    public void Toggle()
    {
        if (_current is not { } row || service.IsBusy)
        {
            return;
        }
        if (!_unticked.Remove(row.Status.Id))
        {
            _unticked.Add(row.Status.Id);
        }
        Relist(service.Statuses);
    }

    public void Install()
    {
        if (service.IsBusy)
        {
            return;
        }
        var ids = TickedIds;
        if (ids.Count == 0)
        {
            Status = "Nothing is ticked: Space ticks a dependency.";
            return;
        }
        Status = $"Installing {string.Join(", ", _rows.Where(row => row.Ticked).Select(row => row.Status.Name))}…";
        service.StartInstall(ids);
    }

    /// <summary>S: these versions are not offered again; a newer one is.</summary>
    public void SkipVersions() => service.SkipOffers(TickedIds);

    /// <summary>P: the dependency under the cursor is not offered again at all.</summary>
    public void SkipForGood()
    {
        if (_current is not { } row)
        {
            return;
        }
        service.SetPermanentlySkipped(row.Status.Id, true);
        Status = $"{row.Status.Name} will not be offered again.";
    }

    /// <summary>On the idle passes: the list when the service replaced it, and the install's log and outcome.</summary>
    public void Tick()
    {
        var statuses = service.Statuses;
        if (!ReferenceEquals(statuses, _seen))
        {
            _seen = statuses;
            Relist(statuses);
        }
        var log = service.Log;
        if (log.Count != _log.Count || (log.Count > 0 && log[^1] != _log[^1]))
        {
            Log = [.. log.Skip(Math.Max(0, log.Count - LogRows))];
        }
        var busy = service.IsBusy;
        if (_wasBusy && !busy)
        {
            Status = _rows.Count == 0 ? "Everything is installed." : "The install finished; what is listed still needs work.";
        }
        _wasBusy = busy;
    }

    private void Relist(IReadOnlyList<RuntimeDependencyStatus> statuses)
    {
        var at = _current;
        Rows = [.. statuses.Where(status => status.State != RuntimeDependencyState.Installed)
            .Select(status => new DependencyRow(status, !_unticked.Contains(status.Id)))];
        Current = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
        // A ticked row is a new record that equals the old: the detail and the row's text are read again.
        Detail = Describe(_current?.Status);
        if (_status.Length == 0)
        {
            Status = _rows.Count == 0 ? "Everything is installed." : $"{_rows.Count} to install or update.";
        }
    }

    private static string Describe(RuntimeDependencyStatus? status) => status is null
        ? string.Empty
        : status.Purpose + (status.Problem is { } problem ? "  " + problem : status.Note is { } note ? "  " + note : string.Empty);
}
