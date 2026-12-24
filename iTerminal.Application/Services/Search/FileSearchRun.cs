namespace iTerminal.Application.Services.Search;

/// <summary>
/// One search: what was asked, what it has found and whether it still runs. A run that is kept stays until the application
/// closes, so its <c>search://</c> panel keeps its results while later searches run.
/// </summary>
public sealed class FileSearchRun
{
    private readonly Lock _lock = new();
    private readonly List<FileSearchHit> _hits = [];
    private int _version = 1;

    internal FileSearchRun(string id, FileSearchQuery query)
    {
        Id = id;
        Query = query;
        Progress = new FileSearchProgress(0, 0, 0, query.StartFolder);
    }

    /// <summary>Random, so an address left in the folder history of another session cannot name a new run.</summary>
    public string Id { get; }

    public FileSearchQuery Query { get; }

    public FileSearchProgress Progress { get; internal set; }

    public bool IsRunning { get; private set; } = true;

    public bool IsKept { get; internal set; }

    public string StatusMessage { get; internal set; } = string.Empty;

    /// <summary>Moves on with every change to this run.</summary>
    public int Version => Volatile.Read(ref _version);

    public IReadOnlyList<FileSearchHit> Hits
    {
        get
        {
            lock (_lock)
            {
                return [.. _hits];
            }
        }
    }

    internal CancellationTokenSource Cancellation { get; } = new();

    internal long LastNotifyTicks;

    internal void Add(FileSearchHit hit)
    {
        lock (_lock)
        {
            _hits.Add(hit);
        }

        Interlocked.Increment(ref _version);
    }

    internal void Finish(string message, FileSearchProgress? final)
    {
        if (final is not null)
        {
            Progress = final;
        }

        StatusMessage = message;
        IsRunning = false;
        Interlocked.Increment(ref _version);
    }
}
