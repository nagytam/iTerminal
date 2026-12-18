using System.Collections.Concurrent;
using iTerminal.Application.Services.PackageManager;
using iTerminal.Domain.Model.PackageManager;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A package with its version and, when there is one, the newer version.</summary>
public sealed record PackageRow(PackageInfo Package)
{
    /// <summary>
    /// The row as the original lists it: a leading space, the name, the id in brackets and the version. The newer version follows an arrow
    /// only when it differs from the installed one.
    /// </summary>
    public override string ToString()
    {
        var newer = Package.AvailableVersion;
        var version = string.IsNullOrEmpty(newer) || newer == Package.Version ? Package.Version : $"{Package.Version} -> {newer}";
        return version.Length == 0 ? $" {Package.Name}  [{Package.Id}]" : $" {Package.Name}  [{Package.Id}]  {version}";
    }

    /// <summary>Whether a newer version is listed for it; the list shows such a row in yellow.</summary>
    public bool IsUpgradable => Package.AvailableVersion is not null;
}

/// <summary>
/// Alt+F8: the system's packages. The installed ones, or what a search finds. Space or Enter uninstalls an installed package or installs a found
/// one, after a y; the output of the command shows beside the list and follows its end; X cancels a command. Every call runs on its own task.
/// </summary>
public sealed class PackagesModel : ObservableModel, IDisposable
{
    private const string InstalledHints = "Space/Enter:uninstall  s:search  r:refresh  x:cancel  PgUp/PgDn:output  Esc:close";
    private const string SearchHints = "Space/Enter:install  i:installed  s:new search  r:refresh  x:cancel  PgUp/PgDn:output  Esc:close";

    /// <summary>The key hints, in the key bar as the original shows them.</summary>
    public static readonly (string Key, string Description)[] KeyHints =
    [
        ("Space/Enter", "Uninstall or install"), ("s", "Search"), ("r", "Refresh"), ("x", "Cancel"), ("PgUp/PgDn", "Output"), ("Esc", "Close"),
    ];

    /// <summary>How many lines of output the pane shows; the dialog sets it from the pane's height.</summary>
    private int _outputRows;

    /// <summary>The first line the output pane shows, or -1 while it follows the end of the output.</summary>
    private int _outputTop = -1;

    private readonly IPackageManagerService _service;
    private readonly ConcurrentQueue<string> _output = new();
    private readonly List<string> _log = [];

