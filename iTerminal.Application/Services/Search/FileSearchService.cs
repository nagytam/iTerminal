using iConsole.Localization;
using Serilog;

namespace iTerminal.Application.Services.Search;

/// <summary>
/// The application's searches: started from the F7 dialog or a saved search, read by that dialog and by the
/// <c>search://</c> panels.
///
/// <para>A singleton because the results outlive the dialog that asked for them — "put the hits in
/// the panel" is the point of a file manager's search, and the panel is built after the dialog has
/// closed. The latest run is the one the members without an id speak of. Starting a search cancels
/// and drops the latest run unless it was kept; a kept run goes on and stays until the application
/// closes. Each run holds its own hits, so a walk that is cancelled late cannot add to another's.</para>
/// </summary>
public sealed class FileSearchService(ILogger? logger = null) : IFileSearchService
{
    /// <summary>The fastest <see cref="ResultsChanged"/> is raised while a search runs.</summary>
    public static readonly TimeSpan NotifyInterval = TimeSpan.FromMilliseconds(250);

    private readonly Lock _lock = new();
    private readonly List<FileSearchRun> _kept = [];
    private volatile FileSearchRun? _latest;
    private int _started;

    public FileSearchRun? Latest => _latest;

    public IReadOnlyList<FileSearchRun> Kept
    {
        get
        {
            lock (_lock)
            {
                return [.. _kept];
            }
        }
    }

    public FileSearchRun? Find(string id)
    {
        lock (_lock)
        {
            return _latest?.Id == id ? _latest : _kept.Find(run => run.Id == id);
        }
    }

    public FileSearchQuery? Query => _latest?.Query;

    public FileSearchProgress Progress => _latest?.Progress ?? new(0, 0, 0, string.Empty);

    public bool IsRunning => _latest?.IsRunning == true;

    public bool AnyRunning => IsRunning || Kept.Any(run => run.IsRunning);

    public string StatusMessage => _latest?.StatusMessage ?? string.Empty;

    /// <summary>Moves on with every change to the latest run, so a poller can tell cheaply whether to redraw.</summary>
    public int Version => _latest is { } run ? unchecked((_started << 20) + run.Version) : 0;

    /// <summary>The search started last; nothing waits on it — it exists so a test can.</summary>
    public Task SearchTask { get; private set; } = Task.CompletedTask;

    public event EventHandler? ResultsChanged;

    public event EventHandler? KeptChanged;

    public IReadOnlyList<FileSearchHit> Hits => _latest?.Hits ?? [];

    public Task StartAsync(FileSearchQuery query)
    {
        FileSearchRun run = new(Guid.NewGuid().ToString("N")[..8], query)
        {
            StatusMessage = UiText.Get("Msg.Searching", "Searching…"),
        };
        lock (_lock)
        {
            if (_latest is { IsKept: false } dropped)
            {
                dropped.Cancellation.Cancel();
            }

            _latest = run;
            _started++;
        }

        Notify(run, force: true);

        SearchTask = Task.Run(() =>
        {
            try
            {
                var final = FileSearch.Run(
                    query,
                    hit =>
                    {
                        run.Add(hit);
                        Notify(run, force: false);
                    },
                    progress =>
                    {
                        run.Progress = progress;
                        Notify(run, force: false);
                    },
                    run.Cancellation.Token);

                run.Finish(Describe(final), final);
            }
            catch (OperationCanceledException)
            {
                run.Finish("Search stopped.", null);
            }
            catch (Exception exception)
            {
                logger?.Warning(exception, "File search failed");
                run.Finish($"Search failed: {exception.Message}", null);
            }

            Notify(run, force: true);
        }, CancellationToken.None);

        return SearchTask;
    }

    public void Keep(string id)
    {
        lock (_lock)
        {
            if (_latest is not { } run || run.Id != id || run.IsKept)
            {
                return;
            }

            run.IsKept = true;
            _kept.Add(run);
        }

        KeptChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel() => _latest?.Cancellation.Cancel();

    public void CancelAll()
    {
        Cancel();
        foreach (FileSearchRun run in Kept)
        {
            run.Cancellation.Cancel();
        }
    }

    internal static string Describe(FileSearchProgress progress)
    {
        var limitNote = progress.Hits >= FileSearch.MaxHits ? "+ (stopped at the limit)" : string.Empty;
        var found = progress.Hits == 0 ? "Nothing found" : $"Found {progress.Hits:N0}{limitNote}";
        return $"{found} in {progress.FilesScanned:N0} file{(progress.FilesScanned == 1 ? string.Empty : "s")}, {progress.FoldersScanned:N0} folder{(progress.FoldersScanned == 1 ? string.Empty : "s")}.";
    }

    /// <summary>
    /// Raised from the walk's own thread, so it is throttled per run: a search over a source tree finds
    /// hundreds of hits a second, and every listener repaints on each.
    /// </summary>
    private void Notify(FileSearchRun run, bool force)
    {
        var now = Environment.TickCount64;
        var last = Interlocked.Read(ref run.LastNotifyTicks);
        if (!force && now - last < NotifyInterval.TotalMilliseconds)
        {
            return;
        }

        Interlocked.Exchange(ref run.LastNotifyTicks, now);
        try
        {
            ResultsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            logger?.Warning(exception, "A search results listener failed");
        }
    }
}

/// <summary>See <see cref="FileSearchService"/>.</summary>
public interface IFileSearchService
{
    /// <summary>The run started last, or null before the first.</summary>
    FileSearchRun? Latest { get; }

    /// <summary>The runs that stay until the application closes, oldest first.</summary>
    IReadOnlyList<FileSearchRun> Kept { get; }

    /// <summary>The latest or a kept run with this id, or null.</summary>
    FileSearchRun? Find(string id);

    FileSearchQuery? Query { get; }
    IReadOnlyList<FileSearchHit> Hits { get; }
    FileSearchProgress Progress { get; }
    bool IsRunning { get; }

    /// <summary>Whether the latest run or any kept one is still searching.</summary>
    bool AnyRunning { get; }

    string StatusMessage { get; }
    int Version { get; }

    /// <summary>Raised, at most every <see cref="FileSearchService.NotifyInterval"/> per run, while results arrive, and once at the end.</summary>
    event EventHandler? ResultsChanged;

    /// <summary>Raised when a run is kept.</summary>
    event EventHandler? KeptChanged;

    /// <summary>Starts <paramref name="query"/> on a background task and returns that task; the latest run is cancelled unless kept.</summary>
    Task StartAsync(FileSearchQuery query);

    /// <summary>Keeps the latest run, when it has this id.</summary>
    void Keep(string id);

    /// <summary>Stops the latest run.</summary>
    void Cancel();

    /// <summary>Stops every running search.</summary>
    void CancelAll();
}
