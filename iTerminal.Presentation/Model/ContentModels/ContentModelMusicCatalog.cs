using iConsole.Localization;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Domain.Data.Music;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;

namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>
/// The indexed music library as a panel drive: artists at the root, albums one level down, tracks
/// below that. The rows are projections of the SQLite index that
/// <see cref="IMusicLibraryService"/> keeps in memory, so browsing never touches a tag or a disk.
///
/// <para>Search reuses the panel's own type-to-search rather than inventing a prompt: setting
/// <see cref="Filter"/> — which is what Alt+&lt;text&gt; in a file panel does — swaps the listing for
/// the library-wide hits instead of merely dimming the rows that do not match. That is the whole
/// search feature, and it costs one in-memory scan per keystroke.</para>
/// </summary>
public sealed class ContentModelMusicCatalog : ContentModelMusicBase
{
    private readonly IMusicLibraryService _libraryService;

    /// <summary>
    /// Marked rows, keyed by what the row stands for. Keyed rather than held as entry references
    /// because the listing is rebuilt from the library on every refresh — several times a second
    /// while indexing runs — so the row objects the user marked are gone by the next repaint.
    /// </summary>
    private readonly HashSet<string> _selectedKeys = new(StringComparer.Ordinal);

    /// <summary>The library's track count when the listing was last built; a change means new rows to show.</summary>
    private int _listedTrackCount = -1;

    public ContentModelMusicCatalog(
        string name,
        ISettingsService? settingsService,
        IMusicLibraryService libraryService,
        IMusicPlayerService player,
        FolderHistoryService? folderHistoryService,
        IFrequentExecutionGuardService frequentExecutionGuardService)
        : base(name, settingsService, player, folderHistoryService, frequentExecutionGuardService)
    {
        _libraryService = libraryService;
        _libraryService.LibraryChanged += OnLibraryChanged;
        _libraryService.IndexingProgressChanged += OnIndexingProgressChanged;
    }

    protected override string UrlScheme => Container.MUSIC_CATALOG;

    /// <summary>True while the listing shows search hits rather than a folder.</summary>
    public bool IsSearching => Filter is not null;

    /// <summary>
    /// Setting a filter runs a library search and replaces the listing with its hits. The base
    /// behaviour — keep every row, tint the non-matching ones — is the wrong shape here: the point
    /// of searching a catalog is to reach rows that are not in the current folder at all.
    /// </summary>
    public override string? Filter
    {
        get => base.Filter;
        set
        {
            var normalized = string.IsNullOrEmpty(value) ? null : value;
            if (base.Filter == normalized)
            {
                return;
            }

            base.Filter = normalized;
            ClearSelection();
            Refresh();
        }
    }

    /// <summary>Everything listed is a hit, so nothing is dimmed and the cursor lands on row 0.</summary>
    public override bool IsEntryMatch(IEntry? entry) => true;

    /// <summary>
    /// Marks are per-listing, the way they are in every file manager: navigating into an album or
    /// starting a search is a new set of rows, and carrying invisible marks across would make F5 add
    /// things the user can no longer see.
    /// </summary>
    public override void SetUrl(Url url)
    {
        ClearSelection();
        base.SetUrl(url);
    }

    /// <summary>How many rows are currently marked.</summary>
    public int SelectionCount => _selectedKeys.Count;

    /// <summary>The marked rows, in listing order. Empty when nothing is marked.</summary>
    public IReadOnlyList<MusicEntry> SelectedEntries =>
        [.. FilteredEntries.OfType<MusicEntry>().Where(entry => entry.IsSelected)];

    /// <summary>
    /// Insert on a row: marks or unmarks it and steps down, so a run of tracks is marked by holding
    /// the key. The rows that stand for no content — <c>..</c> and the re-index row — are stepped
    /// over rather than marked, because adding them to the playlist could never mean anything.
    /// </summary>
    public bool ToggleSelectionAtCursor()
    {
        var key = KeyOf(GetFocusedEntry() as MusicEntry);
        if (key is null)
        {
            MoveCursorDown();
            return false;
        }

        if (!_selectedKeys.Remove(key))
        {
            _selectedKeys.Add(key);
        }

        // The row objects carry IsSelected, so the listing has to be rebuilt for the mark to show.
        // The cursor step happens after, against the new listing.
        Refresh();
        MoveCursorDown();
        return true;
    }

