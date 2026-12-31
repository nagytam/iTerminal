using System.Globalization;
using iConsole.Localization;
using iTerminal.Presentation.Widgets.Services.Travel;
using iTerminal.Presentation.Widgets.Services.Weather;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A timetable catalog in effect, marked downloaded or available.</summary>
public sealed record FeedRow(TravelFeed Feed, bool Downloaded)
{
    public override string ToString() =>
        (Downloaded ? UiText.Get("Travel.Downloaded", "downloaded") : UiText.Get("Travel.Available", "available")).PadRight(12) + Feed.Name;
}

/// <summary>A stop, with its distance when it was found near a place.</summary>
public sealed record StopRow(TravelStop Stop)
{
    public override string ToString() =>
        (Stop.DistanceMeters is { } metres ? TravelFormatting.FormatDistance(metres) + "  " : string.Empty) + Stop.Name;
}

/// <summary>A departure, with the wait counted from when the list was read.</summary>
public sealed record DepartureRow(Departure Departure, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// The timetables: the next departures from a stop, found three ways. F5 takes the stops near the home place Weather keeps; F6 searches a
/// place (a stop named so first, then the stops near the place); F7 searches a stop by name. Enter on a stop shows its departures. The first
/// opening imports the configured timetables not yet imported, and F8 imports them all again; the import belongs to the service and goes
/// on when the dialog closes, its progress on the status line. Lookups run through one <see cref="LatestRequest{TOutcome}"/>.
/// </summary>
public sealed class TravelModel(ITravelService travel, IForecastService forecasts, TimeProvider time) : ObservableModel
{
    public const int StopLimit = TravelFormatting.StopLimit;
    public const int DepartureLimit = TravelFormatting.DepartureLimit;

    private sealed record Outcome(
        IReadOnlyList<TravelStop>? Stops = null,
        IReadOnlyList<Departure>? Departures = null,
        TravelStop? Stop = null,
        string? Title = null,
        string? Text = null);

    private readonly LatestRequest<Outcome> _request = new();
    private bool _searchesStops;
    private string _query = string.Empty;
    private IReadOnlyList<FeedRow> _feeds = [];
    private IReadOnlyList<StopRow> _stops = [];
    private StopRow? _currentStop;
    private IReadOnlyList<DepartureRow> _departures = [];
    private DepartureRow? _currentDeparture;
    private string _stopsHeading = UiText.Get("Travel.Stops", "Stops");
    private string _departuresHeading = UiText.Get("Travel.Departures", "Departures");
    private string _status = string.Empty;
    private TravelImportStatus? _shownImport;
    private string? _shownImportText;

    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public IReadOnlyList<FeedRow> Feeds
    {
        get => _feeds;
        private set => Set(ref _feeds, value);
    }

    public IReadOnlyList<StopRow> Stops
    {
        get => _stops;
        private set => Set(ref _stops, value);
    }

    public StopRow? CurrentStop
    {
        get => _currentStop;
        set => Set(ref _currentStop, value);
    }

    public IReadOnlyList<DepartureRow> Departures
    {
        get => _departures;
        private set => Set(ref _departures, value);
    }

    public DepartureRow? CurrentDeparture
    {
        get => _currentDeparture;
        set => Set(ref _currentDeparture, value);
    }

    public static string SourcesHeading => UiText.Get("Travel.Sources", "Sources");

    public string StopsHeading
    {
        get => _stopsHeading;
        private set => Set(ref _stopsHeading, value);
    }

    public string DeparturesHeading
    {
        get => _departuresHeading;
        private set => Set(ref _departuresHeading, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public static string Hints => TravelFormatting.KeyHints;

    public Task RequestTask => _request.Task;

    /// <summary>The dialog opened: lists the catalogs, and imports the ones not imported yet.</summary>
    public void Open()
    {
        RefreshFeeds();
        if (travel.Feeds.Count == 0)
        {
            Status = UiText.Get("Travel.NoFeeds", "No timetable is configured. Add one in the Travel.Feeds setting.");
            return;
        }
        travel.StartAutoLoad();
        if (!ShowImportStatus() && !travel.Feeds.Any(travel.IsImported))
        {
            Status = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoTimetable", "No timetable is imported yet. Press F8 to download {0}."), travel.Feeds[0].Name);
        }
    }

    /// <summary>F6 (a place) or F7 (a stop name): empties the search, ready for the text.</summary>
    public void BeginSearch(bool stopName)
    {
        _searchesStops = stopName;
        Query = string.Empty;
        Status = ModeHint();
    }

    /// <summary>Enter in the search box: the search the last F-key chose.</summary>
    public void Search()
    {
        var text = _query.Trim();
        if (text.Length == 0)
        {
            Status = ModeHint();
            return;
        }
        if (_searchesStops)
        {
            Lookup(
                string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.SearchingStop", "Looking for stops named \"{0}\"…"), text),
                async token => StopsOutcome(
                    await travel.FindStopsAsync(text, StopLimit, token),
                    string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopsNamed", "Stops named \"{0}\""), text),
                    string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoStopNamed", "No stop matches \"{0}\"."), text)));
            return;
        }
        // A stop named so comes first; only then is the text geocoded, so a stop name never lands on a town of that name abroad.
        Lookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Searching", "Looking up {0}…"), text),
            async token =>
            {
                var named = await travel.FindStopsAsync(text, StopLimit, token);
                if (named.Count > 0)
                {
                    return StopsOutcome(named, string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopsNamed", "Stops named \"{0}\""), text), string.Empty);
                }
                var hits = await forecasts.SearchAsync(text, token);
                if (hits.Count == 0)
                {
                    return new Outcome(Text: string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoPlace", "No place matches \"{0}\"."), text));
                }
                var first = hits[0];
                return StopsOutcome(
                    await travel.NearbyStopsAsync(first.Latitude, first.Longitude, StopLimit, token),
                    string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NearPlace", "Stops near {0}"), first.Name),
                    string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NothingNear", "No stop found near {0}."), first.Name));
            });
    }

    /// <summary>F5: the stops near the home place, when one is set.</summary>
    public void NearHome()
    {
        if (forecasts.Home is not { } home)
        {
            Status = UiText.Get("Travel.NoHome", "No home place is set. Save a place in Weather and press h on it to make it home.");
            return;
        }
        Lookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.SearchingNear", "Looking for stops near {0}…"), home.Name),
            async token => StopsOutcome(
                await travel.NearbyStopsAsync(home.Latitude, home.Longitude, StopLimit, token),
                string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NearPlace", "Stops near {0}"), home.Name),
                UiText.Get("Travel.NothingNearHome", "No stop found near the home place.")));
    }

    /// <summary>Enter on a stop: its next departures, read at the moment of the request.</summary>
    public void ShowDepartures()
    {
        if (_currentStop?.Stop is not { } stop)
        {
            return;
        }
        var now = time.GetUtcNow();
        Lookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Reading", "Reading the departures from {0}…"), stop.Name),
            async token => new Outcome(Departures: await travel.DeparturesAsync(stop, now, DepartureLimit, token), Stop: stop));
    }

    /// <summary>F8: imports every configured timetable again, in the background.</summary>
    public void Update()
    {
        var feeds = travel.Feeds;
        if (feeds.Count == 0)
        {
            Status = UiText.Get("Travel.NoFeeds", "No timetable is configured. Add one in the Travel.Feeds setting.");
            return;
        }
        if (!travel.StartImport(feeds))
        {
            Status = UiText.Get("Travel.ImportBusy", "A timetable is already being imported.");
            return;
        }
        ShowImportStatus();
    }

    /// <summary>True while a request runs: the dialog's spinner turns.</summary>
    public bool IsBusy => _request.IsBusy;

    /// <summary>The dialog's idle pass: the newest lookup's outcome, and the import's progress.</summary>
    public void OnIdle()
    {
        if (_request.TryTake(out var outcome))
        {
            Apply(outcome);
        }
        ShowImportStatus();
    }

    /// <summary>On close: cancels the lookup running. An import goes on: it belongs to the service.</summary>
    public void Close() => _request.Cancel();

    private string ModeHint() => _searchesStops
        ? UiText.Get("Travel.TypeStop", "Type a stop name and press Enter.")
        : UiText.Get("Travel.TypePlace", "Type a place and press Enter.");

    private static Outcome StopsOutcome(IReadOnlyList<TravelStop> stops, string title, string none) =>
        new(Stops: stops, Title: title, Text: stops.Count == 0 ? none : null);

    private void Lookup(string status, Func<CancellationToken, Task<Outcome>> lookup)
    {
        Status = status;
        _request.Start(
            lookup,
            exception => new Outcome(Text: string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Failed", "The lookup failed: {0}"), exception.Message)),
            () => new Outcome(Text: UiText.Get("Msg.Cancelled", "Cancelled.")));
    }

    private void Apply(Outcome outcome)
    {
        if (outcome.Stops is { } stops)
        {
            Stops = [.. stops.Select(stop => new StopRow(stop))];
            CurrentStop = Stops.FirstOrDefault();
            StopsHeading = outcome.Title ?? UiText.Get("Travel.Stops", "Stops");
            Departures = [];
            DeparturesHeading = UiText.Get("Travel.Departures", "Departures");
            Status = outcome.Text ?? string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopCount", "{0} stops."), stops.Count);
        }
        else if (outcome.Departures is { } departures && outcome.Stop is { } stop)
        {
            var now = time.GetUtcNow();
            Departures = [.. departures.Select(departure => new DepartureRow(departure, TravelFormatting.DepartureText(departure, now)))];
            CurrentDeparture = Departures.FirstOrDefault();
            DeparturesHeading = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.DeparturesFrom", "Departures from {0}"), stop.Name);
            Status = departures.Count == 0
                ? string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoDepartures", "No departure from {0} in the next day."), stop.Name)
                : string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.DepartureCount", "{0} departures from {1}."), departures.Count, stop.Name);
        }
        else
        {
            RefreshFeeds();
            Status = outcome.Text ?? string.Empty;
        }
    }

    private void RefreshFeeds() => Feeds = [.. travel.Feeds.Select(feed => new FeedRow(feed, travel.IsImported(feed)))];

    /// <summary>Shows the import's progress when its text has changed; false when no import has started in this session.</summary>
    private bool ShowImportStatus()
    {
        var status = travel.ImportStatus;
        if (status is null)
        {
            return false;
        }
        if (ReferenceEquals(status, _shownImport))
        {
            return true;
        }
        _shownImport = status;
        var (text, _) = TravelFormatting.ImportStatusText(status);
        if (text != _shownImportText)
        {
            _shownImportText = text;
            RefreshFeeds();
            Status = text;
        }
        return true;
    }
}
