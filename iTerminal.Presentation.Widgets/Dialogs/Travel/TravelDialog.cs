using System.Globalization;
using iTerminal.Presentation.Widgets.Services.Travel;
using iTerminal.Presentation.Widgets.Services.Weather;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;
using iTerminal.Presentation.Controls;

namespace iTerminal.Presentation.Widgets.Dialogs.Travel;

/// <summary>
/// Tools > Timetables: the next departures from a stop, found three ways. F5 takes the stops near the home place (the one
/// Weather keeps); F6 searches a place and takes the stops near its first match; F7 searches a stop by name. Enter on the
/// query box finds stops by name first and falls back to the place search (F6) when no stop is named so. Enter on a stop
/// on the left shows its departures on the right. The first opening imports the configured timetables not yet imported, and
/// F8 downloads and imports all of them again; an import runs in the background, its progress on the status line, and closing
/// the dialog does not stop it. Above the panes, the Sources list shows every timetable catalog in effect, marked downloaded
/// or available.
///
/// <para>Nothing here waits on the disk or the network: each lookup runs on a background task and parks its outcome until
/// the next idle pass applies it. Only the newest request may land, and closing cancels the one in flight.</para>
/// </summary>
public class TravelDialog : SplitPaneDialog
{
    internal static string KeyHints => UiText.Get("Travel.Hints", "F5:home  F6:place  F7:stop  Enter:search/departures  F8:update  Esc:close");

    /// <summary>How many stops a lookup lists, and how many departures are shown.</summary>
    internal const int StopLimit = 40;
    internal const int DepartureLimit = 20;

    private enum SearchMode
    {
        Place,
        StopName,
    }

    private enum OutcomeKind
    {
        Stops,
        Departures,
        Message,
    }

    /// <summary>What a request found. <see cref="Title"/> heads the list it fills; <see cref="Text"/> is the status line.</summary>
    private sealed record Outcome(
        int Generation,
        OutcomeKind Kind,
        IReadOnlyList<TravelStop>? Stops = null,
        IReadOnlyList<Departure>? Departures = null,
        TravelStop? Stop = null,
        string? Title = null,
        string? Text = null,
        bool IsError = false);

    /// <summary>One line of the Sources list: a timetable catalog and whether it has been downloaded and imported.</summary>
    internal sealed record SourceRow(TravelFeed Feed, bool Downloaded);

    private sealed class StopListBox : ListBox<TravelStop>
    {
        public StopListBox(IListBoxModel<TravelStop> listModel, IThemeService themeService)
            : base(listModel, themeService)
        {
            ListModel.TransformItem = (stop, _) => new ListItem<TravelStop>(stop)
            {
                Value = " " + (stop.DistanceMeters is { } metres ? FormatDistance(metres) + "  " : string.Empty) + stop.Name,
                IsEnabled = true,
            };
        }
    }

    private sealed class DepartureListBox : ListBox<Departure>
    {
        public DepartureListBox(IListBoxModel<Departure> listModel, IThemeService themeService, TimeProvider time)
            : base(listModel, themeService)
        {
            ListModel.TransformItem = (departure, _) => new ListItem<Departure>(departure)
            {
                Value = " " + DepartureText(departure, time.GetUtcNow()),
                IsEnabled = true,
            };
        }
    }

    /// <summary>One departure line: the time, the line, the destination and how long to wait.</summary>
    internal static string DepartureText(Departure departure, DateTimeOffset now)
    {
        TimeSpan wait = departure.Instant - now;
        string when = wait.TotalMinutes < 1
            ? UiText.Get("Travel.Now", "now")
            : string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Minutes", "in {0} min"), (int)Math.Round(wait.TotalMinutes, MidpointRounding.AwayFromZero));
        return $"{departure.Time:HH:mm}  {departure.Line,-8} {departure.Headsign}  ({when})";
    }

