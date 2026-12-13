using iConsole.Localization;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;
using iTerminal.Presentation.Widgets.Model.Radio;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>What the radio page is doing: walking the list, filling the form, typing a filter, or asking before a delete.</summary>
public enum RadioMode
{
    Browse,
    Form,
    Filter,
    ConfirmDelete,
}

/// <summary>A station in the list: the favourite star, the on-air arrow, the genre's icon, the name and the genre.</summary>
public sealed record StationRow(RadioStation Station, string Text)
{
    public override string ToString() => Text;
}

/// <summary>
/// The online radio: the stations (all, the favourites, or the last five played), a filter, the highlighted station's details, a form to
/// add or change one, and what the player is doing. A station plays through the music player as the only track. Nothing here waits:
/// the store is in memory and the player starts its stream in the background, so the idle pass only re-reads the player's state.
/// </summary>
public sealed class RadioModel(RadioStationStore store, IMusicPlayerService player) : ObservableModel
{
    private const int MarkerWidth = 5;
    private const int GenreColumn = 16;
    private const int MaxFieldLength = 200;

    private enum ListView
    {
        All,
        Favourites,
        Recent,
    }

    private RadioMode _mode = RadioMode.Browse;
    private ListView _view = ListView.All;
    private string _filter = string.Empty;
    private Guid? _selectedId;
    private IReadOnlyList<StationRow> _rows = [];
    private StationRow? _current;
    private string _name = string.Empty;
    private string _genre = string.Empty;
    private string _url = string.Empty;
    private int _field;
    private string? _error;
    private RadioStation? _editing;
    private string? _notice;
    private string _playback = string.Empty;
    private string _playbackSignature = string.Empty;

    /// <summary>The width the rows and the header are fitted to; set by the dialog from the list.</summary>
    public int Width { get; set; } = 74;