    /// <summary>Drops every mark. Called by navigation and by whatever consumed the selection.</summary>
    public void ClearSelection()
    {
        if (_selectedKeys.Count == 0)
        {
            return;
        }

        _selectedKeys.Clear();
        Refresh();
    }

    /// <summary>
    /// What a row is marked as. Only rows that stand for tracks have a key — the <c>..</c> row and
    /// the re-index row have neither a track nor a search result behind them, which is exactly what
    /// tells them apart from an artist row and makes them unmarkable.
    ///
    /// <para>A track is keyed by its path rather than by its search result, so the same file marked
    /// in a folder listing and in a search is one mark, not two.</para>
    /// </summary>
    private static string? KeyOf(MusicEntry? entry) => entry?.Kind switch
    {
        MusicEntryKind.Track when entry.Track is not null => KeyOf(entry.Track),
        MusicEntryKind.Folder when entry.SearchResult is not null => KeyOf(entry.SearchResult),
        _ => null,
    };

    private static string KeyOf(MusicTrack track) => $"track\0{track.Path}";

    private static string KeyOf(MusicSearchResult result) => $"{result.Kind}\0{result.Artist}\0{result.Album}";

    private bool IsMarked(MusicTrack track) => _selectedKeys.Contains(KeyOf(track));

    private bool IsMarked(MusicSearchResult result) => _selectedKeys.Contains(KeyOf(result));

    private void MoveCursorDown()
    {
        var maxIndex = Math.Max(0, FilteredEntries.Count - 1);
        if (CursorPosition.Y < maxIndex)
        {
            CursorPosition.Y++;
            ScrollToVisible();
        }

        Update();
    }

    private void OnLibraryChanged(object? sender, EventArgs e) => Refresh();

    /// <summary>
    /// A scan publishes nothing through <c>LibraryChanged</c> until it has finished, so without this
    /// the header and footer would sit at their first value for the whole scan, and rows indexed
    /// mid-scan would not reach the panel. The service rate-limits the event. The listing is rebuilt
    /// only when the library has gained tracks since it was last built; a report that adds none
    /// repaints the header and footer, which read the progress at draw time. Rebuilding on every
    /// report copied and regrouped the whole library, which a scan of a large folder reports many
    /// times a second.
    /// </summary>
    private void OnIndexingProgressChanged(object? sender, MusicIndexingProgress progress)
    {
        if (_libraryService.TrackCount != _listedTrackCount)
        {
            Refresh();
        }
        else
        {
            Update();
        }
    }

    /// <summary>
    /// Rebuilds the listing. <paramref name="forceRefresh"/> — Ctrl+R in the panel — means "re-index
    /// the music folder", which is the one operation on this drive that walks the disk, so it is
    /// pushed to a background task and the panel repaints from <c>LibraryChanged</c> when it lands.
    /// </summary>
    public override void Refresh(bool forceRefresh = false)
    {
        if (forceRefresh)
        {
            StartReindex();
        }

        _listedTrackCount = _libraryService.TrackCount;
        List<IEntry> entries = [];
        if (IsSearching)
        {
            BuildSearchEntries(entries);
        }
        else
        {
            var segments = PathSegments();
            switch (segments.Length)
            {
                case 0:
                    BuildArtistEntries(entries);
                    break;
                case 1:
                    BuildAlbumEntries(entries, segments[0]);
                    break;
                default:
                    BuildTrackEntries(entries, segments[0], segments[1]);
                    break;
            }
        }

        Entries.ReplaceAll(entries);
        Update();
    }