    private readonly ITravelService _travel;
    private readonly IForecastService _forecasts;
    private readonly TimeProvider _time;
    private readonly TextBox _query;
    private readonly ConcurrentObservableCollection<SourceRow> _sourceItems = new();
    private readonly ListBox<SourceRow> _sources;
    private readonly ConcurrentObservableCollection<TravelStop> _stopItems = new();
    private readonly ConcurrentObservableCollection<Departure> _departureItems = new();
    private readonly StopListBox _stops;
    private readonly DepartureListBox _departures;

    private readonly Lock _landGate = new();
    private CancellationTokenSource? _cancellation;
    private Outcome? _pending;
    private int _generation;
    private SearchMode _mode = SearchMode.Place;
    private string _leftTitle = string.Empty;
    private string _rightTitle = string.Empty;
    private string _status = string.Empty;
    private bool _statusIsError;
    private TravelImportStatus? _shownImport;
    private string? _shownImportText;

    public TravelDialog(
        ITravelService travel,
        IForecastService forecasts,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService,
        TimeProvider? time = null)
        : base(nameof(TravelDialog), themeService)
    {
        _travel = travel;
        _forecasts = forecasts;
        _time = time ?? TimeProvider.System;
        Title = UiText.Get("Dialog.Travel", "Timetables");

        _query = new TextBox(beepService, dateTimeProviderService, themeService)
        {
            Label = UiText.Get("Travel.Search", "Search"),
            Placeholder = UiText.Get("Travel.SearchPlaceholder", "a place or a stop name, then Enter"),
        };
        _sources = new ListBox<SourceRow>(new ListBoxModel<SourceRow>(_sourceItems), themeService)
        {
            EmptyText = UiText.Get("Travel.NoFeeds", "No timetable is configured. Add one in the Travel.Feeds setting."),
        };
        _sources.ListModel.TransformItem = (row, _) => new ListItem<SourceRow>(row)
        {
            Value = " " + (row.Downloaded
                ? UiText.Get("Travel.Downloaded", "downloaded")
                : UiText.Get("Travel.Available", "available")).PadRight(12) + row.Feed.Name,
            IsEnabled = true,
        };
        _stops = new StopListBox(new ListBoxModel<TravelStop>(_stopItems), themeService)
        {
            EmptyText = UiText.Get("Travel.EmptyStops", " Press F5 for the stops near home, F6 to search a place or F7 to search a stop."),
        };
        _departures = new DepartureListBox(new ListBoxModel<Departure>(_departureItems), themeService, _time)
        {
            EmptyText = UiText.Get("Travel.EmptyDepartures", " Press Enter on a stop to see its departures."),
        };

        AddControl(_query);
        AddControl(_sources);
        AddControl(_stops);
        AddControl(_departures);
        RefreshSources();
    }

    /// <summary>Reloads the Sources list from the feeds in effect and which of them are imported.</summary>
    private void RefreshSources()
    {
        _sourceItems.ReplaceAll([.. _travel.Feeds.Select(feed => new SourceRow(feed, _travel.IsImported(feed)))]);
        _sources.UpdateModel();
    }

    #region Test seams

    internal TextBox QueryBox => _query;
    internal ListBox<SourceRow> Sources => _sources;
    internal ListBox<TravelStop> Stops => _stops;
    internal ListBox<Departure> Departures => _departures;
    internal string Status => _status;
    internal string LeftTitle => _leftTitle;
    internal string RightTitle => _rightTitle;

    /// <summary>The request the dialog last started; nothing awaits it in the dialog, so a test waits on it instead of polling.</summary>
    internal Task RequestTask { get; private set; } = Task.CompletedTask;

    /// <summary>Applies the pending outcome now; the idle pass does the same in the running app.</summary>
    internal void ApplyPendingForTest() => OnIdle();

    #endregion

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        if (_travel.Feeds.Count == 0)
        {
            SetStatus(UiText.Get("Travel.NoFeeds", "No timetable is configured. Add one in the Travel.Feeds setting."), isError: true);
            return;
        }

