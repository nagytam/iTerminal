using iConsole.Graphics;
using iTerminal.Application.Games;
using iTerminal.Application.Media.Video;
using iTerminal.Application.Services.Images;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// F3 on a picture: drawn in characters. Left and Right show the previous and next picture of the folder, R and L turn it, H and V mirror
/// it, C switches the colour and I shows what the file says about itself. Decoding runs on a background task.
/// </summary>
public sealed class PictureModel : ObservableModel
{
    public const string Footer = "Left/Right other  R/L turn  H/V mirror  C colour  I info  E edit  Esc close";

    private (string Data, int Columns, int Rows)? _sixel;

    private readonly IVideoDecoderFactory _decoders;
    private IReadOnlyList<GameCell[]> _cells = [];
    private string _status = string.Empty;
    private PictureOrientation _orientation = PictureOrientation.None;
    private AsciiColorMode _mode = AsciiColorMode.Color;
    private VideoFrame? _picture;
    private Task<(VideoFrame Picture, VideoInfo Info, (string, int, int)? Bitmap)>? _load;
    private Task<IReadOnlyList<ImageInfoField>>? _information;
    private IReadOnlyList<ImageInfoField> _fields = [];
    private Task<IReadOnlyList<string>> _folder;
    private (int Columns, int Rows) _area;
    private bool _stale = true;
    private bool _showInformation;
    private int _scroll;
    private int _step;
    private string _path;

    public PictureModel(IVideoDecoderFactory decoders, string path)
    {
        _decoders = decoders;
        _path = path;
        _folder = Task.Run(() => PictureFolder.PicturesBeside(path));
        ReadInformation();
    }

    public string FilePath => _path;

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

    /// <summary>The picture as a Sixel bitmap, on a terminal that draws them; null while the information is shown.</summary>
    public (string Data, int Columns, int Rows)? Bitmap => _showInformation ? null : _sixel;

    /// <summary>The four texts the file keeps about itself, or null for a file they cannot be written into.</summary>
    public ImageMetadataEdit? Editable => ImageMetadataWriter.CanWrite(_path) ? ImageMetadataEdit.From(_fields) : null;

    /// <summary>Reads the file again, after it was written.</summary>
    public void Reload()
    {
        _stale = true;
        ReadInformation();
    }

    public void Step(int step) => _step = step;

    public void Turn(Func<PictureOrientation, PictureOrientation> turn)
    {
        _orientation = turn(_orientation);
        _stale = true;
    }

    public void ToggleColour()
    {
        _mode = _mode == AsciiColorMode.Color ? AsciiColorMode.Mono : AsciiColorMode.Color;
        // A bitmap holds its colours, so it is made again.
        _stale = TerminalGraphics.Current.IsSixelSupported || _stale;
        Show();
    }

    public void ToggleInformation()
    {
        _showInformation = !_showInformation;
        _scroll = 0;
        Show();
    }

    public void Scroll(int lines)
    {
        _scroll = Math.Clamp(_scroll + lines, 0, Math.Max(0, _fields.Count - 1));
        Show();
    }

