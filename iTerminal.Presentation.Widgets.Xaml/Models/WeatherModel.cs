using iConsole.Localization;
using iTerminal.Presentation.Widgets.Services.Weather;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A saved place in the list: its title, and a house when it is the home place.</summary>
public sealed record PlaceRow(SavedPlace Place, bool IsHome)
{
    public override string ToString() => WeatherFormatting.PlaceTitle(Place) + (IsHome ? " ⌂" : string.Empty);
}

/// <summary>A place the search found.</summary>
public sealed record HitRow(PlaceHit Hit)
{
    public override string ToString() => WeatherFormatting.PlaceTitle(Hit.Name, Hit.Region, Hit.Country);
}

/// <summary>
/// The weather widget: the saved places, a search for new ones, and the forecast of the place under the cursor, hourly or daily. It runs
/// on the widget's <see cref="IForecastService"/>. The forecast and the search run on background tasks and
/// park their outcome; <see cref="OnIdle"/>, called from the dialog's idle pass, applies it on the UI thread. Only the newest search may
/// land. The forecast's text is drawn for the size the dialog gives <see cref="ForecastSize"/>, with the chart and table.
/// </summary>
public sealed class WeatherModel : ObservableModel
{
    private readonly IForecastService _forecasts;
    private readonly TimeProvider _time;
    private readonly Lock _parkLock = new();
    private string? _parkedMessage;
    private (string Query, IReadOnlyList<PlaceHit> Hits)? _parkedHits;
    private int _searchGeneration;
    private volatile bool _placesChanged;
    private volatile bool _forecastBusy;
    private volatile bool _refreshAgain;
    private volatile bool _searchBusy;
    private string? _selectKey;

    private bool _searching;
    private bool _daily;
    private string _message = string.Empty;
    private string _query = string.Empty;
    private IReadOnlyList<PlaceRow> _places = [];
    private IReadOnlyList<HitRow> _hits = [];
    private PlaceRow? _currentPlace;
    private HitRow? _currentHit;
    private (int Width, int Height) _forecastSize = (40, 10);

    public WeatherModel(IForecastService forecasts, TimeProvider? time = null)
    {
        _forecasts = forecasts;
        _time = time ?? TimeProvider.System;
        _forecasts.Changed += OnChanged;
        RebuildPlaces();
        if (_forecasts.Places.Count == 0)
        {
            BeginSearch();
        }
    }

    /// <summary>Raised when a search's hits have landed, so the dialog can give them the keyboard.</summary>
    public event EventHandler? HitsArrived;

    /// <summary>True while the saved places are shown; false while the search is.</summary>
    public bool IsBrowsing => !_searching;

    /// <summary>True while the search (the query box and the places found) is shown.</summary>
    public bool IsSearching => _searching;

    public IReadOnlyList<PlaceRow> Places
    {
        get => _places;
        private set => Set(ref _places, value);
    }

    /// <summary>The place under the cursor: its forecast is shown, and fetched when it is missing or old.</summary>
    public PlaceRow? CurrentPlace
    {
        get => _currentPlace;
        set
        {
            if (Set(ref _currentPlace, value))
            {
                OnPropertyChanged(nameof(Header));
                OnPropertyChanged(nameof(Forecast));
            }
        }
    }

    public IReadOnlyList<HitRow> Hits
    {
        get => _hits;
        private set => Set(ref _hits, value);
    }

    public HitRow? CurrentHit
    {
        get => _currentHit;
        set => Set(ref _currentHit, value);
    }

    /// <summary>The name to search for, as typed.</summary>
    public string Query
    {
        get => _query;
        set => Set(ref _query, value ?? string.Empty);
    }

    public string LeftHeading => _searching ? UiText.Get("Weather.Found.Heading", "Found") : UiText.Get("Weather.Places", "Places");

    public string ViewHeading => _daily ? UiText.Get("Weather.NextDays", "Next 7 days") : UiText.Get("Weather.NextHours", "Next 24 hours");

    public string Status
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public string Hints => _searching
        ? UiText.Get("Hints.WeatherSearchXaml", "Enter:search/save  Tab:query/found  Esc:back")
        : WeatherFormatting.KeyHints;

    /// <summary>True while a search or a forecast download runs.</summary>
    public bool IsBusy => _searchBusy || _forecastBusy;

    /// <summary>The place, the house when it is the home place, and how old its forecast is.</summary>
    public string Header
    {
        get
        {
            if (_currentPlace?.Place is not { } place)
            {
                return string.Empty;
            }
            var forecast = _forecasts.GetForecast(place);
            var updated = string.Empty;
            if (forecast is not null)
            {
                var stale = _time.GetUtcNow() - forecast.FetchedAt > ForecastService.MaxAge;
                updated = " · " + (stale
                    ? string.Format(UiText.Get("Weather.Updated.Old", "old, updated {0:g}"), forecast.FetchedAt.LocalDateTime)
                    : string.Format(UiText.Get("Weather.Updated.At", "updated {0:HH:mm}"), forecast.FetchedAt.LocalDateTime));
            }
            var home = place.Key == _forecasts.Home?.Key ? " ⌂" : string.Empty;
            return WeatherFormatting.PlaceTitle(place) + home + updated;
        }
    }

