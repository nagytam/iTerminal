using iConsole.Localization;
using iTerminal.Presentation.Widgets.Model.Map;
using iTerminal.Presentation.Widgets.Services.Map;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>What the map page shows below its header.</summary>
public enum MapMode
{
    Browse,
    Search,
    List,
    Help,
}

/// <summary>A saved place or a search result, by its name and its coordinates.</summary>
public sealed record PlaceEntry(MapPlace Place)
{
    public override string ToString() => Place.Name + "   " + MapProjection.FormatCoordinates(Place.Latitude, Place.Longitude);
}

/// <summary>
/// The map page: OpenStreetMap drawn as text through <see cref="MapModel"/>, which loads the tiles in the background, and around it the
/// header (online or offline, the centre, the zoom), the status line (a message, the scale and the tiles still loading), the search, the
/// list of saved places or search results, and the help. Searches run through a <see cref="LatestRequest{TOutcome}"/>; the tiles land in
/// <see cref="MapModel"/>, whose version the idle pass watches.
/// </summary>
public sealed class MapPageModel : ObservableModel, IDisposable
{
    private const string Attribution = "© OpenStreetMap contributors";

    private readonly IMapSearchService _search;
    private readonly LatestRequest<Action> _request = new();
    private MapMode _mode = MapMode.Browse;
    private string _query = string.Empty;
    private string _status = string.Empty;
    private string _header = string.Empty;
    private string _footer = string.Empty;
    private bool _listsResults;
    private IReadOnlyList<PlaceEntry> _places = [];
    private PlaceEntry? _currentPlace;
    private MapPlace? _lastResult;
    private bool _confirmingRemove;
    private MapFrame? _frame;
    private (double, double, int, int, int, int, int, int) _frameKey;
    private int _shownVersion = -1;

    public MapPageModel(IMapTileService tiles, MapStore store, IMapSearchService search)
    {
        Map = new MapModel(tiles, store);
        _search = search;
        Refresh();
    }

    /// <summary>The map itself: its centre, zoom, tiles and saved places.</summary>
    public MapModel Map { get; }

