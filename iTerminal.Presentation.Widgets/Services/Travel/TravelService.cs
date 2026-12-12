using iTerminal.Application.Services;

namespace iTerminal.Presentation.Widgets.Services.Travel;

/// <summary>
/// The timetables: their feeds, the download and import of each, and the three lookups the Travel dialog makes (the stops
/// near a place, the stops with a name, the departures of a stop). Each import is kept in <c>&lt;directory&gt;/&lt;feed&gt;.sqlite</c>,
/// so a timetable works offline once it is imported. An import run goes on in the background: the Travel dialog starts it,
/// reads its <see cref="ImportStatus"/> to show the progress, and closing the dialog does not stop it.
/// </summary>
public interface ITravelService
{
    /// <summary>The feeds in effect, the built-in ones first.</summary>
    IReadOnlyList<TravelFeed> Feeds { get; }

    /// <summary>True when the feed has been imported and can be read.</summary>
    bool IsImported(TravelFeed feed);

    /// <summary>Downloads the feed and imports it, replacing the kept timetable only when the new one is complete.</summary>
    Task<GtfsImportSummary> ImportAsync(TravelFeed feed, CancellationToken cancellationToken = default);

    /// <summary>True while an import run is going on.</summary>
    bool IsImporting { get; }

    /// <summary>
    /// The state of the latest import run: the feed being imported and its progress, or, once a feed is done, its summary or the
    /// error that stopped it. Null until a run has started in this session.
    /// </summary>
    TravelImportStatus? ImportStatus { get; }

    /// <summary>
    /// Starts a background run that imports the feeds one after the other, each replacing its kept timetable when complete.
    /// Returns false, changing nothing, when a run is already going on or there is no feed to import.
    /// </summary>
    bool StartImport(IReadOnlyList<TravelFeed> feeds);

    /// <summary>
    /// The first opening of the Travel dialog in this session: starts a run for the feeds not yet imported. Later calls return
    /// false, so a failed import is retried by hand (F8), not on every opening.
    /// </summary>
    bool StartAutoLoad();

    /// <summary>The stops nearest to a point, across every imported feed, nearest first.</summary>
    Task<IReadOnlyList<TravelStop>> NearbyStopsAsync(double latitude, double longitude, int count, CancellationToken cancellationToken = default);

    /// <summary>The stops whose name contains the text, across every imported feed.</summary>
    Task<IReadOnlyList<TravelStop>> FindStopsAsync(string name, int count, CancellationToken cancellationToken = default);

    /// <summary>The next departures from a stop at or after <paramref name="now"/>, on the timetable's own clock.</summary>
    Task<IReadOnlyList<Departure>> DeparturesAsync(TravelStop stop, DateTimeOffset now, int count, CancellationToken cancellationToken = default);
}

public sealed class TravelService : ITravelService
{
    private readonly string _directory;
    private readonly IGtfsDownloader _downloader;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _importGate = new(1, 1);
    private readonly Lock _runGate = new();
    private Task? _run;
    private TravelImportStatus? _status;
    private bool _autoLoadStarted;

    public TravelService(ISettingsService settings, IGtfsDownloader downloader, string directory, TimeProvider? time = null)
    {
        Feeds = TravelFeedCatalog.Load(settings);
        _downloader = downloader;
        _directory = directory;
        _time = time ?? TimeProvider.System;
    }

    public IReadOnlyList<TravelFeed> Feeds { get; }

    public bool IsImported(TravelFeed feed) => File.Exists(DatabasePath(feed.Id));

    public bool IsImporting
    {
        get
        {
            lock (_runGate)
            {
                return _run is not null;
            }
        }
    }

    public TravelImportStatus? ImportStatus
    {
        get
        {
            lock (_runGate)
            {
                return _status;
            }
        }
    }

    /// <summary>The run the latest <see cref="StartImport"/> started, or null when none is going on. Tests wait on it.</summary>
    internal Task? ImportRun
    {
        get
        {
            lock (_runGate)
            {
                return _run;
            }
        }
    }

    public async Task<GtfsImportSummary> ImportAsync(TravelFeed feed, CancellationToken cancellationToken = default) =>
        await ImportFeedAsync(feed, progress: null, cancellationToken);

    public bool StartImport(IReadOnlyList<TravelFeed> feeds)
    {
        if (feeds.Count == 0)
        {
            return false;
        }

        List<TravelFeed> queue = [.. feeds];
        lock (_runGate)
        {
            if (_run is not null)
            {
                return false;
            }

            // The first status is set before the run starts, so the dialog shows the import at once, not after the first pass.
            _status = new TravelImportStatus(queue[0], new GtfsImportProgress(TravelImportPhase.Downloading, string.Empty, 0, 0), null, null);
            _run = Task.Run(() => RunImportsAsync(queue));
            return true;
        }
    }