    /// <summary>The forecast pane: the current conditions, a blank, then the hourly chart or the daily table, one row per line.</summary>
    public string Forecast
    {
        get
        {
            if (_currentPlace?.Place is not { } place)
            {
                return string.Empty;
            }
            var forecast = _forecasts.GetForecast(place);
            if (forecast is null)
            {
                return _forecastBusy ? UiText.Get("Weather.Fetching", "Fetching the forecast…") : UiText.Get("Weather.NoForecast", "No forecast yet — F5 fetches it.");
            }
            var (width, height) = _forecastSize;
            var rows = Math.Max(0, height - 2);
            var view = _daily ? WeatherFormatting.DailyLines(forecast.Daily, width, rows) : WeatherFormatting.HourlyLines(forecast.Hourly, width, rows);
            return string.Join('\n', new[] { WeatherFormatting.CurrentLine(forecast), string.Empty }.Concat(view));
        }
    }

    /// <summary>The size of the forecast pane, which the chart and the table are drawn for. Set by the dialog on layout.</summary>
    public (int Width, int Height) ForecastSize
    {
        get => _forecastSize;
        set
        {
            if (_forecastSize != value)
            {
                _forecastSize = value;
                OnPropertyChanged(nameof(Forecast));
            }
        }
    }

    /// <summary>A: shows the search, empty.</summary>
    public void BeginSearch()
    {
        lock (_parkLock)
        {
            _searchGeneration++;
            _parkedHits = null;
            _parkedMessage = null;
            _searchBusy = false;
        }
        Query = string.Empty;
        Hits = [];
        Status = string.Empty;
        SetSearching(true);
    }

    /// <summary>Esc in the search: back to the places. False when there is no saved place, so the dialog closes instead.</summary>
    public bool LeaveSearch()
    {
        if (!_searching || _forecasts.Places.Count == 0)
        {
            return false;
        }
        SetSearching(false);
        return true;
    }

    /// <summary>Enter in the query box: searches on a background task; only the newest search may land.</summary>
    public void SubmitSearch()
    {
        var query = _query.Trim();
        if (query.Length == 0)
        {
            return;
        }
        int generation;
        lock (_parkLock)
        {
            generation = ++_searchGeneration;
            _parkedHits = null;
            _parkedMessage = null;
            _searchBusy = true;
        }
        Status = UiText.Get("Msg.Searching", "Searching…");
        _ = Task.Run(async () =>
        {
            try
            {
                var hits = await _forecasts.SearchAsync(query);
                lock (_parkLock)
                {
                    if (generation == _searchGeneration)
                    {
                        _parkedHits = (query, hits);
                        _searchBusy = false;
                    }
                }
            }
            catch (Exception exception)
            {
                lock (_parkLock)
                {
                    if (generation == _searchGeneration)
                    {
                        _parkedMessage = string.Format(UiText.Get("Msg.SearchFailed", "Error: search failed — {0}"), exception.Message);
                        _searchBusy = false;
                    }
                }
            }
        });
    }

    /// <summary>Enter on a place found: saves it and goes back to the places, with the cursor on it.</summary>
    public void SaveCurrentHit()
    {
        if (_currentHit?.Hit is not { } hit)
        {
            return;
        }
        var place = SavedPlace.From(hit);
        var added = _forecasts.AddPlace(place);
        if (added)
        {
            _selectKey = place.Key;
        }
        Status = added
            ? string.Format(UiText.Get("Weather.Saved", "Saved {0}"), place.Name)
            : string.Format(UiText.Get("Weather.AlreadySaved", "{0} is already saved"), place.Name);
        SetSearching(false);
        RebuildPlaces();
    }

    /// <summary>The question D and Delete ask before removing the place under the cursor; null when there is no place.</summary>
    public string? RemoveQuestion() =>
        _currentPlace?.Place is { } place ? string.Format(UiText.Get("Weather.ConfirmRemoveXaml", "Remove {0}?"), place.Name) : null;

    /// <summary>Removes the place under the cursor, after the user said yes.</summary>
    public void RemoveCurrent()
    {
        if (_currentPlace?.Place is not { } place)
        {
            return;
        }
        var removed = _forecasts.RemovePlace(place);
        Status = removed
            ? string.Format(UiText.Get("Weather.Removed", "Removed {0}"), place.Name)
            : string.Format(UiText.Get("Weather.NotSaved", "{0} is not saved"), place.Name);
        _placesChanged = true;
    }

