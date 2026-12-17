using System.Collections.Concurrent;
using iTerminal.Application.Services.PackageManager;
using iTerminal.Domain.Model.PackageManager;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A package with its version and, when there is one, the newer version.</summary>
public sealed record PackageRow(PackageInfo Package)
{
    /// <summary>The row as the original lists it: the name, the id in brackets, the version, and the newer one when there is one.</summary>
    public override string ToString() =>
        $"{Package.Name}  [{Package.Id}]  {Package.Version}{(Package.AvailableVersion is { Length: > 0 } newer ? $" -> {newer}" : string.Empty)}";
}

/// <summary>
/// Alt+F8: the system's packages. The installed ones, or what a search finds; Enter installs a found package or uninstalls an installed
/// one, after a y. The command's output shows as it comes; X cancels it. Every call runs on its own task.
/// </summary>
public sealed class PackagesModel : ObservableModel, IDisposable
{
    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Space/Enter", "Uninstall or install"), ("s", "Search"), ("r", "Refresh"), ("x", "Cancel"), ("PgUp/PgDn", "Output"), ("Esc", "Close"),
    ];

    /// <summary>The line over the list: the installed packages or what the search found, and the output beside them.</summary>
    public string ColumnHeading => (_searching ? $" Found ({Rows.Count})" : $" Installed ({Rows.Count})").PadRight(60) + "Output";

    private readonly IPackageManagerService _service;
    private readonly ConcurrentQueue<string> _output = new();
    private readonly List<string> _log = [];

    /// <summary>The output of the last command, the newest lines last, as the pane beside the list shows them.</summary>
    public IReadOnlyList<string> Output { get; private set; } = [];
    private IReadOnlyList<PackageRow> _rows = [];
    private PackageRow? _current;
    private string _query = string.Empty;
    private string _heading = string.Empty;
    private bool _searching;
    private string _status = string.Empty;
    private PackageRow? _asking;
    private Task<PackageQueryResult>? _listing;
    private Task<int>? _run;
    private CancellationTokenSource? _cancellation;

    public PackagesModel(IPackageManagerService service)
    {
        _service = service;
        ShowInstalled();
    }

    public IReadOnlyList<PackageRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(ColumnHeading));
        }
    }

    public PackageRow? Current { get => _current; set => Set(ref _current, value); }

    public string Query { get => _query; set => Set(ref _query, value); }

    public string Heading { get => _heading; private set => Set(ref _heading, value); }

    /// <summary>The question, the running command's last line, or how it ended.</summary>
    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _asking is not null;

    public bool IsRunning => _run is not null;

    public void ShowInstalled()
    {
        _searching = false;
        Heading = _service.DisplayName;
        List(() => _service.GetInstalledPackagesAsync());
    }

    public void Search()
    {
        var query = _query.Trim();
        if (query.Length == 0)
        {
            Status = "Type what to search for.";
            return;
        }
        _searching = true;
        Heading = _service.DisplayName;
        List(() => _service.SearchPackagesAsync(query));
    }

    public void Refresh()
    {
        if (_searching)
        {
            Search();
        }
        else
        {
            ShowInstalled();
        }
    }

    public void AskMainAction()
    {
        if (_run is null && _listing is null && _current is { } row)
        {
            _asking = row;
            Status = $"{(_searching ? "Install" : "Uninstall")} {row.Package.Name} ({row.Package.Id})? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_asking is not { } row)
        {
            return;
        }
        _asking = null;
        Status = string.Empty;
        if (!yes)
        {
            return;
        }
        var install = _searching;
        Status = $"{(install ? "Installing" : "Uninstalling")} {row.Package.Name}…";
        _log.Clear();
        Output = [];
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        _run = Task.Run(() => install
            ? _service.InstallAsync(row.Package.Id, _output.Enqueue, token)
            : _service.UninstallAsync(row.Package.Id, _output.Enqueue, token));
    }

    public void Stop() => _cancellation?.Cancel();

    public void Tick()
    {
        // The end is read before the queue is drained, so the last line is not missed.
        var finished = _run is { IsCompleted: true } done ? done : null;
        var added = false;
        while (_output.TryDequeue(out var line))
        {
            Status = line;
            _log.Add(line);
            added = true;
        }
        if (added)
        {
            // The pane keeps the last lines of a long run, not all of them.
            if (_log.Count > 500)
            {
                _log.RemoveRange(0, _log.Count - 500);
            }
            Output = [.. _log];
        }
        if (finished is not null)
        {
            _run = null;
            Status = finished.IsCanceled ? "Cancelled."
                : finished.IsFaulted ? finished.Exception!.GetBaseException().Message
                : finished.Result == 0 ? "Finished." : $"The command failed with code {finished.Result}.";
            ShowInstalled();
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsFaulted || !listed.Result.Success)
            {
                Status = listed.IsFaulted ? listed.Exception!.GetBaseException().Message : listed.Result.Error;
                return;
            }
            Rows = [.. listed.Result.Packages.Select(package => new PackageRow(package))];
            _current = Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
        }
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    private void List(Func<Task<PackageQueryResult>> query)
    {
        Rows = [];
        _current = null;
        _listing = Task.Run(query);
    }
}