    public void Tick(int columns, int rows)
    {
        if (_area != (columns, rows))
        {
            _area = (columns, rows);
            _stale = true;
        }
        if (_step != 0 && _folder.IsCompleted)
        {
            var pictures = _folder.IsCompletedSuccessfully ? _folder.Result : [];
            var at = PictureFolder.IndexOf(pictures, _path);
            if (pictures.Count > 1 && at >= 0)
            {
                _path = pictures[(at + _step + pictures.Count) % pictures.Count];
                _orientation = PictureOrientation.None;
                _scroll = 0;
                _fields = [];
                _stale = true;
                ReadInformation();
            }
            _step = 0;
        }
        if (_information is { IsCompleted: true } information)
        {
            _information = null;
            _fields = information.IsCompletedSuccessfully ? information.Result : [];
            Show();
        }
        if (_load is { IsCompleted: true } loaded)
        {
            _load = null;
            if (loaded.IsCompletedSuccessfully)
            {
                var (picture, info, bitmap) = loaded.Result;
                _picture = picture;
                _sixel = bitmap;
                Status = $"{Path.GetFileName(_path)}  {info.Width}×{info.Height}";
            }
            else
            {
                _picture = null;
                _sixel = null;
                Status = loaded.Exception?.GetBaseException().Message ?? "Cancelled.";
            }
            Show();
        }
        if (_stale && _load is null && columns > 0 && rows > 0)
        {
            _stale = false;
            var (path, orientation, mode) = (_path, _orientation, _mode);
            Status = $"Reading {Path.GetFileName(path)}…";
            _load = Task.Run(() => Load(path, orientation, mode, columns, rows));
        }
    }

    private (VideoFrame, VideoInfo, (string, int, int)?) Load(string path, PictureOrientation orientation, AsciiColorMode mode,
        int areaColumns, int areaRows)
    {
        var bitmap = TerminalGraphics.Current.IsSixelSupported ? Encode(path, orientation, mode, areaColumns, areaRows) : null;
        using var decoder = _decoders.Create(path);
        var aspect = decoder.Info.AspectRatio;
        var (columns, rows) = AsciiArt.Fit(orientation.SwapsAxes && aspect > 0 ? 1 / aspect : aspect, areaColumns, areaRows);
        // The picture is decoded before it is turned, so a quarter turn asks for the box transposed.
        var (width, height) = orientation.SwapsAxes ? (rows, columns) : (columns, rows);
        decoder.Open(TimeSpan.Zero, width, height);
        var rgb = new byte[width * height * 3];
        if (!decoder.ReadFrame(rgb))
        {
            throw new InvalidOperationException("No picture could be decoded from this file.");
        }
        return (new VideoFrame(orientation.Apply(rgb, width, height), columns, rows, TimeSpan.Zero), decoder.Info, bitmap);
    }

    private (string, int, int)? Encode(string path, PictureOrientation orientation, AsciiColorMode mode, int areaColumns, int areaRows)
    {
        using var decoder = _decoders.Create(path);
        var aspect = decoder.Info.AspectRatio;
        var fit = TerminalGraphics.Current.Fit(orientation.SwapsAxes && aspect > 0 ? 1 / aspect : aspect, areaColumns, areaRows);
        var (width, height) = orientation.SwapsAxes ? (fit.PixelHeight, fit.PixelWidth) : (fit.PixelWidth, fit.PixelHeight);
        decoder.Open(TimeSpan.Zero, width, height);
        var rgb = new byte[width * height * 3];
        if (!decoder.ReadFrame(rgb))
        {
            return null;
        }
        var turned = orientation.Apply(rgb, width, height);
        if (mode == AsciiColorMode.Mono)
        {
            for (var i = 0; i + 2 < turned.Length; i += 3)
            {
                var luma = (byte)((turned[i] * 299 + turned[i + 1] * 587 + turned[i + 2] * 114) / 1000);
                (turned[i], turned[i + 1], turned[i + 2]) = (luma, luma, luma);
            }
        }
        return (SixelEncoder.Encode(turned, fit.PixelWidth, fit.PixelHeight), fit.Columns, fit.Rows);
    }

    private void ReadInformation()
    {
        var path = _path;
        _information = Task.Run(() => ImageInfoReader.ReadFile(path));
    }

    private void Show()
    {
        if (_showInformation)
        {
            Cells = [.. _fields.Skip(_scroll).Select(field => new[] { new GameCell($"{field.Name,-24} {field.Value}", null, null, false) })];
        }
        else
        {
            // Under a bitmap the cells are left blank.
            Cells = _picture is null || _sixel is not null ? [] : PictureCells.From(_picture, _mode, _area.Columns, _area.Rows);
        }
    }
}