    public MapMode Mode
    {
        get => _mode;
        private set
        {
            if (Set(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsBrowsing));
                OnPropertyChanged(nameof(IsSearching));
                OnPropertyChanged(nameof(IsNotSearching));
                OnPropertyChanged(nameof(IsListing));
                OnPropertyChanged(nameof(IsHelping));
                Refresh();
            }
        }
    }

    public bool IsBrowsing => _mode == MapMode.Browse;

    public bool IsSearching => _mode == MapMode.Search;

    public bool IsNotSearching => _mode != MapMode.Search;

    public bool IsListing => _mode == MapMode.List;

    public bool IsHelping => _mode == MapMode.Help;

    public bool IsConfirming => _confirmingRemove;

    /// <summary>The text of the search, a name or coordinates.</summary>
    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public string Header
    {
        get => _header;
        private set => Set(ref _header, value);
    }

    /// <summary>The bottom line: a message, or the keys; while browsing, the scale and the tiles still loading on the right.</summary>
    public string Footer
    {
        get => _footer;
        private set => Set(ref _footer, value);
    }

    public string Title => Map.Online ? UiText.Get("Dialog.Map", "Map") : UiText.Get("Map.TitleOffline", "Map (offline)");

    public IReadOnlyList<PlaceEntry> Places
    {
        get => _places;
        private set => Set(ref _places, value);
    }

    public PlaceEntry? CurrentPlace
    {
        get => _currentPlace;
        set => Set(ref _currentPlace, value);
    }

    public string ListHeading => (_listsResults ? UiText.Get("Map.SearchResults", "Search results") : UiText.Get("Map.SavedPlaces", "Saved places"))
        + $" ({_places.Count})   "
        + (_listsResults ? UiText.Get("Map.ResultsHint", "Enter:go   Esc:back") : UiText.Get("Map.PlacesHint", "Enter:go   Del:remove   Esc:back"));

    public static string HelpText => string.Join('\n',
        UiText.Get("Map.Help.0", "Map — OpenStreetMap as ASCII art"),
        "",
        UiText.Get("Map.Help.2", "Moving"),
        UiText.Get("Map.Help.3", "  Arrows               Pan a little       Shift+Arrows   Pan half a screen"),
        UiText.Get("Map.Help.4", "  Click                Centre the map on that spot"),
        UiText.Get("Map.Help.5", "  Home                 Back to the home place (Budapest)"),
        "",
        UiText.Get("Map.Help.7", "Zoom"),
        UiText.Get("Map.Help.8", "  +  =  PgUp           Zoom in            -  PgDn        Zoom out"),
        UiText.Get("Map.Help.9", "  Mouse wheel          Zoom in or out at the pointer"),
        "",
        UiText.Get("Map.Help.11", "Finding places"),
        UiText.Get("Map.Help.12", "  /  F6  G             Search a name (needs the network) or type coordinates: 47.5, 19.04"),
        UiText.Get("Map.Help.13", "  M                    Save the centre as a place        B  F2   Saved places (Del removes one)"),
        "",
        UiText.Get("Map.Help.15", "Online and offline"),
        UiText.Get("Map.Help.16", "  O                    Switch online / offline. Offline never opens a connection."),
        UiText.Get("Map.Help.17", "  D                    Save the tiles of this view (and two zoom levels in) for offline use"),
        UiText.Get("Map.Help.18", "  R  F5                Ask again for tiles that failed"),
        "",
        UiText.Get("Map.Help.20", "Legend"),
        UiText.Get("Map.Help.21", "  ~ water    \" green space    . : - = + * # % @  more drawn there (roads, buildings, labels)"),
        UiText.Get("Map.Help.22", "  X the centre    P a saved place    / a tile that is not available    . a tile still loading"),
        "",
        UiText.Get("Map.Help.24", "Offline data"),
        UiText.Get("Map.Help.25", "  Visited tiles are saved as tiles/z/x/y.png in the map folder, and any raster .mbtiles file put there"),
        UiText.Get("Map.Help.26", "  is read too. The folder is shown in the status line after pressing D."),
        "",
        UiText.Get("Map.Help.28", "Press any key to go back."));

    /// <summary>The map's width and height in cells, as the canvas last drew it: the pans and the offline save count in these.</summary>
    public int Columns { get; private set; } = 1;

    public int Rows { get; private set; } = 1;

    /// <summary>The width the header and the footer are fitted to.</summary>
    public int Width { get; set; } = 78;

    /// <summary>
    /// The frame for a canvas this big, built again only when the view, the tiles or the saved places changed: called from the canvas's
    /// draw, it does no I/O (tiles still loading are drawn as such).
    /// </summary>
    public MapFrame FrameFor(int columns, int rows)
    {
        Columns = Math.Max(1, columns);
        Rows = Math.Max(1, rows);
        var key = (Map.Latitude, Map.Longitude, Map.Zoom, columns, rows, Map.Version, Map.Online ? 1 : 0, Map.Store.Places.Count);
        if (_frame is null || key != _frameKey)
        {
            _frameKey = key;
            _frame = Map.BuildFrame(columns, rows, Map.Store.Places);
        }
        return _frame;
    }

    public void Pan(double columns, double rows) => Do(() => Map.Pan(columns, rows));

    /// <summary>An eighth of the view, or half of it with Shift.</summary>
    public double Step(bool horizontal, bool half)
    {
        var cells = horizontal ? Columns : Rows;
        return half ? cells / 2.0 : Math.Max(1, cells / 8);
    }

    public void Zoom(int delta) => Do(() => Map.ZoomBy(delta));

    public void ZoomAround(int delta, int column, int row) => Do(() => Map.ZoomAround(delta, column, row, Columns, Rows));

    public void CenterOnCell(int column, int row)
    {
        var (latitude, longitude) = Map.CellToCoordinate(column, row, Columns, Rows);
        Do(() => Map.CenterOn(latitude, longitude));
    }

    public void Home() => Do(() => Map.CenterOn(MapStore.Home.Latitude, MapStore.Home.Longitude, MapStore.HomeZoom));

    public void Retry() => Do(Map.Retry);

    public void ToggleOnline() => Do(() =>
    {
        Map.SetOnline(!Map.Online);
        _status = Map.Message;
        OnPropertyChanged(nameof(Title));
    });

    public void SaveForOffline() => Do(() =>
    {
        Map.StartSavingForOffline(Columns, Rows);
        _status = Map.Message;
    });

    /// <summary>M: saves the centre, by the name of the place last gone to when the map is still there.</summary>
    public void SaveCenter() => Do(() =>
    {
        var name = _lastResult is { } last
                   && Math.Abs(last.Latitude - Map.Latitude) < 1e-6 && Math.Abs(last.Longitude - Map.Longitude) < 1e-6
            ? last.Name
            : MapProjection.FormatCoordinates(Map.Latitude, Map.Longitude);
        Map.Store.AddPlace(new MapPlace(name, Map.Latitude, Map.Longitude));
        _status = string.Format(UiText.Get("Map.Saved", "Saved: {0}"), name);
    });

    public void ShowHelp() => Mode = MapMode.Help;

    public void Back() => Mode = MapMode.Browse;

    /// <summary>Esc while browsing: clears a message first; false when there was none, so the dialog closes.</summary>
    public bool ClearStatus()
    {
        if (_status.Length == 0)
        {
            return false;
        }
        _status = string.Empty;
        Refresh();
        return true;
    }

    public void BeginSearch()
    {
        Query = string.Empty;
        _status = string.Empty;
        Mode = MapMode.Search;
    }

    /// <summary>Enter in the search: coordinates are read at once, a name is looked up, which needs the network.</summary>
    public void Search()
    {
        var query = _query.Trim();
        Mode = MapMode.Browse;
        if (query.Length == 0)
        {
            return;
        }
        if (!MapProjection.TryParseCoordinates(query, out _, out _) && !Map.Online)
        {
            Say(UiText.Get("Map.NeedsNetwork", "Searching for a name needs the network. Press O to go online, or type coordinates."));
            return;
        }
        Say(string.Format(UiText.Get("Map.Searching", "Searching for “{0}”…"), query));
        _request.Start(
            async token =>
            {
                var places = await _search.SearchAsync(query, token);
                return () => ShowResults(query, places);
            },
            exception => () => Say(exception.Message),
            () => () => { });
    }

    /// <summary>B or F2: the saved places.</summary>
    public void OpenPlaces()
    {
        var places = Map.Store.Places;
        if (places.Count == 0)
        {
            Say(UiText.Get("Map.NoPlaces", "No saved places yet. Press M to save the centre of the map."));
            return;
        }
        ShowList([.. places], results: false);
    }

    /// <summary>Enter on a place: the map goes there.</summary>
    public void GoToCurrent()
    {
        if (_currentPlace?.Place is { } place)
        {
            Mode = MapMode.Browse;
            GoTo(place);
        }
    }

    /// <summary>Delete on a saved place: asks first, on the status line.</summary>
    public void AskRemove()
    {
        if (_listsResults || _currentPlace is null)
        {
            return;
        }
        _confirmingRemove = true;
        Say(string.Format(UiText.Get("Map.RemovePlace", "Remove the saved place \"{0}\"? (y/n)"), _currentPlace.Place.Name));
    }

    /// <summary>The answer: y removes the place; any other key keeps it.</summary>
    public void Answer(bool yes)
    {
        _confirmingRemove = false;
        _status = string.Empty;
        if (yes && _currentPlace?.Place is { } place)
        {
            Map.Store.RemovePlace(place);
            var left = Map.Store.Places;
            if (left.Count == 0)
            {
                Places = [];
                Mode = MapMode.Browse;
            }
            else
            {
                ShowList([.. left], results: false);
            }
        }
        Refresh();
    }

    /// <summary>The idle pass: a search that landed, and the header and footer when the map moved or its tiles changed.</summary>
    public void OnIdle()
    {
        if (_request.TryTake(out var apply))
        {
            apply();
        }
        Refresh();
    }

    /// <summary>True once after the tiles changed, so the canvas draws again.</summary>
    public bool TakeTilesChanged()
    {
        var version = Map.Version;
        if (version == _shownVersion)
        {
            return false;
        }
        _shownVersion = version;
        return true;
    }

    public void Dispose() => Map.Dispose();

    private void ShowResults(string query, IReadOnlyList<MapPlace> places)
    {
        _status = string.Empty;
        if (places.Count == 0)
        {
            Say(string.Format(UiText.Get("Map.NothingFound", "Nothing found for “{0}”."), query));
            return;
        }
        if (places.Count == 1)
        {
            GoTo(places[0]);
            return;
        }
        ShowList(places, results: true);
    }

    private void ShowList(IReadOnlyList<MapPlace> places, bool results)
    {
        _listsResults = results;
        _confirmingRemove = false;
        Places = [.. places.Select(place => new PlaceEntry(place))];
        CurrentPlace = Places.FirstOrDefault();
        OnPropertyChanged(nameof(ListHeading));
        Mode = MapMode.List;
    }

    private void GoTo(MapPlace place)
    {
        _lastResult = place;
        Map.CenterOn(place.Latitude, place.Longitude, Math.Max(Map.Zoom, 14));
        Say(place.Name);
    }

    private void Say(string status)
    {
        _status = status;
        Refresh();
    }

    private void Do(Action action)
    {
        action();
        Refresh();
    }

    private void Refresh()
    {
        var left = string.Format(UiText.Get("Map.Header", " {0}  {1}  zoom {2}/{3}"),
            Map.Online ? UiText.Get("Map.Online", "ONLINE") : UiText.Get("Map.Offline", "OFFLINE"),
            MapProjection.FormatCoordinates(Map.Latitude, Map.Longitude), Map.Zoom, MapProjection.MaxZoom);
        var right = Width >= left.Length + Attribution.Length + 3 ? Attribution + " " : string.Empty;
        Header = left.PadRight(Math.Max(0, Width - right.Length)) + right;

        string text;
        if (_mode == MapMode.Help)
        {
            text = " " + UiText.Get("Map.HelpKeys", "Up/Down:scroll   any other key:back");
        }
        else if (_status.Length > 0)
        {
            text = " " + _status;
        }
        else if (Map.Message is { Length: > 0 } message)
        {
            text = " " + message;
        }
        else
        {
            text = UiText.Get("Map.Footer", " F1:help  Arrows:pan  +/-:zoom  /:search  M:save place  B:places  O:online/offline  D:save offline  Esc:close");
        }
        var scale = _mode == MapMode.Browse ? " " + Scale() + " " + LoadingNote() : string.Empty;
        var room = Math.Max(1, Width - scale.Length);
        text = text.Length > room ? text[..Math.Max(0, room - 1)] + "…" : text;
        Footer = text.PadRight(room) + scale;
    }

    private string LoadingNote()
    {
        if (_frame is not { } frame)
        {
            return string.Empty;
        }
        if (frame.Loading > 0)
        {
            return string.Format(UiText.Get("Map.Loading", "[{0} loading]"), frame.Loading);
        }
        return frame.Unavailable > 0 ? string.Format(UiText.Get("Map.Missing", "[{0} missing]"), frame.Unavailable) : string.Empty;
    }

    /// <summary>A scale bar for the zoom: "|----| 2 km", as long as a round distance fits in 20 characters.</summary>
    private string Scale()
    {
        var metersPerCell = MapProjection.MetersPerPixel(Map.Latitude, Map.Zoom) * MapAsciiRenderer.CellWidth;
        if (metersPerCell <= 0)
        {
            return string.Empty;
        }
        var distance = MapProjection.NiceDistance(metersPerCell * 20);
        var cells = Math.Max(2, (int)Math.Round(distance / metersPerCell));
        return "|" + new string('-', cells - 2) + "| " + MapProjection.FormatDistance(distance);
    }
}
