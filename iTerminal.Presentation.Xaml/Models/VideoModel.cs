using iTerminal.Application.Games;
using iTerminal.Application.Media.Video;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data.Music;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>F3 on a video: plays it in characters, with its sound. Space pauses, Left and Right seek, Home starts over, + and - change the volume, M mutes, S stops, C switches the colour.</summary>
public sealed class VideoModel : ObservableModel, IDisposable
{
    public const string Footer = "Space play/pause  Left/Right seek  Home start  S stop  +/- volume  M mute  C colour  Esc close";

    private readonly IVideoDecoderFactory _decoders;
    private readonly string _path;
    private IReadOnlyList<GameCell[]> _cells = [];
    private string _status = "Opening…";
    private AsciiColorMode _mode = AsciiColorMode.Color;
    private VideoPlayer? _player;
    private Task<VideoPlayer>? _open;
    private long _shown = -1;
    private (int Columns, int Rows) _area;
    private bool _closed;
    private readonly IMusicPlayerService? _music;
    private readonly Func<VideoSoundtrack?>? _openSoundtrack;
    private VideoSoundtrack? _soundtrack;
    private string _progress = string.Empty;
    private bool _muted;
    private bool _wasRunning;

    /// <param name="decoders">The picture.</param>
    /// <param name="path">The video file.</param>
    /// <param name="music">The shared player: it gives the volume, and it is paused when the video's sound starts.</param>
    /// <param name="openSoundtrack">The sound, or null for a silent viewer.</param>
    public VideoModel(IVideoDecoderFactory decoders, string path, IMusicPlayerService? music = null, Func<VideoSoundtrack?>? openSoundtrack = null)
    {
        _music = music;
        _openSoundtrack = openSoundtrack;
        _decoders = decoders;
        _path = path;
        PlayPause = new ActionCommand("Play", TogglePlayPause);
        StopPlaying = new ActionCommand("Stop", Stop);
        Back = new ActionCommand("-5s", () => Seek(TimeSpan.FromSeconds(-5)));
        Forward = new ActionCommand("+5s", () => Seek(TimeSpan.FromSeconds(5)));
        FromStart = new ActionCommand("Start", Restart);
        Colour = new ActionCommand("Colour", ToggleColour);
    }

    public iConsole.Commands.ICommand PlayPause { get; }

    public iConsole.Commands.ICommand StopPlaying { get; }

    public iConsole.Commands.ICommand Back { get; }

    public iConsole.Commands.ICommand Forward { get; }

    public iConsole.Commands.ICommand FromStart { get; }

    public iConsole.Commands.ICommand Colour { get; }

    public IReadOnlyList<GameCell[]> Cells
    {
        get => _cells;
        private set
        {
            _cells = value;
            OnPropertyChanged(nameof(Cells));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public string Progress { get => _progress; private set => Set(ref _progress, value); }

    public void ToggleMute() => _muted = !_muted;

    public void ChangeVolume(int delta)
    {
        if (_music is not null)
        {
            _music.Volume += delta;
        }
    }

    public void TogglePlayPause() => _player?.TogglePlayPause();

    public void Stop() => _player?.Stop();

    public void Seek(TimeSpan offset) => _player?.SeekBy(offset);

    public void Restart() => _player?.SeekTo(TimeSpan.Zero);

    public void ToggleColour()
    {
        _mode = _mode == AsciiColorMode.Color ? AsciiColorMode.Mono : AsciiColorMode.Color;
        _shown = -1;
    }

    public void Tick(int columns, int rows)
    {
        if (columns <= 0 || rows <= 0 || _closed)
        {
            return;
        }
        if (_player is null && _open is null)
        {
            _area = (columns, rows);
            _open = Task.Run(() =>
            {
                if (!_decoders.IsAvailable)
                {
                    throw new InvalidOperationException(FfmpegVideoDecoderFactory.MissingMessage);
                }
                var player = new VideoPlayer(_decoders.Create(_path));
                var (width, height) = AsciiArt.Fit(player.Info.AspectRatio, columns, rows);
                player.Start(width, height);
                player.Play();
                return player;
            });
        }
        if (_open is { IsCompleted: true } opened)
        {
            _open = null;
            if (opened.IsCompletedSuccessfully)
            {
                _player = opened.Result;
                _soundtrack = _openSoundtrack?.Invoke();
            }
            else
            {
                Status = opened.Exception?.GetBaseException().Message ?? "Cancelled.";
                // Nothing to retry: an empty area stops the next tick from opening it again.
                _closed = true;
            }
        }
        if (_player is not { } playing)
        {
            return;
        }
        if (_area != (columns, rows))
        {
            _area = (columns, rows);
            var (width, height) = AsciiArt.Fit(playing.Info.AspectRatio, columns, rows);
            playing.Resize(width, height);
        }
        FollowSound(playing);
        Status = playing.Error.Length > 0
            ? playing.Error
            : $"{Path.GetFileName(_path)}  {playing.State}{SoundStatus()}";
        Progress = ProgressText.Line(playing.Position, playing.Duration, columns);
        if (playing.Frame is { } frame && playing.FrameVersion != _shown)
        {
            _shown = playing.FrameVersion;
            Cells = PictureCells.From(frame, _mode, columns, rows);
        }
    }

    private void FollowSound(VideoPlayer playing)
    {
        if (_soundtrack is not { } sound)
        {
            return;
        }

        var (running, position, generation) = playing.Clock;
        if (running && !_wasRunning && _music?.State == PlaybackState.Playing)
        {
            _music.Pause();
        }

        _wasRunning = running;
        sound.Volume = _muted || _music?.IsMuted == true ? 0 : _music?.Volume ?? 100;
        sound.Follow(running, position, generation);
    }

    private string SoundStatus() => _soundtrack switch
    {
        null or { IsUnavailable: true } => "  no sound",
        _ when _muted || _music?.IsMuted == true => "  muted",
        _ => $"  volume {_music?.Volume ?? 100}",
    };

    public void Dispose()
    {
        _closed = true;
        _soundtrack?.Dispose();
        _soundtrack = null;
        _player?.Dispose();
        _player = null;
        _ = _open?.ContinueWith(task =>
        {
            if (task.IsCompletedSuccessfully)
            {
                task.Result.Dispose();
            }
        }, TaskScheduler.Default);
        _open = null;
    }
}
