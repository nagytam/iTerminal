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
#pragma warning disable S1075 // iTerminal's own URLs (not file-system paths) use '/' on every platform.

namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>
/// The playing queue as a panel drive. The root lists the tracks, preceded by three control folders
/// — transport, volume and output — so everything the player dialog used to bind to a key is
/// reachable with the cursor and Enter, which is what a file panel gives you for free.
///
/// <para>The model is a view over <see cref="IMusicPlayerService"/>, never an owner of it: the
/// player is a singleton with its own pump thread, so navigating the panel away from
/// <c>musicplaylist://</c> does not stop the music any more than closing a dialog does.</para>
/// </summary>
public sealed class ContentModelMusicPlaylist : ContentModelMusicBase
{
    private const string TransportSection = "transport";
    private const string VolumeSection = "volume";
    private const string DevicesSection = "devices";
    private const string PlaylistsSection = "playlists";

    private static readonly int[] VolumePresets = [0, 25, 50, 75, 100];

    private readonly IAudioDeviceService _deviceService;
    private readonly IPlaylistService? _playlistService;

    /// <summary>
    /// Last rendered snapshot of everything that changes a row: the playlist's own version stamp,
    /// which track is cued, and whether it is playing. The pump moves all three from its own thread,
    /// and rebuilding rows only when one of them actually moved keeps a progressing track from
    /// rebuilding the list many times a second.
    /// </summary>
    private (int Version, int CurrentIndex, PlaybackState State) _renderedState = (-1, -1, PlaybackState.Stopped);

    public ContentModelMusicPlaylist(
        string name,
        ISettingsService? settingsService,
        IMusicPlayerService player,
        IAudioDeviceService deviceService,
        FolderHistoryService? folderHistoryService,
        IFrequentExecutionGuardService frequentExecutionGuardService,
        IMusicSessionRestoreService? sessionRestoreService = null,
        IPlaylistService? playlistService = null)
        : base(name, settingsService, player, folderHistoryService, frequentExecutionGuardService)
    {
        _deviceService = deviceService;
        _playlistService = playlistService;

        // Before the first listing is built, and before the session job has necessarily started: a
        // panel restored from the last session is created while the app is still coming up, and
        // waiting for a background job to push the queue in is what made it draw an empty list first
        // and the saved queue a moment later. Restoring here is idempotent — whichever of the two
        // gets there first does it, the other finds it done.
        sessionRestoreService?.RestoreOnce();

        Player.StateChanged += OnPlayerStateChanged;
        _deviceService.DevicesChanged += OnDevicesChanged;
    }

    protected override string UrlScheme => Container.MUSIC_PLAYLIST;

    /// <summary>True while the listing is narrowed to the tracks matching <see cref="Filter"/>.</summary>
    public bool IsFiltering => Filter is not null && Section.Length == 0;