    /// <summary>H: the place under the cursor becomes the home place.</summary>
    public void SetHomeFromCurrent()
    {
        if (_currentPlace?.Place is not { } place)
        {
            return;
        }
        _forecasts.SetHome(place);
        Status = string.Format(UiText.Get("Weather.HomeSet", "{0} is the home place"), place.Name);
        _placesChanged = true;
    }

    /// <summary>V: hourly or daily.</summary>
    public void ToggleView()
    {
        _daily = !_daily;
        OnPropertyChanged(nameof(ViewHeading));
        OnPropertyChanged(nameof(Forecast));
    }

    /// <summary>F5: fetches the forecast of the place under the cursor again; during a download, once it has landed.</summary>
    public void RefreshCurrent()
    {
        if (_forecastBusy)
        {
            _refreshAgain = true;
            return;
        }
        if (_currentPlace?.Place is not { } place)
        {
            return;
        }
        _refreshAgain = false;
        _forecastBusy = true;
        OnPropertyChanged(nameof(Forecast));
        _ = Task.Run(async () =>
        {
            try
            {
                await _forecasts.RefreshAsync(place);
                Park(null);
            }
            catch (Exception exception)
            {
                Park(string.Format(UiText.Get("Weather.Offline", "Could not reach the forecast service ({0}). Showing the last forecast kept."), exception.Message));
            }
            finally
            {
                _forecastBusy = false;
            }
        });
    }

    /// <summary>
    /// The dialog's idle pass: applies what the background work parked, rebuilds the list when the places moved, and asks for the
    /// forecast of the place under the cursor when it is missing or old.
    /// </summary>
    public void OnIdle()
    {
        string? message;
        (string Query, IReadOnlyList<PlaceHit> Hits)? hits;
        lock (_parkLock)
        {
            message = _parkedMessage;
            hits = _parkedHits;
            _parkedMessage = null;
            _parkedHits = null;
        }
        if (hits is { } found)
        {
            Hits = [.. found.Hits.Select(hit => new HitRow(hit))];
            CurrentHit = Hits.FirstOrDefault();
            Status = found.Hits.Count == 0
                ? string.Format(UiText.Get("Weather.NothingFound", "No place found for \"{0}\"."), found.Query)
                : string.Format(UiText.Get("Weather.FoundXaml", "{0} found — Enter saves the chosen one"), found.Hits.Count);
            if (found.Hits.Count > 0)
            {
                HitsArrived?.Invoke(this, EventArgs.Empty);
            }
        }
        if (message is not null)
        {
            Status = message;
        }
        if (_placesChanged)
        {
            _placesChanged = false;
            RebuildPlaces();
        }
        if (!_forecastBusy && _currentPlace?.Place is { } place && (_refreshAgain || _forecasts.NeedsRefresh(place)))
        {
            RefreshCurrent();
        }
    }

    /// <summary>On close: stops following the service.</summary>
    public void Detach() => _forecasts.Changed -= OnChanged;

    private void OnChanged(object? sender, EventArgs e) => _placesChanged = true;

    private void Park(string? message)
    {
        lock (_parkLock)
        {
            _parkedMessage = message ?? _parkedMessage ?? UiText.Get("Weather.Updated", "Forecast updated");
        }
    }

    private void SetSearching(bool searching)
    {
        _searching = searching;
        OnPropertyChanged(nameof(IsBrowsing));
        OnPropertyChanged(nameof(IsSearching));
        OnPropertyChanged(nameof(LeftHeading));
        OnPropertyChanged(nameof(Hints));
    }

    /// <summary>Re-reads the places; the cursor stays on its place, goes to a newly saved one, or else to the home place.</summary>
    private void RebuildPlaces()
    {
        var homeKey = _forecasts.Home?.Key;
        var keep = _selectKey ?? _currentPlace?.Place.Key;
        _selectKey = null;
        var rows = _forecasts.Places.Select(place => new PlaceRow(place, place.Key == homeKey)).ToList();
        var previous = _currentPlace is null ? -1 : _places.ToList().FindIndex(row => row.Place.Key == _currentPlace.Place.Key);
        Places = rows;
        var index = keep is null ? -1 : rows.FindIndex(row => row.Place.Key == keep);
        if (index < 0 && keep is not null && rows.Count > 0)
        {
            // The place under the cursor is gone: the cursor stays on its row, so repeated removals walk down the list.
            index = Math.Clamp(previous, 0, rows.Count - 1);
        }
        else if (index < 0 && homeKey is not null)
        {
            index = rows.FindIndex(row => row.Place.Key == homeKey);
        }
        // The list puts its cursor on the first row when its items change; the model then names the row to keep.
        _currentPlace = null;
        CurrentPlace = rows.Count == 0 ? null : rows[Math.Max(0, index)];
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(Forecast));
    }
}
