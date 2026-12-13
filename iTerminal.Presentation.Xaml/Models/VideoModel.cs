using iTerminal.Application.Games;
using iTerminal.Application.Media.Video;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>F3 on a video: plays it in characters, without sound. Space pauses, Left and Right seek, Home starts over, S stops, C switches the colour.</summary>
public sealed class VideoModel : ObservableModel, IDisposable
{
    public const string Footer = "Space play/pause  Left/Right seek  Home start  S stop  C colour  Esc close";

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

    public VideoModel(IVideoDecoderFactory decoders, string path)
    {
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
        Status = playing.Error.Length > 0
            ? playing.Error
            : $"{Path.GetFileName(_path)}  {playing.State}  {playing.Position:mm\\:ss} / {playing.Duration:mm\\:ss}";
        if (playing.Frame is { } frame && playing.FrameVersion != _shown)
        {
            _shown = playing.FrameVersion;
            Cells = PictureCells.From(frame, _mode, columns, rows);
        }
    }

    public void Dispose()
    {
        _closed = true;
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
