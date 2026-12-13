using iTerminal.Presentation.Widgets.Services.Travel;

namespace iTerminal.Xaml.Test;

/// <summary>
/// A timetable already imported, with two stops and their departures a few minutes from now: the sandbox refuses the real download,
/// so the timetables would have nothing to show, and no test reaches the network or the timetable database.
/// </summary>
public sealed class FakeTravel : ITravelService
{
    private static readonly TravelFeed Feed = new("sandbox", "XX", "Sandbox timetable", "https://sandbox.invalid/gtfs.zip");

    private static readonly TravelStop[] All =
    [
        new("sandbox", "s1", "Central Station", 47.5, 19.04),
        new("sandbox", "s2", "Central Market", 47.48, 19.06),
    ];

    public IReadOnlyList<TravelFeed> Feeds => [Feed];

    public bool IsImporting => false;

    public TravelImportStatus? ImportStatus => null;

    public bool IsImported(TravelFeed feed) => true;

    public Task<GtfsImportSummary> ImportAsync(TravelFeed feed, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GtfsImportSummary(2, 1, 1, 2, DateTimeOffset.UtcNow));

    public bool StartImport(IReadOnlyList<TravelFeed> feeds) => false;

    public bool StartAutoLoad() => false;

    public Task<IReadOnlyList<TravelStop>> NearbyStopsAsync(double latitude, double longitude, int count, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TravelStop>>([.. All.Select(stop => stop with { DistanceMeters = 350 })]);

    public Task<IReadOnlyList<TravelStop>> FindStopsAsync(string name, int count, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TravelStop>>([.. All.Where(stop => stop.Name.Contains(name, StringComparison.OrdinalIgnoreCase))]);

    public Task<IReadOnlyList<Departure>> DeparturesAsync(TravelStop stop, DateTimeOffset now, int count, CancellationToken cancellationToken = default)
    {
        var soon = now.AddMinutes(5);
        return Task.FromResult<IReadOnlyList<Departure>>(
        [
            new(soon.LocalDateTime, soon, "M2", "Airport", "t1"),
            new(soon.AddMinutes(10).LocalDateTime, soon.AddMinutes(10), "47", "Old Town", "t2"),
        ]);
    }
}