    /// <summary>
    /// The root listing is artists and nothing else. The indexing state used to head it as a row, but
    /// the title and the footer already carry the same counts on every listing — the row spent a line
    /// of the catalog repeating them, and Ctrl+R starts a scan without it.
    /// </summary>
    private void BuildArtistEntries(List<IEntry> entries)
    {
        foreach (var group in _libraryService.Entries
            .GroupBy(entry => string.IsNullOrWhiteSpace(entry.Artist) ? MusicLibraryEntry.UnknownArtist : entry.Artist, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            var albumCount = group
                .Select(entry => entry.Album)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            var artist = new MusicSearchResult(MusicSearchResultKind.Artist, group.Key, string.Empty, null, group.Count());
            entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(group.Key), group.Key)
            {
                SearchResult = artist,
                IsSelected = IsMarked(artist),
            }
                .WithValue($"{group.Count()}")
                .WithContext(string.Format(UiText.Get("Music.Cat.Albums", "{0} albums"), albumCount)));
        }
    }

    private void BuildAlbumEntries(List<IEntry> entries, string artist)
    {
        AddParentEntry(entries);

        var tracks = EntriesOfArtist(artist);
        foreach (var group in tracks
            .GroupBy(entry => string.IsNullOrWhiteSpace(entry.Album) ? MusicLibraryEntry.UnknownAlbum : entry.Album, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            var album = new MusicSearchResult(MusicSearchResultKind.Album, artist, group.Key, null, group.Count());
            entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(artist, group.Key), group.Key)
            {
                SearchResult = album,
                IsSelected = IsMarked(album),
            }
                .WithValue($"{group.Count()}")
                .WithContext(FormatDuration(TimeSpan.FromTicks(group.Sum(entry => entry.DurationTicks)))));
        }
    }

    private void BuildTrackEntries(List<IEntry> entries, string artist, string album)
    {
        AddParentEntry(entries);

        // Path order, the order the queue takes an album in: the file names of a ripped album carry its track order,
        // which a title sort does not (the library keeps no track number).
        foreach (var entry in EntriesOfArtist(artist)
            .Where(candidate => AlbumMatches(candidate, album))
            .OrderBy(candidate => candidate.Path, StringComparer.OrdinalIgnoreCase))
        {
            entries.Add(CreateTrackEntry(entry.ToTrack(), album));
        }
    }

    private void BuildSearchEntries(List<IEntry> entries)
    {
        foreach (var result in _libraryService.Search(Filter ?? string.Empty))
        {
            switch (result.Kind)
            {
                case MusicSearchResultKind.Track when result.Track is not null:
                    entries.Add(CreateTrackEntry(result.Track, result.Album, result));
                    break;

                case MusicSearchResultKind.Artist:
                    entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(result.Artist), $"A  {result.DisplayName}")
                    {
                        SearchResult = result,
                        IsSelected = IsMarked(result),
                    }
                        .WithValue($"{result.TrackCount}")
                        .WithContext(UiText.Get("Music.Cat.Artist", "artist")));
                    break;

                default:
                    entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(result.Artist, result.Album), $"L  {result.DisplayName}")
                    {
                        SearchResult = result,
                        IsSelected = IsMarked(result),
                    }
                        .WithValue($"{result.TrackCount}")
                        .WithContext(UiText.Get("Music.Cat.Album", "album")));
                    break;
            }
        }
    }

    private MusicEntry CreateTrackEntry(MusicTrack track, string album, MusicSearchResult? result = null) =>
        new MusicEntry(
            MusicEntryKind.Track,
            new Url(UrlScheme + Uri.EscapeDataString(track.Path)),
            $"·  {track.DisplayName}")
        {
            Track = track,
            SearchResult = result,
            IsCurrent = track.Equals(Player.CurrentTrack),
            IsSelected = IsMarked(track),
        }
            .WithValue(FormatDuration(track.Duration))
            .WithContext(album);

    private IReadOnlyList<MusicLibraryEntry> EntriesOfArtist(string artist) =>
        [.. _libraryService.Entries.Where(entry => ArtistMatches(entry, artist))];

    private static bool ArtistMatches(MusicLibraryEntry entry, string artist) =>
        string.Equals(string.IsNullOrWhiteSpace(entry.Artist) ? MusicLibraryEntry.UnknownArtist : entry.Artist, artist, StringComparison.OrdinalIgnoreCase);

    private static bool AlbumMatches(MusicLibraryEntry entry, string album) =>
        string.Equals(string.IsNullOrWhiteSpace(entry.Album) ? MusicLibraryEntry.UnknownAlbum : entry.Album, album, StringComparison.OrdinalIgnoreCase);

    public override void Activate(IEntry entry)
    {
        if (entry is not MusicEntry musicEntry)
        {
            return;
        }

        switch (musicEntry.Kind)
        {
            case MusicEntryKind.Track:
                AddToPlaylist(musicEntry);
                break;

            case MusicEntryKind.Action:
                Perform(musicEntry.Action);
                break;
        }
    }

    /// <summary>
    /// Resolves what a row stands for — one track, a whole album, an artist's entire catalogue — and
    /// queues it. This is what the panel-to-panel copy runs, so "F5 from the catalog" adds exactly
    /// what the cursor is on, folder or file.
    /// </summary>
    public int AddToPlaylist(IEntry? entry)
    {
        if (entry is not MusicEntry musicEntry)
        {
            return 0;
        }

        var tracks = ResolveTracks(musicEntry);
        if (tracks.Count == 0)
        {
            SetStatus(UiText.Get("Music.Cat.NothingToAdd", "Nothing to add from that row"));
            return 0;
        }

        var added = Player.Playlist.AddRange(tracks);
        SetStatus(added == 0
            ? string.Format(UiText.Get("Music.Cat.AlreadyIn", "{0} is already in the playlist"), string.Format(UiText.Get("Music.Cat.Quoted", "\"{0}\""), musicEntry.DisplayName.Trim()))
            : AddedFrom(added, string.Format(UiText.Get("Music.Cat.Quoted", "\"{0}\""), musicEntry.DisplayName.Trim())));
        return added;
    }

    /// <summary>
    /// Queues every marked row, in listing order, and drops the marks — an operation consumes its
    /// selection, the way a file manager's copy does. Duplicates across the marked rows are the
    /// playlist's problem, not this method's: marking an album and one of its tracks adds the album
    /// once because <see cref="Playlist.AddRange"/> already refuses tracks it holds.
    /// </summary>
    public int AddSelectionToPlaylist()
    {
        var selected = SelectedEntries;
        if (selected.Count == 0)
        {
            return 0;
        }

        List<MusicTrack> tracks = [];
        foreach (var entry in selected)
        {
            tracks.AddRange(ResolveTracks(entry));
        }

        var added = Player.Playlist.AddRange(tracks);
        var rows = selected.Count == 1
            ? UiText.Get("Music.Cat.RowOne", "1 marked row")
            : string.Format(UiText.Get("Music.Cat.RowMany", "{0} marked rows"), selected.Count);
        SetStatus(added == 0
            ? string.Format(UiText.Get("Music.Cat.AllIn", "Everything in {0} is already in the playlist"), rows)
            : AddedFrom(added, rows));

        ClearSelection();
        return added;
    }

    private IReadOnlyList<MusicTrack> ResolveTracks(MusicEntry entry)
    {
        if (entry.Kind == MusicEntryKind.Track)
        {
            return entry.Track is null ? [] : [entry.Track];
        }

        if (entry.SearchResult is not null)
        {
            return _libraryService.ExpandResult(entry.SearchResult);
        }

        return [];
    }

    /// <summary>
    /// The scan started by the last re-index, so a test can await it instead of polling. Null until
    /// one has been started.
    /// </summary>
    internal Task? ReindexTaskForTest { get; private set; }

    private void StartReindex()
    {
        if (_libraryService.IsIndexing)
        {
            SetStatus(UiText.Get("Music.Cat.AlreadyIndexing", "Already indexing"));
            return;
        }

        SetStatus(string.Format(UiText.Get("Music.Cat.Indexing", "Indexing {0}…"), _libraryService.MusicFolder));

        // Walking the music folder is the one thing on this drive that cannot happen inline: it is
        // a recursive directory scan plus a tag read per changed file.
        ReindexTaskForTest = Task.Run(async () =>
        {
            try
            {
                var count = await _libraryService.RefreshAsync();
                SetStatus(count == 1 ? UiText.Get("Music.Cat.IndexedOne", "Indexed 1 track") : string.Format(UiText.Get("Music.Cat.IndexedMany", "Indexed {0} tracks"), count));
            }
            catch (Exception exception)
            {
                SetStatus(string.Format(UiText.Get("Music.Cat.IndexFailed", "Indexing failed: {0}"), exception.Message));
            }

            Refresh();
        });
    }

    /// <summary>
    /// The panel's title line. It always ends with the library's state — the discovery and indexing
    /// counts while a scan runs, the track count otherwise — because that is the one thing on this
    /// drive the user cannot get anywhere else while the panel is busy.
    /// </summary>
    public override string GetHeader(int width)
    {
        var title = IsSearching
            ? string.Format(UiText.Get("Music.Cat.HeaderSearch", "Catalog search \"{0}\" ({1} hits)"), Filter, FilteredEntries.Count)
            : string.Format(UiText.Get("Music.Cat.Header", "Catalog {0}"), Uri.UnescapeDataString(Url?.Path ?? string.Empty)).TrimEnd();

        MusicIndexingProgress progress = _libraryService.Progress;
        var state = progress.IsRunning
            ? $"{progress.DescribeShort()} {iConsole.Controls.Control.ProgressChar()}"
            : string.Format(UiText.Get("Music.Cat.TrackCount", "{0} tracks"), _libraryService.TrackCount);

        return JoinTitle(title, state, width);
    }

    /// <summary>
    /// Fits the title to the panel by taking the width out of the path, not out of the state.
    /// Shrinking the finished line instead would elide its middle — which is precisely where the
    /// counts sit — and leave a title reading "Catalog Miles...ng 40/812". An artist name can afford
    /// to lose characters; "40/812" cannot.
    /// </summary>
    private static string JoinTitle(string title, string state, int width)
    {
        const string separator = " — ";

        if (width <= 0)
        {
            return string.Empty;
        }

        if (state.Length + separator.Length >= width)
        {
            // Narrower than the state alone: the state is still the more useful half of the line.
            return state.Length > width ? state[..width] : state;
        }

        var room = width - state.Length - separator.Length;
        return $"{title.Shrink(room)}{separator}{state}";
    }

    public override string GetFooter()
    {
        var footer = IsSearching
            ? string.Format(UiText.Get("Music.Cat.Hits", "{0} hits"), FilteredEntries.Count) + Border.Horizontal + UiText.Get("Music.Cat.EscSearch", "Esc clears the search")
            : string.Format(UiText.Get("Music.Cat.Entries", "{0} entries"), FilteredEntries.Count) + Border.Horizontal + UiText.Get("Music.Cat.AltSearch", "Alt+<text> searches the library");

        // The marks decide what F5 will add, so the count belongs where the user can see it before
        // pressing the key — and it replaces the "Ins marks" hint once there is nothing to explain.
        footer += SelectionCount > 0
            ? Border.Horizontal + string.Format(UiText.Get("Music.Cat.Marked", "{0} marked"), SelectionCount) + Border.Horizontal + UiText.Get("Music.Cat.F5Adds", "F5 adds them to the playlist")
            : Border.Horizontal + UiText.Get("Music.Cat.InsMarks", "Ins marks a row");

        MusicIndexingProgress progress = _libraryService.Progress;
        if (progress.IsRunning)
        {
            footer += $"{Border.Horizontal}{progress.Describe()} {iConsole.Controls.Control.ProgressChar()}";
        }
        else if (!string.IsNullOrEmpty(LastIndexedLabel()))
        {
            // The re-index row is gone from the listing, so the footer is where the key that starts
            // a scan is named — otherwise nothing on screen would say how to run one.
            footer += Border.Horizontal + LastIndexedLabel() + Border.Horizontal + UiText.Get("Music.Cat.CtrlR", "Ctrl+R re-indexes");
        }

        // WithStatus appends the filter itself, and repeating it in the search header is noise.
        return IsSearching
            ? AppendStatus(footer)
            : WithStatus(footer);
    }

    /// <summary>"Added N track(s) from X", singular or plural.</summary>
    private static string AddedFrom(int added, string source) =>
        added == 1
            ? string.Format(UiText.Get("Music.Cat.AddedOne", "Added 1 track from {0}"), source)
            : string.Format(UiText.Get("Music.Cat.AddedMany", "Added {0} tracks from {1}"), added, source);

    private string AppendStatus(string footer) =>
        string.IsNullOrEmpty(StatusMessage) ? footer : $"{footer}{Border.Horizontal}{StatusMessage}";

    private string LastIndexedLabel() =>
        _libraryService.LastIndexedUtc is { } indexed
            ? string.Format(UiText.Get("Music.Cat.IndexedAt", "indexed {0}"), indexed.ToLocalTime().ToString("HH:mm"))
            : UiText.Get("Music.Cat.NeverIndexed", "never indexed");

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _libraryService.LibraryChanged -= OnLibraryChanged;
            _libraryService.IndexingProgressChanged -= OnIndexingProgressChanged;
        }

        base.Dispose(disposing);
    }
}