        // The first opening imports the timetables not yet imported. The run belongs to the service, so it goes on when the dialog closes.
        _travel.StartAutoLoad();
        if (!ShowImportStatus() && !_travel.Feeds.Any(_travel.IsImported))
        {
            SetStatus(string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoTimetable", "No timetable is imported yet. Press F8 to download {0}."), _travel.Feeds[0].Name), isError: false);
        }
    }

    public override void Close()
    {
        if (!BeginClose()) return;

        // Cancelled, not awaited: the lookup ends on its own, and a late outcome is dropped by its generation.
        _cancellation?.Cancel();
        NextGeneration();
        base.Close();
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            CenterInParent(Parent.ViewSize * 0.9);
        }

        int iw = (int)ViewSize.Width - 2;
        int ih = (int)ViewSize.Height - 2;
        if (iw > 0 && ih > 0)
        {
            _query.Position = new Position(1, 1);
            _query.ViewSize = new Size(Math.Max(12, iw - 2), 1);
            _query.ScrollableModel.ViewSize = _query.ViewSize;

            // The Sources list takes up to three rows under its header (row 3); the panes and their headers follow it.
            int sourceRows = Math.Clamp(_sourceItems.Count, 1, 3);
            _sources.Position = new Position(1, 4);
            _sources.ViewSize = new Size(Math.Max(1, iw), sourceRows);
            _sources.ScrollableModel.ViewSize = _sources.ViewSize;

            int paneTop = 5 + sourceRows;
            int paneHeight = Math.Max(1, ih - paneTop - 1);
            int leftWidth = Math.Clamp(iw / 2, Math.Min(20, iw), 60);
            int rightWidth = Math.Max(1, iw - leftWidth - 1);
            _stops.Position = new Position(1, paneTop);
            _stops.ViewSize = new Size(leftWidth, paneHeight);
            _departures.Position = new Position(1 + leftWidth + 1, paneTop);
            _departures.ViewSize = new Size(rightWidth, paneHeight);
        }

        base.OnInitializeLayout();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F5", UiText.Get("Travel.HintHome", "The stops near the home place"));
        yield return ("F6", UiText.Get("Travel.HintPlace", "Search a place, then the stops near it"));
        yield return ("F7", UiText.Get("Travel.HintStop", "Search a stop by name"));
        yield return ("Enter", UiText.Get("Travel.HintEnter", "Search, or show the departures of the stop under the cursor"));
        yield return ("F8", UiText.Get("Travel.HintUpdate", "Download and import the timetables"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    if (_query.IsFocused)
                    {
                        StartSearch();
                        return true;
                    }

                    if (_stops.IsFocused && SelectedStop() is { } stop)
                    {
                        StartDepartures(stop);
                        return true;
                    }

                    break;
                case ConsoleKey.F5:
                    StartNearbyHome();
                    return true;
                case ConsoleKey.F6:
                    BeginSearchMode(SearchMode.Place);
                    return true;
                case ConsoleKey.F7:
                    BeginSearchMode(SearchMode.StopName);
                    return true;
                case ConsoleKey.F8:
                    StartUpdate();
                    return true;
            }
        }