    public RadioMode Mode
    {
        get => _mode;
        private set
        {
            if (Set(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsBrowsing));
                OnPropertyChanged(nameof(IsEditing));
                OnPropertyChanged(nameof(IsNotEditing));
                OnPropertyChanged(nameof(IsFiltering));
                OnPropertyChanged(nameof(IsConfirming));
                OnPropertyChanged(nameof(Message));
                OnPropertyChanged(nameof(Footer));
            }
        }
    }

    public bool IsBrowsing => _mode == RadioMode.Browse;

    public bool IsEditing => _mode == RadioMode.Form;

    public bool IsNotEditing => _mode != RadioMode.Form;

    public bool IsFiltering => _mode == RadioMode.Filter;

    public bool IsConfirming => _mode == RadioMode.ConfirmDelete;

    public IReadOnlyList<StationRow> Rows
    {
        get => _rows;
        private set
        {
            if (Set(ref _rows, value))
            {
                OnPropertyChanged(nameof(Header));
            }
        }
    }

    /// <summary>The highlighted station; it is kept by its id, so it survives the list being sorted again.</summary>
    public StationRow? CurrentRow
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                if (value is not null)
                {
                    _selectedId = value.Station.Id;
                }
                OnPropertyChanged(nameof(Details));
            }
        }
    }

    /// <summary>The filter; every change narrows the list at once.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            var text = value ?? string.Empty;
            if (Set(ref _filter, text.Length > MaxFieldLength ? text[..MaxFieldLength] : text))
            {
                Reload();
                OnPropertyChanged(nameof(Message));
            }
        }
    }

    public string StationName
    {
        get => _name;
        set
        {
            if (Set(ref _name, value ?? string.Empty))
            {
                ClearError();
            }
        }
    }

    public string StationGenre
    {
        get => _genre;
        set
        {
            if (Set(ref _genre, value ?? string.Empty))
            {
                ClearError();
            }
        }
    }

    public string StationUrl
    {
        get => _url;
        set
        {
            if (Set(ref _url, value ?? string.Empty))
            {
                ClearError();
            }
        }
    }

    /// <summary>The form's field with the keyboard: 0 the name, 1 the genre, 2 the stream address.</summary>
    public int Field => _field;

    /// <summary>The column labels, and how many stations show of how many.</summary>
    public string Header
    {
        get
        {
            var total = store.Count;
            var count = _filter.Length > 0 || _view != ListView.All
                ? string.Format(UiText.Get("Radio.CountFiltered", "{0} of {1} stations"), _rows.Count, total)
                : string.Format(UiText.Get("Radio.Count", "{0} stations"), total);
            if (_view != ListView.All)
            {
                count = (_view == ListView.Recent ? UiText.Get("Radio.Recent", "Recent") : UiText.Get("Radio.Favourites", "Favourites")) + "  " + count;
            }
            var (nameWidth, genreWidth) = Columns();
            var names = new string(' ', MarkerWidth) + Fit(UiText.Get("Radio.ColName", "Name"), nameWidth);
            var header = names + (genreWidth > 0 ? UiText.Get("Radio.ColGenre", "Genre") : string.Empty);
            // The count is on the right; where it does not fit beside the genre's label, it takes the label's place.
            if (count.Length < Width - header.Length)
            {
                return header.PadRight(Width - count.Length) + count;
            }
            return count.Length < Width - names.TrimEnd().Length - 1 ? names.TrimEnd().PadRight(Width - count.Length) + count : header;
        }
    }

    /// <summary>The highlighted station's address, and its favourite mark and genre.</summary>
    public string Details
    {
        get
        {
            if (_current?.Station is not { } station)
            {
                return string.Empty;
            }
            var favourite = station.IsFavourite ? "★ " + UiText.Get("Radio.Favourite", "Favourite") + "   " : string.Empty;
            var genre = string.IsNullOrWhiteSpace(station.Genre)
                ? string.Empty
                : RadioGenre.IconFor(station.Genre) + " " + string.Format(UiText.Get("Radio.GenreLine", "Genre: {0}"), station.Genre);
            return station.Url + "\n" + favourite + genre;
        }
    }

    /// <summary>The message row: the y/n of a delete, the form's hint or error, the filter, or the result of the last action.</summary>
    public string Message
    {
        get
        {
            if (_mode == RadioMode.ConfirmDelete && _current?.Station is { } doomed)
            {
                return string.Format(UiText.Get("Prompt.DeleteNamed", "Delete \"{0}\"? (y/n)"), doomed.Name);
            }
            if (_mode == RadioMode.Form)
            {
                return _error ?? (_editing is null
                    ? UiText.Get("Radio.FormNew", "New station: a name and a stream address http:// or https://")
                    : UiText.Get("Radio.FormChange", "Change station: a name and a stream address http:// or https://"));
            }
            if (_mode == RadioMode.Filter)
            {
                return string.Empty;
            }
            if (_notice is not null)
            {
                return _notice;
            }
            return _filter.Length > 0 ? string.Format(UiText.Get("Radio.FilterHint", "Filter: {0}  (Esc shows every station)"), _filter) : string.Empty;
        }
    }

    /// <summary>What the player is doing: the station on air and the time, paused, its error, or not playing.</summary>
    public string Playback
    {
        get => _playback;
        private set => Set(ref _playback, value);
    }

    public string Footer => _mode switch
    {
        RadioMode.Form => UiText.Get("Radio.FooterForm", "Enter next field  Tab/Shift+Tab move  Esc discard"),
        RadioMode.Filter => UiText.Get("Radio.FooterFilter", "Type to filter  Enter keep  Esc clear"),
        _ when player.State != PlaybackState.Stopped => UiText.Get("Radio.FooterPlaying", "Enter play  Space pause  S stop  F favourite  / find  Esc close"),
        _ => UiText.Get("Radio.FooterBrowse", "Enter play  Space pause  F favourite  / find  Esc close"),
    };

    /// <summary>The text of the empty list: why nothing shows.</summary>
    public string EmptyText => _filter.Length > 0
        ? string.Format(UiText.Get("Radio.NoMatch", "No station matches \"{0}\"."), _filter)
        : _view switch
        {
            ListView.Favourites => UiText.Get("Radio.NoFavourites", "No favourite stations. Press F on a station to mark it."),
            ListView.Recent => UiText.Get("Radio.NoRecent", "Nothing played yet. Press Enter on a station to play it."),
            _ => UiText.Get("Radio.Empty", "No stations yet. Press N to add one."),
        };

    /// <summary>The dialog opened: the whole list, no form, no filter.</summary>
    public void Open()
    {
        Mode = RadioMode.Browse;
        _filter = string.Empty;
        OnPropertyChanged(nameof(Filter));
        _error = null;
        _editing = null;
        _notice = null;
        Reload();
        OnIdle();
    }

    /// <summary>Enter on a station: plays it as the only track of the queue.</summary>
    public void Play()
    {
        if (_current?.Station is not { } station)
        {
            return;
        }
        player.ReplacePlaylist([new MusicTrack(station.Url) { Title = station.Name }]);
        player.PlayIndex(0);
        store.RecordPlayed(station.Id);
        Notice(null);
    }

    /// <summary>Space: plays the station, or pauses and resumes it when it is the one on air.</summary>
    public void TogglePlayback()
    {
        if (_current?.Station is not { } station)
        {
            return;
        }
        if (!IsOnAir(station))
        {
            Play();
            return;
        }
        if (player.State == PlaybackState.Playing)
        {
            player.Pause();
        }
        else
        {
            player.Resume();
        }
    }

    /// <summary>S: stops the station on air.</summary>
    public void Stop()
    {
        var wasPlaying = player.State != PlaybackState.Stopped;
        player.Stop();
        Notice(wasPlaying ? UiText.Get("Radio.Stopped", "Stopped") : UiText.Get("Radio.NothingToStop", "Nothing is playing"));
    }

    /// <summary>F: marks the station as a favourite, or no longer.</summary>
    public void ToggleFavourite()
    {
        if (_current?.Station is not { } station)
        {
            return;
        }
        var marked = station with { IsFavourite = !station.IsFavourite };
        store.Update(marked);
        Reload();
        Notice(string.Format(
            marked.IsFavourite ? UiText.Get("Radio.FavouriteAdded", "{0} is a favourite") : UiText.Get("Radio.FavouriteRemoved", "{0} is no longer a favourite"),
            station.Name));
    }

    /// <summary>V: the favourites only; R: the last five played. The same key again shows every station.</summary>
    public void ToggleFavourites() => ToggleView(ListView.Favourites);

    public void ToggleRecent() => ToggleView(ListView.Recent);

    /// <summary>N or Insert: the form, empty; E or F2: the form on the highlighted station.</summary>
    public void OpenForm(bool change)
    {
        var station = change ? _current?.Station : null;
        if (change && station is null)
        {
            return;
        }
        _editing = station;
        StationName = station?.Name ?? string.Empty;
        StationGenre = station?.Genre ?? string.Empty;
        StationUrl = station?.Url ?? string.Empty;
        SetField(0);
        _error = null;
        Mode = RadioMode.Form;
    }

    /// <summary>Enter in the form: the next field, or on the last one the station saved.</summary>
    public void FormEnter()
    {
        if (_field < 2)
        {
            SetField(_field + 1);
            return;
        }
        var id = _editing?.Id ?? Guid.NewGuid();
        var station = new RadioStation(id, _name, _url, _genre, _editing?.IsFavourite ?? false).Trimmed();
        if (!station.Validate(out var error))
        {
            ShowError(error, string.IsNullOrWhiteSpace(station.Name) ? 0 : 2);
            return;
        }
        if (store.HasUrl(station.Url, id))
        {
            ShowError(UiText.Get("Radio.Duplicate", "That stream address is already in the list"), 2);
            return;
        }
        if (_editing is not null)
        {
            store.Update(station);
        }
        else
        {
            store.Add(station);
        }
        // A new station the filter or the view would hide is shown anyway: it was just typed, and is expected to show.
        if (!station.Matches(_filter) || _view == ListView.Recent || (_view == ListView.Favourites && !station.IsFavourite))
        {
            _filter = string.Empty;
            OnPropertyChanged(nameof(Filter));
            _view = ListView.All;
        }
        _selectedId = id;
        _editing = null;
        _error = null;
        Mode = RadioMode.Browse;
        Reload();
    }

    /// <summary>Tab, Shift+Tab and the arrows in the form.</summary>
    public void MoveField(int delta) => SetField((_field + delta + 3) % 3);

    /// <summary>Esc in the form: the changes are dropped.</summary>
    public void DiscardForm()
    {
        _editing = null;
        _error = null;
        Mode = RadioMode.Browse;
    }

    /// <summary>/: the filter, typed into as the list narrows.</summary>
    public void BeginFilter() => Mode = RadioMode.Filter;

    /// <summary>Enter keeps the filter, Esc clears it; either goes back to the list.</summary>
    public void EndFilter(bool keep)
    {
        if (!keep)
        {
            Filter = string.Empty;
        }
        Mode = RadioMode.Browse;
    }

    /// <summary>Esc on the list with a filter up puts every station back; false when there is no filter, so the dialog closes.</summary>
    public bool ClearFilter()
    {
        if (_filter.Length == 0)
        {
            return false;
        }
        Filter = string.Empty;
        return true;
    }

    /// <summary>D or Delete: asks before the highlighted station goes.</summary>
    public void AskDelete()
    {
        if (_current is not null)
        {
            Mode = RadioMode.ConfirmDelete;
        }
    }

    /// <summary>The answer: y deletes, and the highlight moves to the station that took its row; any other key keeps it.</summary>
    public void Answer(bool yes)
    {
        Mode = RadioMode.Browse;
        if (!yes || _current?.Station is not { } station)
        {
            return;
        }
        var index = _rows.ToList().FindIndex(row => row.Station.Id == station.Id);
        store.Remove(station.Id);
        var remaining = Visible();
        _selectedId = (remaining.ElementAtOrDefault(index) ?? remaining.ElementAtOrDefault(index - 1))?.Id;
        Reload();
        Notice(null);
    }

    /// <summary>Moves the highlight while the filter has the keyboard.</summary>
    public void Move(int delta)
    {
        if (_rows.Count == 0)
        {
            return;
        }
        var index = _current is null ? 0 : _rows.ToList().FindIndex(row => row.Station.Id == _current.Station.Id);
        CurrentRow = _rows[Math.Clamp(index + delta, 0, _rows.Count - 1)];
    }

    /// <summary>The idle pass: the playback line and the on-air marks, when the player moved on.</summary>
    public void OnIdle()
    {
        var signature = $"{player.CurrentTrack?.Path}|{player.State}|{(long)player.Position.TotalSeconds}|{player.StatusMessage}|{player.StatusIsError}";
        if (signature == _playbackSignature)
        {
            return;
        }
        var onAirChanged = _playbackSignature.Split('|') is var old && (old.Length < 2 || old[0] != (player.CurrentTrack?.Path ?? string.Empty) || old[1] != player.State.ToString());
        _playbackSignature = signature;
        Playback = PlaybackText();
        OnPropertyChanged(nameof(Footer));
        if (onAirChanged)
        {
            Reload();
        }
    }

    /// <summary>Lays the rows out again for a new width.</summary>
    public void Relayout()
    {
        Reload();
        OnPropertyChanged(nameof(Header));
    }

    private void ToggleView(ListView target)
    {
        _view = _view == target ? ListView.All : target;
        Reload();
        Notice(null);
    }

    private IReadOnlyList<RadioStation> Visible() => _view switch
    {
        ListView.Recent => [.. store.Recent().Where(station => station.Matches(_filter))],
        _ => store.Find(_filter, _view == ListView.Favourites),
    };

    private void Reload()
    {
        var (nameWidth, genreWidth) = Columns();
        Rows = [.. Visible().Select(station => new StationRow(station,
            (station.IsFavourite ? "★" : " ") + (IsOnAir(station) ? "▶" : " ") + " " + RadioGenre.IconFor(station.Genre) + " "
            + Fit(station.Name, nameWidth) + (genreWidth > 0 ? Fit(station.Genre, genreWidth) : string.Empty)))];
        CurrentRow = _rows.FirstOrDefault(row => row.Station.Id == _selectedId) ?? _rows.FirstOrDefault();
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(Details));
        OnPropertyChanged(nameof(EmptyText));
    }

    private bool IsOnAir(RadioStation station) =>
        player.State != PlaybackState.Stopped && string.Equals(player.CurrentTrack?.Path, station.Url, StringComparison.Ordinal);

    private string PlaybackText()
    {
        if (player.StatusIsError && !string.IsNullOrEmpty(player.StatusMessage))
        {
            return player.StatusMessage;
        }
        if (player.CurrentTrack is not { } track || player.State == PlaybackState.Stopped)
        {
            return UiText.Get("Radio.NotPlaying", "Not playing");
        }
        var state = player.State == PlaybackState.Playing ? "● " + UiText.Get("Radio.OnAir", "On air") : "‖ " + UiText.Get("Radio.Paused", "Paused");
        var station = store.Find().FirstOrDefault(s => string.Equals(s.Url, track.Path, StringComparison.Ordinal));
        var icon = station is null ? string.Empty : RadioGenre.IconFor(station.Genre) + " ";
        var elapsed = player.Position.TotalHours >= 1 ? player.Position.ToString(@"h\:mm\:ss") : player.Position.ToString(@"mm\:ss");
        return $"{state}   {icon}{track.DisplayTitle}  {elapsed}";
    }

    private (int Name, int Genre) Columns()
    {
        var rest = Width - MarkerWidth;
        return rest >= 30 + GenreColumn ? (rest - GenreColumn, GenreColumn) : (Math.Max(1, rest), 0);
    }

    private static string Fit(string text, int width) =>
        (text.Length > width - 1 ? text[..Math.Max(0, width - 1)] : text).PadRight(width);

    private void SetField(int field)
    {
        _field = field;
        OnPropertyChanged(nameof(Field));
    }

    private void ShowError(string error, int field)
    {
        _error = error;
        SetField(field);
        OnPropertyChanged(nameof(Message));
    }

    private void ClearError()
    {
        if (_error is not null)
        {
            _error = null;
            OnPropertyChanged(nameof(Message));
        }
    }

    private void Notice(string? notice)
    {
        _notice = notice;
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(Footer));
    }
}
