using iTerminal.Application.Services;

namespace iTerminal.Widgets.Services.Travel;

/// <summary>
/// The timetables: their feeds, the download and import of each, and the three lookups the Travel dialog makes (the stops
/// near a place, the stops with a name, the departures of a stop). Each import is kept in <c>&lt;directory&gt;/&lt;feed&gt;.sqlite</c>,
/// so a timetable works offline once it is imported.
/// </summary>
public interface ITravelService
{
    /// <summary>The feeds in effect, the built-in ones first.</summary>
    IReadOnlyList<TravelFeed> Feeds { get; }

    /// <summary>True when the feed has been imported and can be read.</summary>
    bool IsImported(TravelFeed feed);

    /// <summary>Downloads the feed and imports it, replacing the kept timetable only when the new one is complete.</summary>
    Task<GtfsImportSummary> ImportAsync(TravelFeed feed, CancellationToken cancellationToken = default);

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

    public TravelService(ISettingsService settings, IGtfsDownloader downloader, string directory, TimeProvider? time = null)
    {
        Feeds = TravelFeedCatalog.Load(settings);
        _downloader = downloader;
        _directory = directory;
        _time = time ?? TimeProvider.System;
    }

    public IReadOnlyList<TravelFeed> Feeds { get; }

    public bool IsImported(TravelFeed feed) => File.Exists(DatabasePath(feed.Id));

    public async Task<GtfsImportSummary> ImportAsync(TravelFeed feed, CancellationToken cancellationToken = default)
    {
        if (!TravelFeedCatalog.IsValidId(feed.Id))
        {
            throw new ArgumentException($"\"{feed.Id}\" is not a timetable id.", nameof(feed));
        }

        Directory.CreateDirectory(_directory);
        // One import at a time: two downloads of the same national timetable would fight over the same temporary files.
        await _importGate.WaitAsync(cancellationToken);
        try
        {
            string zip = Path.Combine(_directory, feed.Id + ".download.zip");
            try
            {
                await _downloader.DownloadAsync(feed.Source, zip, cancellationToken);
                string database = DatabasePath(feed.Id);
                DateTimeOffset importedAt = _time.GetUtcNow();
                return await Task.Run(() => GtfsImporter.Import(zip, database, importedAt), cancellationToken);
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
}