        bool handled = await base.HandleKeyEventAsync(keyEvent);
        StateHasChanged();
        return handled;
    }

    #region Actions

    private void BeginSearchMode(SearchMode mode)
    {
        _mode = mode;
        _query.Text = string.Empty;
        _query.SetFocus();
        SetStatus(ModeHint(mode), isError: false);
    }

    private static string ModeHint(SearchMode mode) => mode == SearchMode.Place
        ? UiText.Get("Travel.TypePlace", "Type a place and press Enter.")
        : UiText.Get("Travel.TypeStop", "Type a stop name and press Enter.");

    /// <summary>Enter on the query box: the search the last F-key chose.</summary>
    private void StartSearch()
    {
        string text = _query.Text.Trim();
        if (text.Length == 0)
        {
            SetStatus(ModeHint(_mode), isError: true);
            return;
        }

        if (_mode == SearchMode.StopName)
        {
            StartStopSearch(text);
        }
        else
        {
            StartPlaceSearch(text);
        }
    }

    /// <summary>F5: the stops near the home place, when one is set.</summary>
    internal void StartNearbyHome()
    {
        if (_forecasts.Home is not { } home)
        {
            SetStatus(UiText.Get("Travel.NoHome", "No home place is set. Save a place in Weather and press h on it to make it home."), isError: true);
            return;
        }

        string title = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NearPlace", "Stops near {0}"), home.Name);
        string none = UiText.Get("Travel.NothingNearHome", "No stop found near the home place.");
        RunLookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.SearchingNear", "Looking for stops near {0}…"), home.Name),
            async token => StopsOutcome(await _travel.NearbyStopsAsync(home.Latitude, home.Longitude, StopLimit, token), title, none));
    }

    /// <summary>
    /// Enter in Place mode: the stops whose name contains the text, when there are any; otherwise the stops near the first
    /// match of the text as a place. The place is geocoded only when no stop is named that way, so a stop name never lands
    /// on a town of the same name abroad.
    /// </summary>
    private void StartPlaceSearch(string place)
    {
        RunLookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Searching", "Looking up {0}…"), place),
            async token =>
            {
                IReadOnlyList<TravelStop> named = await _travel.FindStopsAsync(place, StopLimit, token);
                if (named.Count > 0)
                {
                    return StopsOutcome(named, string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopsNamed", "Stops named \"{0}\""), place), string.Empty);
                }

                IReadOnlyList<PlaceHit> hits = await _forecasts.SearchAsync(place, token);
                if (hits.Count == 0)
                {
                    return MessageOutcome(string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoPlace", "No place matches \"{0}\"."), place), isError: true);
                }

                PlaceHit first = hits[0];
                string title = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NearPlace", "Stops near {0}"), first.Name);
                string none = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NothingNear", "No stop found near {0}."), first.Name);
                return StopsOutcome(await _travel.NearbyStopsAsync(first.Latitude, first.Longitude, StopLimit, token), title, none);
            });
    }

    private void StartStopSearch(string name)
    {
        RunLookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.SearchingStop", "Looking for stops named \"{0}\"…"), name),
            async token => StopsOutcome(
                await _travel.FindStopsAsync(name, StopLimit, token),
                string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopsNamed", "Stops named \"{0}\""), name),
                string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoStopNamed", "No stop matches \"{0}\"."), name)));
    }

    /// <summary>Enter on a stop: its next departures, read at the moment of the request.</summary>
    internal void StartDepartures(TravelStop stop)
    {
        DateTimeOffset now = _time.GetUtcNow();
        RunLookup(
            string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Reading", "Reading the departures from {0}…"), stop.Name),
            async token =>
            {
                IReadOnlyList<Departure> departures = await _travel.DeparturesAsync(stop, now, DepartureLimit, token);
                return new Outcome(0, OutcomeKind.Departures, Departures: departures, Stop: stop, IsError: departures.Count == 0);
            });
    }

    /// <summary>F8: imports every configured timetable again, in the background; the status line shows the progress.</summary>
    internal void StartUpdate()
    {
        IReadOnlyList<TravelFeed> feeds = _travel.Feeds;
        if (feeds.Count == 0)
        {
            SetStatus(UiText.Get("Travel.NoFeeds", "No timetable is configured. Add one in the Travel.Feeds setting."), isError: true);
            return;
        }

        if (!_travel.StartImport(feeds))
        {
            SetStatus(UiText.Get("Travel.ImportBusy", "A timetable is already being imported."), isError: false);
            return;
        }

        ShowImportStatus();
    }

    private static Outcome StopsOutcome(IReadOnlyList<TravelStop> stops, string title, string noneText) =>
        new(0, OutcomeKind.Stops, Stops: stops, Title: title, Text: stops.Count == 0 ? noneText : null, IsError: stops.Count == 0);

    private static Outcome MessageOutcome(string text, bool isError = false) => new(0, OutcomeKind.Message, Text: text, IsError: isError);

    /// <summary>
    /// Runs a lookup on a background task and parks its outcome for the idle pass. The request replaces one still running:
    /// the old one is cancelled and its outcome dropped by the new generation.
    /// </summary>
    private void RunLookup(string status, Func<CancellationToken, Task<Outcome>> lookup)
    {
        int generation = BeginRequest(status);
        CancellationToken token = _cancellation!.Token;
        RequestTask = Task.Run(async () =>
        {
            try
            {
                Land(await lookup(token) with { Generation = generation });
            }
            catch (OperationCanceledException)
            {
                Land(MessageOutcome(UiText.Get("Msg.Cancelled", "Cancelled.")) with { Generation = generation });
            }
            catch (Exception exception)
            {
                Land(MessageOutcome(string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Failed", "The lookup failed: {0}"), exception.Message), isError: true) with { Generation = generation });
            }
        }, CancellationToken.None);
    }

    private int BeginRequest(string status)
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        SetStatus(status, isError: false);
        return NextGeneration();
    }

    private int NextGeneration()
    {
        lock (_landGate)
        {
            return ++_generation;
        }
    }

    private void Land(Outcome outcome)
    {
        // Only the newest request may park its outcome: a late "Cancelled." from the one it replaced must not overwrite the answer.
        lock (_landGate)
        {
            if (outcome.Generation == _generation)
            {
                _pending = outcome;
            }
        }
    }

    private TravelStop? SelectedStop()
    {
        IReadOnlyList<IListItem<TravelStop>> items = _stops.ListModel.ListItems;
        int index = (int)_stops.ScrollableModel.CursorPosition.Y;
        return index >= 0 && index < items.Count ? items[index].Item : null;
    }

    public override void OnIdle()
    {
        base.OnIdle();

        Outcome? outcome = Interlocked.Exchange(ref _pending, null);
        if (outcome is not null && outcome.Generation == _generation)
        {
            Apply(outcome);
        }

        ShowImportStatus();
    }

    /// <summary>
    /// Shows the status of the import run on the status line when its text has changed, and refreshes the Sources list with it,
    /// so a timetable reads "downloaded" as soon as it is in place. Returns false when no run has started in this session.
    /// </summary>
    private bool ShowImportStatus()
    {
        TravelImportStatus? status = _travel.ImportStatus;
        if (status is null)
        {
            return false;
        }

        if (ReferenceEquals(status, _shownImport))
        {
            return true;
        }

        _shownImport = status;
        (string text, bool isError) = ImportStatusText(status);
        if (text == _shownImportText)
        {
            return true;
        }

        _shownImportText = text;
        RefreshSources();
        SetStatus(text, isError);
        return true;
    }

    /// <summary>The status line of an import: its progress while it runs, then its summary, or the error that stopped it.</summary>
    internal static (string Text, bool IsError) ImportStatusText(TravelImportStatus status)
    {
        string name = status.Feed.Name;
        if (status.Error is { } error)
        {
            return (string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.ImportFailed", "{0} could not be imported: {1}"), name, error), true);
        }

        if (status.Summary is { } summary)
        {
            return (string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.Imported", "{0}: {1} stops, {2} trips imported."), name, summary.Stops, summary.Trips), false);
        }

        GtfsImportProgress progress = status.Progress ?? new GtfsImportProgress(TravelImportPhase.Downloading, string.Empty, 0, 0);
        int percent = progress.Total > 0 ? (int)Math.Min(100, progress.Done * 100 / progress.Total) : 0;
        string text = progress.Phase switch
        {
            TravelImportPhase.Downloading when progress.Total > 0 => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportDownloading", "{0}: downloading {1}% ({2} of {3} MB)"), name, percent, Megabytes(progress.Done), Megabytes(progress.Total)),
            TravelImportPhase.Downloading => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportDownloadingUnknown", "{0}: downloading, {1} MB so far"), name, Megabytes(progress.Done)),
            TravelImportPhase.Reading => string.Format(CultureInfo.CurrentCulture,
                UiText.Get("Travel.ImportReading", "{0}: reading {1}, {2}%"), name, progress.Table, percent),
            _ => string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.ImportIndexing", "{0}: building the indexes…"), name),
        };
        return (text, false);
    }

    private static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture);

    private void Apply(Outcome outcome)
    {
        switch (outcome.Kind)
        {
            case OutcomeKind.Stops:
                IReadOnlyList<TravelStop> stops = outcome.Stops ?? [];
                _stopItems.ReplaceAll([.. stops]);
                _stops.UpdateModel();
                _stops.ScrollableModel.CursorPosition.Y = 0;
                _stops.ScrollableModel.ScrollPosition.Y = 0;
                _leftTitle = outcome.Title ?? string.Empty;
                _departureItems.ReplaceAll([]);
                _departures.UpdateModel();
                _rightTitle = string.Empty;
                SetStatus(outcome.Text ?? string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.StopCount", "{0} stops."), stops.Count), outcome.IsError);
                break;
            case OutcomeKind.Departures when outcome.Stop is { } stop:
                IReadOnlyList<Departure> departures = outcome.Departures ?? [];
                _departureItems.ReplaceAll([.. departures]);
                _departures.UpdateModel();
                _departures.ScrollableModel.CursorPosition.Y = 0;
                _departures.ScrollableModel.ScrollPosition.Y = 0;
                _rightTitle = string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.DeparturesFrom", "Departures from {0}"), stop.Name);
                SetStatus(departures.Count == 0
                    ? string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.NoDepartures", "No departure from {0} in the next day."), stop.Name)
                    : string.Format(CultureInfo.CurrentCulture, UiText.Get("Travel.DepartureCount", "{0} departures from {1}."), departures.Count, stop.Name), outcome.IsError);
                break;
            default:
                RefreshSources();
                SetStatus(outcome.Text ?? string.Empty, outcome.IsError);
                break;
        }
    }

    private void SetStatus(string text, bool isError)
    {
        _status = text;
        _statusIsError = isError;
        StateHasChanged();
    }

    /// <summary>"350 m" below a kilometre, "1.2 km" from there on.</summary>
    internal static string FormatDistance(double metres) =>
        metres < 1000
            ? string.Format(CultureInfo.CurrentCulture, "{0:0} m", metres)
            : string.Format(CultureInfo.CurrentCulture, "{0:0.0} km", metres / 1000);

    #endregion

    #region Presentation

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        if (ViewSize.IsEmpty)
        {
            return;
        }

        ColorScheme colorScheme = ThemeService.CurrentColorScheme;
        int ix = (int)AbsolutePosition.X + 1;
        int iy = (int)AbsolutePosition.Y + 1;
        int iw = (int)ViewSize.Width - 2;
        int ih = (int)ViewSize.Height - 2;
        if (iw <= 0 || ih <= 0)
        {
            return;
        }

        WriteLine(buffer, ix, iy + 1, iw, string.Empty, colorScheme.Foreground, colorScheme.Background);
        DrawSectionHeader(buffer, ix, iy + 2, iw, UiText.Get("Travel.Sources", "Sources"), _sources.IsFocused, colorScheme);

        // The panes' headers sit on the row above each pane, which moves down with the Sources list.
        int headerY = iy + 2 + (int)_sources.ViewSize.Height + 1;
        int leftWidth = (int)_stops.ViewSize.Width;
        int rightWidth = (int)_departures.ViewSize.Width;
        DrawSectionHeader(buffer, ix, headerY, leftWidth, _leftTitle.Length > 0 ? _leftTitle : UiText.Get("Travel.Stops", "Stops"), _stops.IsFocused, colorScheme);
        DrawSectionHeader(buffer, ix + leftWidth + 1, headerY, rightWidth, _rightTitle.Length > 0 ? _rightTitle : UiText.Get("Travel.Departures", "Departures"), _departures.IsFocused, colorScheme);

        DrawStatusAndHints(buffer, ix, iy + ih - 1, iw, _status, _statusIsError ? colorScheme.Error : colorScheme.Foreground, KeyHints, colorScheme);
    }

    #endregion
}