    public bool StartAutoLoad()
    {
        lock (_runGate)
        {
            if (_autoLoadStarted)
            {
                return false;
            }

            _autoLoadStarted = true;
        }

        return StartImport([.. Feeds.Where(feed => !IsImported(feed))]);
    }

    public Task<IReadOnlyList<TravelStop>> NearbyStopsAsync(double latitude, double longitude, int count, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            List<TravelStop> stops = [.. ImportedDatabases().SelectMany(database => database.AllStops())
                .Select(stop => stop with { DistanceMeters = GeoDistance.Meters(latitude, longitude, stop.Latitude, stop.Longitude) })
                .OrderBy(stop => stop.DistanceMeters)
                .Take(count)];
            return (IReadOnlyList<TravelStop>)stops;
        }, cancellationToken);

    public Task<IReadOnlyList<TravelStop>> FindStopsAsync(string name, int count, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            List<TravelStop> stops = [.. ImportedDatabases()
                .SelectMany(database => database.FindStops(name, count))
                .OrderBy(stop => stop.Name.Length)
                .ThenBy(stop => stop.Name, StringComparer.CurrentCultureIgnoreCase)
                .Take(count)];
            return (IReadOnlyList<TravelStop>)stops;
        }, cancellationToken);

    public Task<IReadOnlyList<Departure>> DeparturesAsync(TravelStop stop, DateTimeOffset now, int count, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            if (!TravelFeedCatalog.IsValidId(stop.FeedId))
            {
                return Array.Empty<Departure>();
            }

            return new TimetableDatabase(DatabasePath(stop.FeedId), stop.FeedId).Departures(stop.Id, now, count);
        }, cancellationToken);

    /// <summary>
    /// Imports the feeds one after the other, publishing each step as its status. A feed that fails does not stop the rest;
    /// the run ends when the last feed is done.
    /// </summary>
    private async Task RunImportsAsync(List<TravelFeed> feeds)
    {
        try
        {
            for (int index = 0; index < feeds.Count; index++)
            {
                TravelFeed feed = feeds[index];
                try
                {
                    GtfsImportSummary summary = await ImportFeedAsync(
                        feed,
                        new ActionProgress<GtfsImportProgress>(progress => Publish(new TravelImportStatus(feed, progress, null, null))),
                        CancellationToken.None);
                    Publish(new TravelImportStatus(feed, null, summary, null));
                }
                catch (Exception exception)
                {
                    Publish(new TravelImportStatus(feed, null, null, exception.Message));
                }
            }
        }
        finally
        {
            lock (_runGate)
            {
                _run = null;
            }
        }
    }

    private void Publish(TravelImportStatus status)
    {
        lock (_runGate)
        {
            _status = status;
        }
    }

    /// <summary>Downloads one feed and imports it. Imports run one at a time: two downloads of the same timetable would fight over the same files.</summary>
    private async Task<GtfsImportSummary> ImportFeedAsync(TravelFeed feed, IProgress<GtfsImportProgress>? progress, CancellationToken cancellationToken)
    {
        if (!TravelFeedCatalog.IsValidId(feed.Id))
        {
            throw new ArgumentException($"\"{feed.Id}\" is not a timetable id.", nameof(feed));
        }

        Directory.CreateDirectory(_directory);
        await _importGate.WaitAsync(cancellationToken);
        try
        {
            string zip = Path.Combine(_directory, feed.Id + ".download.zip");
            try
            {
                await _downloader.DownloadAsync(feed.Source, zip, progress, cancellationToken);
                string database = DatabasePath(feed.Id);
                DateTimeOffset importedAt = _time.GetUtcNow();
                return await Task.Run(() => GtfsImporter.Import(zip, database, importedAt, progress), cancellationToken);
            }
            finally
            {
                TryDelete(zip);
            }
        }
        finally
        {
            _importGate.Release();
        }
    }

    private IEnumerable<TimetableDatabase> ImportedDatabases() =>
        Feeds.Where(IsImported).Select(feed => new TimetableDatabase(DatabasePath(feed.Id), feed.Id));

    private string DatabasePath(string feedId) => Path.Combine(_directory, feedId + ".sqlite");

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // The next import overwrites it.
        }
    }

    /// <summary>Hands each report to an action on the thread that made it; the import reports from its own task.</summary>
    private sealed class ActionProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