    /// <summary>
    /// Typing narrows the queue to the tracks that match, rather than tinting the ones that do not.
    /// A queue is a list to find something in — a few hundred rows of an evening's music — and the
    /// row wanted is as likely to be off-screen as on it, which is precisely what dimming cannot
    /// help with. The catalog's search works the same way for the same reason.
    ///
    /// <para>Only the track rows are filtered. The three control folders are how the panel is
    /// operated at all, so they stay put while a filter is on.</para>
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
            Refresh();
        }
    }

    /// <summary>Everything listed is a hit, so nothing is dimmed and the cursor lands on row 0.</summary>
    public override bool IsEntryMatch(IEntry? entry) => true;

    private string Section
    {
        get
        {
            var segments = PathSegments();
            return segments.Length == 0 ? string.Empty : segments[0].ToLowerInvariant();
        }
    }

    /// <summary>
    /// Repaints on a transport change, and rebuilds the rows only when the list or the cursor moved.
    /// Runs on the pump thread; <see cref="ContentModelBase.Update"/> is throttled, and
    /// <c>Entries</c> is a concurrent collection, so both are safe from here.
    /// </summary>
    private void OnPlayerStateChanged(object? sender, EventArgs e)
    {
        if (HasRowStateMoved())
        {
            Refresh();
        }
        else
        {
            Update();
        }
    }

    /// <summary>
    /// A device probe landed on its background task. Rebuilds the rows, since the output row and the
    /// device list both read the probe's result.
    /// </summary>
    // Set by a rescan of the outputs; the result is reported on the status line when the probe lands.
    private bool _rescanPending;

    private void OnDevicesChanged(object? sender, EventArgs e)
    {
        if (_rescanPending && !_deviceService.IsProbing)
        {
            _rescanPending = false;
            SetStatus(string.Format(UiText.Get("Music.ProbeDone", "{0} outputs found."), _deviceService.GetDevices().Count));
        }

        Refresh();
    }

    private bool HasRowStateMoved()
    {
        var state = (Player.Playlist.Version, Player.Playlist.CurrentIndex, Player.State);
        if (state == _renderedState)
        {
            return false;
        }

        _renderedState = state;
        return true;
    }

    public override void Refresh(bool forceRefresh = false)
    {
        _renderedState = (Player.Playlist.Version, Player.Playlist.CurrentIndex, Player.State);

        if (forceRefresh && Section == DevicesSection)
        {
            // Ctrl+R in the output folder means "look for devices again", which is the one refresh
            // on this drive that costs a native probe.
            _deviceService.Refresh();
        }

        List<IEntry> entries = [];
        switch (Section)
        {
            case TransportSection:
                BuildTransportEntries(entries);
                break;
            case VolumeSection:
                BuildVolumeEntries(entries);
                break;
            case DevicesSection:
                BuildDeviceEntries(entries);
                break;
            case PlaylistsSection:
                BuildPlaylistEntries(entries);
                break;
            default:
                BuildRootEntries(entries);
                break;
        }

        Entries.ReplaceAll(entries);
        Update();
    }

    private void BuildRootEntries(List<IEntry> entries)
    {
        entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(TransportSection), UiText.Get("Music.Transport", "[Transport]"))
            .WithValue(StateLabel(Player.State))
            .WithContext(Player.CurrentTrack?.DisplayTitle ?? string.Empty));

        entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(VolumeSection), UiText.Get("Music.VolumeFolder", "[Volume]"))
            .WithValue($"{Player.Volume}%")
            .WithContext(VolumeBar(Player.Volume)));

        entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(DevicesSection), UiText.Get("Music.Output", "[Output]"))
            .WithValue(OutputValue())
            .WithContext(CurrentDeviceName()));

        entries.Add(new MusicEntry(MusicEntryKind.Folder, ChildUrl(PlaylistsSection), UiText.Get("Music.PlaylistsFolder", "[Playlists]")));

        var tracks = Player.Playlist.Tracks;
        var currentIndex = Player.Playlist.CurrentIndex;
        var tokens = FilterTokens();
        for (var index = 0; index < tracks.Count; index++)
        {
            var track = tracks[index];
            if (!Matches(track, tokens))
            {
                continue;
            }

            var isCurrent = index == currentIndex;
            var indicator = isCurrent ? StateGlyph(Player.State) : " ";

            entries.Add(new MusicEntry(
                MusicEntryKind.Track,
                new Url(UrlScheme + Uri.EscapeDataString(track.Path)),
                $"{indicator} {index + 1,3}. {track.DisplayName}")
            {
                Track = track,
                PlaylistIndex = index,
                IsCurrent = isCurrent,
            }
                .WithValue(FormatDuration(track.Duration))
                .WithContext(track.Album));
        }
    }

    /// <summary>
    /// The filter split into words, or empty when nothing is being filtered. Every word has to
    /// appear somewhere in the track for it to be listed, so "beat sgt" finds the same row as
    /// "sgt beat" — a queue is searched by half-remembered fragments, not by prefix.
    /// </summary>
    private string[] FilterTokens() =>
        string.IsNullOrWhiteSpace(Filter)
            ? []
            : Filter.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool Matches(MusicTrack track, string[] tokens)
    {
        if (tokens.Length == 0)
        {
            return true;
        }

        // The file name is in the haystack because an untagged track has nothing else to be found by.
        var haystack = $"{track.Artist} {track.Album} {track.Title} {System.IO.Path.GetFileNameWithoutExtension(track.Path)}";
        return tokens.All(token => haystack.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private void BuildTransportEntries(List<IEntry> entries)
    {
        AddParentEntry(entries);

        AddAction(entries, MusicAction.PlayPause, UiText.Get("Music.PlayPause", "Play / Pause"), StateLabel(Player.State), Player.CurrentTrack?.DisplayName ?? string.Empty);
        AddAction(entries, MusicAction.Stop, UiText.Get("Music.Stop", "Stop"), string.Empty, string.Empty);
        AddAction(entries, MusicAction.Next, UiText.Get("Music.Next", "Next track"), string.Empty, string.Empty);
        AddAction(entries, MusicAction.Previous, UiText.Get("Music.Previous", "Previous track"), string.Empty, string.Empty);
        AddAction(entries, MusicAction.SeekBackward, UiText.Get("Music.Rewind", "Rewind 5s"), FormatDuration(Player.Position), string.Empty);
        AddAction(entries, MusicAction.SeekForward, UiText.Get("Music.Forward", "Forward 5s"), FormatDuration(Player.Duration), string.Empty);
        AddAction(entries, MusicAction.CycleRepeat, UiText.Get("Music.RepeatMode", "Repeat mode"), RepeatLabel(Player.RepeatMode), string.Empty);
        AddAction(entries, MusicAction.ToggleShuffle, UiText.Get("Music.ShuffleLabel", "Shuffle"), OnOff(Player.IsShuffled), string.Empty);
        AddAction(entries, MusicAction.ClearPlaylist, UiText.Get("Music.ClearPlaylist", "Clear the playlist"), $"{Player.Playlist.Count}", string.Empty);
    }

    private void BuildVolumeEntries(List<IEntry> entries)
    {
        AddParentEntry(entries);

        AddAction(entries, MusicAction.VolumeUp, UiText.Get("Music.Louder", "Louder (+5)"), $"{Math.Min(100, Player.Volume + 5)}%", string.Empty);
        AddAction(entries, MusicAction.VolumeDown, UiText.Get("Music.Quieter", "Quieter (-5)"), $"{Math.Max(0, Player.Volume - 5)}%", string.Empty);

        foreach (var level in VolumePresets)
        {
            var isCurrent = level == Player.Volume;
            entries.Add(new MusicEntry(
                MusicEntryKind.Action,
                ActionUrl(MusicAction.SetVolume, level.ToString()),
                $"{(isCurrent ? "•" : " ")} {(level == 0 ? UiText.Get("Music.Mute", "Mute") : string.Format(UiText.Get("Music.SetTo", "Set to {0}%"), level))}")
            {
                Action = MusicAction.SetVolume,
                VolumeLevel = level,
                IsCurrent = isCurrent,
            }
                .WithValue($"{level}%")
                .WithContext(VolumeBar(level)));
        }
    }

    private void BuildDeviceEntries(List<IEntry> entries)
    {
        AddParentEntry(entries);

        AddAction(entries, MusicAction.RescanDevices, UiText.Get("Music.Rescan", "[Rescan devices]"), _deviceService.ActiveBackendName, string.Empty);

        var currentId = Player.DeviceId ?? string.Empty;
        foreach (var device in _deviceService.GetDevices())
        {
            var isCurrent = string.Equals(device.Id, currentId, StringComparison.Ordinal);
            entries.Add(new MusicEntry(
                MusicEntryKind.Device,
                new Url(UrlScheme + DevicesSection + "/" + Uri.EscapeDataString(device.Id)),
                $"{(isCurrent ? "•" : " ")} {device.Name}")
            {
                DeviceId = device.Id,
                IsCurrent = isCurrent,
            }
                .WithValue(device.Backend)
                .WithContext(device.IsDefault ? UiText.Get("Music.Default", "[default]") : string.Empty));
        }

        if (!_deviceService.HasAudioOutput)
        {
            entries.Add(new MusicEntry(
                MusicEntryKind.Action,
                ActionUrl(MusicAction.None, "no-output"),
                "  " + UiText.Get("Music.NoBackend", "No audio backend is available on this machine"))
            {
                Action = MusicAction.None,
            });
        }
    }

    /// <summary>
    /// The saved playlists: a row that saves the queue as a new one, then one row per playlist file in the
    /// playlists folder. Enter on a playlist replaces the queue with it.
    /// </summary>
    private void BuildPlaylistEntries(List<IEntry> entries)
    {
        AddParentEntry(entries);

        AddAction(entries, MusicAction.SaveQueue, UiText.Get("Music.SaveQueue", "Save the queue as a playlist"), string.Empty, string.Empty);

        foreach (var path in _playlistService?.ListPlaylists() ?? [])
        {
            var name = System.IO.Path.GetFileName(path);
            entries.Add(new MusicEntry(MusicEntryKind.Action, ActionUrl(MusicAction.LoadPlaylist, name), "  " + name)
            {
                Action = MusicAction.LoadPlaylist,
                PlaylistPath = path,
            });
        }
    }

    private void AddAction(List<IEntry> entries, MusicAction action, string label, string value, string context)
    {
        entries.Add(new MusicEntry(MusicEntryKind.Action, ActionUrl(action, action.ToString()), "  " + label)
        {
            Action = action,
        }
            .WithValue(value)
            .WithContext(context));
    }

    private Url ActionUrl(MusicAction action, string discriminator) =>
        new(UrlScheme + Section + "/" + Uri.EscapeDataString($"{action}-{discriminator}"));

    public override void Activate(IEntry entry)
    {
        if (entry is not MusicEntry musicEntry)
        {
            return;
        }

        switch (musicEntry.Kind)
        {
            case MusicEntryKind.Track when musicEntry.PlaylistIndex >= 0:
                Player.PlayIndex(musicEntry.PlaylistIndex);
                SetStatus(string.Format(UiText.Get("Music.Playing", "Playing {0}"), musicEntry.Track?.DisplayName));
                break;

            case MusicEntryKind.Device:
                Player.SetDevice(musicEntry.DeviceId);
                SetStatus(string.Format(UiText.Get("Music.OutputSet", "Output: {0}"), musicEntry.DisplayName.Trim(' ', '•')));
                Refresh();
                break;

            case MusicEntryKind.Action:
                RunAction(musicEntry);
                break;
        }
    }

    private void RunAction(MusicEntry entry)
    {
        switch (entry.Action)
        {
            case MusicAction.ClearPlaylist:
                Player.Stop();
                Player.Playlist.Clear();
                SetStatus(UiText.Get("Music.Cleared", "Playlist cleared"));
                break;

            case MusicAction.SetVolume when entry.VolumeLevel >= 0:
                Player.Volume = entry.VolumeLevel;
                SetStatus(string.Format(UiText.Get("Music.Volume", "Volume {0}%"), Player.Volume));
                break;

            case MusicAction.RescanDevices:
                // The probe runs in the background; the list repaints when it lands (OnDevicesChanged).
                _rescanPending = true;
                _deviceService.Refresh();
                SetStatus(UiText.Get("Music.Probing", "Looking for outputs…"));
                break;

            case MusicAction.SaveQueue:
                SaveQueueAsPlaylist();
                break;

            case MusicAction.LoadPlaylist when entry.PlaylistPath is not null:
                LoadPlaylist(entry.PlaylistPath);
                break;

            default:
                Perform(entry.Action);
                break;
        }

        Refresh();
    }

    /// <summary>Removes the row under the cursor from the queue. Only meaningful on a track row.</summary>
    public bool RemoveFromPlaylist(IEntry? entry)
    {
        if (entry is not MusicEntry { Kind: MusicEntryKind.Track, PlaylistIndex: >= 0 } musicEntry
            || !Player.Playlist.RemoveAt(musicEntry.PlaylistIndex))
        {
            return false;
        }

        SetStatus(string.Format(UiText.Get("Music.Removed", "Removed {0}"), musicEntry.Track?.DisplayName));
        Refresh();
        return true;
    }

    /// <summary>Moves the track under the cursor one place up (offset -1) or down (offset 1) in the queue.</summary>
    public bool MoveInPlaylist(IEntry? entry, int offset)
    {
        if (entry is not MusicEntry { Kind: MusicEntryKind.Track, PlaylistIndex: >= 0 } musicEntry
            || !Player.Playlist.Move(musicEntry.PlaylistIndex, offset))
        {
            return false;
        }

        SetStatus(string.Format(UiText.Get("Music.Moved", "Moved {0}"), musicEntry.Track?.DisplayName));
        Refresh();
        return true;
    }

    /// <summary>
    /// Writes the queue to a new playlist file in the playlists folder, named by the time. The write runs
    /// on a background task, so the key handler does not wait on the disk.
    /// </summary>
    private void SaveQueueAsPlaylist()
    {
        if (_playlistService is null)
        {
            return;
        }

        var tracks = Player.Playlist.Tracks.ToList();
        var name = $"queue-{DateTime.Now:yyyyMMdd-HHmmss}.m3u8";
        var path = System.IO.Path.Combine(_playlistService.PlaylistDirectory, name);
        _ = Task.Run(() =>
        {
            try
            {
                _playlistService.Save(path, tracks);
                SetStatus(string.Format(UiText.Get("Music.Saved", "Saved the queue as {0}"), name));
            }
            catch (Exception exception)
            {
                SetStatus(string.Format(UiText.Get("Music.SaveFailed", "Could not save the playlist: {0}"), exception.Message));
            }

            Refresh();
        });
    }

    /// <summary>
    /// Replaces the queue with the tracks of a saved playlist. The file is read on a background task, and
    /// the queue is swapped through the player, which tells every view about it.
    /// </summary>
    private void LoadPlaylist(string path)
    {
        if (_playlistService is null)
        {
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                var tracks = _playlistService.Load(path);
                // The old queue's track must not keep playing under the new one, as Clear does.
                Player.Stop();
                Player.ReplacePlaylist(tracks);
                SetStatus(string.Format(UiText.Get("Music.Loaded", "Loaded {0}: {1} tracks in the queue"), System.IO.Path.GetFileName(path), tracks.Count));
            }
            catch (Exception exception)
            {
                SetStatus(string.Format(UiText.Get("Music.LoadFailed", "Could not load {0}: {1}"), System.IO.Path.GetFileName(path), exception.Message));
            }

            Refresh();
        });
    }

    /// <summary>Appends tracks, skipping ones already queued. Returns how many were actually added.</summary>
    public int AddTracks(IReadOnlyList<MusicTrack> tracks)
    {
        var added = Player.Playlist.AddRange(tracks);
        if (added > 0)
        {
            Refresh();
        }

        return added;
    }

    /// <summary>
    /// Now playing plus a progress bar, sized to whatever the border leaves. The bar is dropped
    /// before the title is, because a truncated title still says what is playing and a two-cell bar
    /// says nothing.
    /// </summary>
    public override string GetHeader(int width)
    {
        var header = IsFiltering
            ? string.Format(UiText.Get("Music.HeaderFiltered", "Playlist \"{0}\" ({1} of {2})"), Filter, MatchCount(), Player.Playlist.Count)
            : string.Format(UiText.Get("Music.Header", "Playlist ({0})"), Player.Playlist.Count);
        var track = Player.CurrentTrack;
        if (track is null)
        {
            // Just the count. With no track loaded there is nothing to say about playback, and the
            // absent glyph, times and progress bar already say it.
            return header.Shrink(width) ?? string.Empty;
        }

        var times = $"{FormatDuration(Player.Position)}/{FormatDuration(Player.Duration)}";
        header = $"{StateGlyph(Player.State)} {track.DisplayName} [{times}] {header}";

        var barWidth = width - header.Length - 3;
        if (barWidth >= 8)
        {
            var fraction = Player.Duration > TimeSpan.Zero
                ? Math.Clamp(Player.Position.TotalSeconds / Player.Duration.TotalSeconds, 0, 1)
                : 0;
            var filled = (int)(barWidth * fraction);
            header += " " + StringHelper.Repeat('█', filled) + StringHelper.Repeat('░', barWidth - filled);
        }

        return header.Shrink(width) ?? string.Empty;
    }

    /// <summary>How many queued tracks the filter lets through.</summary>
    private int MatchCount()
    {
        var tokens = FilterTokens();
        var matches = 0;
        foreach (var track in Player.Playlist.Tracks.Where(track => Matches(track, tokens)))
        {
            matches++;
        }

        return matches;
    }

    public override string GetFooter()
    {
        var footer = string.Join(
            Border.Horizontal,
            IsFiltering ? string.Format(UiText.Get("Music.FooterTracksFiltered", "{0} of {1} tracks"), MatchCount(), Player.Playlist.Count) : string.Format(UiText.Get("Music.FooterTracks", "{0} tracks"), Player.Playlist.Count),
            string.Format(UiText.Get("Music.FooterVol", "Vol {0}%"), Player.Volume),
            string.Format(UiText.Get("Music.FooterRepeat", "Repeat {0}"), RepeatLabel(Player.RepeatMode)),
            string.Format(UiText.Get("Music.FooterShuffle", "Shuffle {0}"), OnOff(Player.IsShuffled)),
            CurrentDeviceName());

        // The key that starts a filter, and the one that ends it — a panel that narrows itself has
        // to say how to get everything back.
        footer += IsFiltering
            ? Border.Horizontal + UiText.Get("Music.FooterEsc", "Esc clears the filter")
            : Border.Horizontal + UiText.Get("Music.FooterAlt", "Alt+<text> filters the queue");

        // The engine's own trouble (a missing codec, a dead device) outranks the panel's chatter.
        if (!string.IsNullOrEmpty(Player.StatusMessage))
        {
            footer += $"{Border.Horizontal}{Player.StatusMessage}";
        }

        // WithStatus spells the filter out again, and the header and the counts have said it twice
        // already by this point.
        if (!IsFiltering)
        {
            return WithStatus(footer);
        }

        return string.IsNullOrEmpty(StatusMessage) ? footer : $"{footer}{Border.Horizontal}{StatusMessage}";
    }

    private string OutputValue()
    {
        if (_deviceService.HasAudioOutput)
        {
            return _deviceService.ActiveBackendName;
        }

        return _deviceService.IsProbing
            ? UiText.Get("Music.Probing", "Looking for outputs…")
            : UiText.Get("Music.None", "none");
    }

    private string CurrentDeviceName()
    {
        var currentId = Player.DeviceId ?? string.Empty;
        var device = _deviceService.GetDevices().FirstOrDefault(d => string.Equals(d.Id, currentId, StringComparison.Ordinal));
        if (device is not null)
        {
            return device.Name;
        }

        return _deviceService.IsProbing
            ? UiText.Get("Music.Probing", "Looking for outputs…")
            : UiText.Get("Music.DefaultOutput", "Default output");
    }

    private static string StateGlyph(PlaybackState state) => state switch
    {
        PlaybackState.Playing => "▶",
        PlaybackState.Paused => "‖",
        _ => "■",
    };

    private static string StateLabel(PlaybackState state) => state switch
    {
        PlaybackState.Playing => UiText.Get("Music.StatePlaying", "playing"),
        PlaybackState.Paused => UiText.Get("Music.StatePaused", "paused"),
        _ => UiText.Get("Music.StateStopped", "stopped"),
    };

    private static string VolumeBar(int volume)
    {
        const int width = 8;
        var filled = (int)Math.Round(width * (Math.Clamp(volume, 0, 100) / 100.0));
        return StringHelper.Repeat('█', filled) + StringHelper.Repeat('░', width - filled);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Player.StateChanged -= OnPlayerStateChanged;
            _deviceService.DevicesChanged -= OnDevicesChanged;
        }

        base.Dispose(disposing);
    }
}
