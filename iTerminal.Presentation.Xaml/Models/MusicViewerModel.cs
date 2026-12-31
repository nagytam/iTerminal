using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// F3 on a music file: its tags, and playing it through the shared player. Space plays or pauses, Enter starts over, Left and Right seek,
/// + and - change the volume, M mutes, S stops this file, E edits the tags.
/// </summary>
public sealed class MusicViewerModel : ObservableModel
{
    public const string Footer = "Space play  Left/Right seek  +/- volume  M mute  S stop  E tags  Esc close";

    private readonly IMusicPlayerService _player;
    private readonly IMusicMetadataService _metadataService;
    private MusicFileMetadata _metadata = MusicFileMetadata.Empty;
    private Task<MusicFileMetadata>? _read;
    private IReadOnlyList<string> _tags = [];
    private string _status = "Reading the file…";
    private string _playback = string.Empty;
    private string _progress = string.Empty;

    public MusicViewerModel(IMusicPlayerService player, IMusicMetadataService metadataService, string path)
    {
        _player = player;
        _metadataService = metadataService;
        FilePath = path;
        Reload();
    }

    public string FilePath { get; }

    public IReadOnlyList<string> Tags
    {
        get => _tags;
        private set
        {
            _tags = value;
            OnPropertyChanged(nameof(Tags));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public string Playback { get => _playback; private set => Set(ref _playback, value); }

    public string Progress { get => _progress; private set => Set(ref _progress, value); }

    public void ToggleMute() => _player.IsMuted = !_player.IsMuted;

    private bool IsCued => string.Equals(_player.CurrentTrack?.Path, FilePath, StringComparison.OrdinalIgnoreCase);

    public void Reload() => _read = Task.Run(() => _metadataService.ReadAsync(FilePath));

    public void Play()
    {
        if (_read is not null)
        {
            Status = "Still reading the file…";
            return;
        }
        if (!_metadata.CanPlay)
        {
            Status = _metadataService.IsMusicFile(FilePath)
                ? $"Playing {_metadata.Format} files needs ffmpeg on PATH."
                : "This file is not an audio format the player knows.";
            return;
        }
        var index = IndexInPlaylist();
        if (index < 0)
        {
            _player.Playlist.Add(_metadata.ToTrack());
            index = IndexInPlaylist();
        }
        if (index < 0)
        {
            Status = "The file could not be queued.";
            return;
        }
        _player.PlayIndex(index);
    }

    private int IndexInPlaylist()
    {
        var tracks = _player.Playlist.Tracks;
        for (var index = 0; index < tracks.Count; index++)
        {
            if (string.Equals(tracks[index].Path, FilePath, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }
        return -1;
    }

    public void TogglePlayPause()
    {
        if (IsCued)
        {
            _player.TogglePlayPause();
        }
        else
        {
            Play();
        }
    }

    public void Seek(TimeSpan offset)
    {
        if (IsCued)
        {
            _player.SeekRelative(offset);
        }
        else
        {
            Status = "Seeking needs this file playing — Space plays it.";
        }
    }

    /// <summary>Only this file's playback: the player is shared with the music panels.</summary>
    public void Stop()
    {
        if (IsCued)
        {
            _player.Stop();
        }
        else
        {
            Status = "This file is not playing.";
        }
    }

    public void ChangeVolume(int delta) => _player.Volume += delta;

    public void Tick(int width = 0)
    {
        if (_read is { IsCompleted: true } read)
        {
            _read = null;
            _metadata = read.IsCompletedSuccessfully
                ? read.Result
                : MusicFileMetadata.Empty with { Path = FilePath, Error = read.Exception?.GetBaseException().Message ?? "Cancelled." };
            var tags = _metadata.TagSet.Tags;
            Tags = tags.Count == 0
                ? [_metadata.Error.Length > 0 ? _metadata.Error : "This file carries no tags."]
                : [.. tags.Select(tag => $"{tag.Name,-20} {tag.Value}")];
            Status = $"{Path.GetFileName(FilePath)}  {_metadata.Format}";
        }
        var (position, duration) = IsCued ? (_player.Position, _player.Duration) : (TimeSpan.Zero, _metadata.Duration);
        Playback = $"{(IsCued ? _player.State.ToString() : "Stopped")}  volume {_player.Volume}{(_player.IsMuted ? " (muted)" : string.Empty)}";
        Progress = ProgressText.Line(position, duration, width);
    }
}