    /// <summary>The output lines the pane shows: a window of the command's output, the newest at the end while it follows.</summary>
    public IReadOnlyList<string> Output { get; private set; } = [];
    private IReadOnlyList<PackageRow> _rows = [];
    private PackageRow? _current;
    private string _query = string.Empty;
    private string _searchQuery = string.Empty;
    private bool _searching;
    private bool _typing;
    private string _status = string.Empty;
    private string? _error;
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
            NotifyState();
        }
    }

    public PackageRow? Current { get => _current; set => Set(ref _current, value); }

    /// <summary>The text of the search box; it is cleared when a search starts.</summary>
    public string Query { get => _query; set => Set(ref _query, value); }

    /// <summary>The package manager's name, with the activity beside it while a listing or a command runs; an error replaces both.</summary>
    public string Heading
    {
        get
        {
            if (_error is not null)
            {
                return $"Error: {_error}";
            }
            var activity = _listing is not null ? "  (loading…)" : _run is not null ? "  (working…)" : string.Empty;
            return _service.DisplayName + activity;
        }
    }

    /// <summary>The line over the list: the installed packages, or the search and what it found.</summary>
    public string ColumnHeading => _searching ? $" Search: {_searchQuery} ({Rows.Count})" : $" Installed ({Rows.Count})";

    /// <summary>What the list shows when it has no rows: the listing in progress, a failed listing, or an empty result.</summary>
    public string EmptyText
    {
        get
        {
            if (_listing is not null)
            {
                return _searching ? $" Searching for \"{_searchQuery}\"…" : $" Loading installed packages from {_service.DisplayName}…";
            }
            if (_error is not null)
            {
                return " Could not list packages — r retries.";
            }
            return _searching ? $" No package matches \"{_searchQuery}\" — s searches again." : " No packages installed.";
        }
    }

    /// <summary>
    /// The footer: the question while one is asked, else the last message of the command or listing, and the key hints after it. While the
    /// search box is up the box takes its place, so this is not drawn then.
    /// </summary>
    public string Footer
    {
        get
        {
            if (_asking is { } row)
            {
                return $"{(_searching ? "Install" : "Uninstall")} {row.Package.Name} ({row.Package.Id})?  y:yes  any other key:no";
            }
            var hints = _searching ? SearchHints : InstalledHints;
            return _status.Length == 0 ? hints : $"{_status}  │ {hints}";
        }
    }

    /// <summary>Whether the search box is up; it takes the footer's place.</summary>
    public bool IsTyping { get => _typing; private set => Set(ref _typing, value); }

    public bool IsNotTyping => !_typing;

    public bool IsAsking => _asking is not null;

    public bool IsRunning => _run is not null;

    /// <summary>The number of lines the output pane has, set by the dialog from the pane's height.</summary>
    public int OutputRows
    {
        get => _outputRows;
        set
        {
            if (_outputRows != value)
            {
                _outputRows = value;
                UpdateOutput();
            }
        }
    }

    public void ShowInstalled()
    {
        _searching = false;
        List(() => _service.GetInstalledPackagesAsync());
    }

    /// <summary>Starts a search for what the search box holds; an empty one starts nothing.</summary>
    public void Search()
    {
        var query = _query.Trim();
        IsTyping = false;
        Query = string.Empty;
        if (query.Length == 0)
        {
            NotifyState();
            return;
        }
        RunSearch(query);
    }

    /// <summary>Opens the search box, empty, over the footer.</summary>
    public void BeginSearch()
    {
        Query = string.Empty;
        IsTyping = true;
        OnPropertyChanged(nameof(IsNotTyping));
    }

    /// <summary>Closes the search box without a search.</summary>
    public void CancelSearch()
    {
        Query = string.Empty;
        IsTyping = false;
        OnPropertyChanged(nameof(IsNotTyping));
    }

    private void RunSearch(string query)
    {
        _searchQuery = query;
        _searching = true;
        List(() => _service.SearchPackagesAsync(query));
    }

    public void Refresh()
    {
        if (_searching)
        {
            RunSearch(_searchQuery);
        }
        else
        {
            ShowInstalled();
        }
    }

    public void AskMainAction()
    {
        if (_run is not null)
        {
            SetStatus("Still working on the last request — x cancels it.");
            return;
        }
        if (_listing is null && _current is { } row)
        {
            _asking = row;
            NotifyState();
        }
    }

    public void Answer(bool yes)
    {
        if (_asking is not { } row)
        {
            return;
        }
        _asking = null;
        if (!yes)
        {
            NotifyState();
            return;
        }
        var install = _searching;
        _log.Clear();
        _outputTop = -1;
        while (_output.TryDequeue(out _))
        {
        }
        UpdateOutput();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        SetStatus($"{(install ? "Installing" : "Uninstalling")} {row.Package.Name}...");
        _run = Task.Run(() => install
            ? _service.InstallAsync(row.Package.Id, _output.Enqueue, token)
            : _service.UninstallAsync(row.Package.Id, _output.Enqueue, token));
    }

    /// <summary>Cancels the running command, if there is one.</summary>
    public void Stop()
    {
        if (_run is null)
        {
            return;
        }
        SetStatus("Cancelling...");
        _cancellation?.Cancel();
    }

    /// <summary>Moves the output window by <paramref name="delta"/> lines; from then on the pane stays where it is, as the original's does.</summary>
    public void ScrollOutput(int delta)
    {
        var rows = Math.Max(0, _outputRows);
        var maxTop = Math.Max(0, _log.Count - rows);
        var top = _outputTop < 0 ? maxTop : _outputTop;
        _outputTop = Math.Clamp(top + delta, 0, maxTop);
        UpdateOutput();
    }

    public void Tick()
    {
        // The end is read before the queue is drained, so the last line is not missed.
        var finished = _run is { IsCompleted: true } done ? done : null;
        var added = false;
        while (_output.TryDequeue(out var line))
        {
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
            UpdateOutput();
        }
        if (finished is not null)
        {
            _run = null;
            var cancelled = finished.IsCanceled;
            if (finished.IsFaulted)
            {
                _log.Add($"Error: {finished.Exception!.GetBaseException().Message}");
                UpdateOutput();
            }
            var exitCode = finished.IsFaulted ? -1 : cancelled ? 0 : finished.Result;
            SetStatus(cancelled ? "Cancelled." : exitCode == 0 ? "Done." : $"Failed (exit {exitCode}).");
            if (!cancelled && exitCode == 0)
            {
                ShowInstalled();
            }
        }
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsFaulted || !listed.Result.Success)
            {
                _error = listed.IsFaulted ? listed.Exception!.GetBaseException().Message : listed.Result.Error;
                NotifyState();
                return;
            }
            _error = null;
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
        _error = null;
        Rows = [];
        _current = null;
        _listing = Task.Run(query);
        NotifyState();
    }

    private void SetStatus(string status)
    {
        _status = status;
        NotifyState();
    }

    /// <summary>Raises the changes of the properties computed from the listing, the command and the footer.</summary>
    private void NotifyState()
    {
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(ColumnHeading));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(Footer));
        OnPropertyChanged(nameof(IsTyping));
        OnPropertyChanged(nameof(IsNotTyping));
    }

    private void UpdateOutput()
    {
        var rows = Math.Max(0, _outputRows);
        var maxTop = Math.Max(0, _log.Count - rows);
        var top = _outputTop < 0 ? maxTop : Math.Min(_outputTop, maxTop);
        Output = _log.Skip(top).Take(rows).ToList();
        OnPropertyChanged(nameof(Output));
    }
}
