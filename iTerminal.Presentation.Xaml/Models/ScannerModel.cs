using System.Globalization;
using iTerminal.Application.Services.Scanning;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A scanner of the machine.</summary>
public sealed record ScannerRow(ScannerDevice Device)
{
    public override string ToString() => Device.Name;
}

/// <summary>
/// Ctrl+Shift+I: scans a page or a feeder's stack, previews it and saves the pages as PNG or JPEG in the active panel's folder. Every
/// call to the scanner runs on its own task; no file is ever overwritten.
/// </summary>
public sealed class ScannerModel : ObservableModel, IDisposable
{
    public const string Footer = "S scan  D source  +/- dpi  C colour  F format  [ ] page  W save";

    private const int PreviewWidth = 30;
    private const int PreviewHeight = 10;

    private readonly IScanService _service;
    private readonly string _folder;
    private readonly DateTime _now;
    private ScanOptions _options = ScanOptions.Default;
    private ScanFileFormat _format = ScanFileFormat.Png;
    private IReadOnlyList<ScannerRow> _scanners = [];
    private ScannerRow? _current;
    private IReadOnlyList<ScanPage> _pages = [];
    private IReadOnlyList<string> _preview = [];
    private int _page;
    private string _status = "Looking for scanners…";
    private CancellationTokenSource? _cancellation;
    private Task<ScannerListing>? _listing;
    private Task<ScanResult>? _scan;
    private Task<string>? _save;

    public ScannerModel(IScanService service, string folder, DateTime now)
    {
        _service = service;
        _folder = folder;
        _now = now;
        Refresh();
    }

    public IReadOnlyList<ScannerRow> Scanners
    {
        get => _scanners;
        private set
        {
            _scanners = value;
            OnPropertyChanged(nameof(Scanners));
        }
    }

    public ScannerRow? Current { get => _current; set => Set(ref _current, value); }

    public IReadOnlyList<string> Preview
    {
        get => _preview;
        private set
        {
            _preview = value;
            OnPropertyChanged(nameof(Preview));
        }
    }

    public string Settings =>
        $"{_options.Source}  {_options.Dpi} dpi  {_options.ColorMode}  {_format}" + (_pages.Count > 0 ? $"   page {_page + 1}/{_pages.Count}" : string.Empty);

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsScanning => _scan is not null;

    public void Refresh()
    {
        if (_scan is null)
        {
            _listing = Task.Run(() => _service.ListScannersAsync());
        }
    }

    public void ToggleSource() => Change(_options with { Source = _options.Source == ScanSource.Flatbed ? ScanSource.Feeder : ScanSource.Flatbed });

    public void StepResolution(int step)
    {
        var at = Math.Clamp(Array.IndexOf(ScanOptions.Resolutions, _options.Dpi) + step, 0, ScanOptions.Resolutions.Length - 1);
        Change(_options with { Dpi = ScanOptions.Resolutions[at] });
    }

    public void NextColorMode() => Change(_options with { ColorMode = (ScanColorMode)(((int)_options.ColorMode + 1) % 3) });

    public void NextFormat()
    {
        _format = _format == ScanFileFormat.Png ? ScanFileFormat.Jpeg : ScanFileFormat.Png;
        OnPropertyChanged(nameof(Settings));
    }

    public void StepPage(int step)
    {
        if (_pages.Count > 0)
        {
            _page = Math.Clamp(_page + step, 0, _pages.Count - 1);
            OnPropertyChanged(nameof(Settings));
            Preview = Render(_pages[_page]);
        }
    }

    public void Scan()
    {
        if (_scan is not null || _current?.Device is not { } device)
        {
            return;
        }
        _cancellation?.Dispose();
        _cancellation = new CancellationTokenSource();
        var (options, token) = (_options, _cancellation.Token);
        Status = $"Scanning on {device.Name}…";
        _scan = Task.Run(() => _service.ScanAsync(device, options, token));
    }

    public void Stop() => _cancellation?.Cancel();

    public void Save()
    {
        if (_pages.Count == 0 || _save is not null)
        {
            Status = _pages.Count == 0 ? "Scan something first." : Status;
            return;
        }
        var (pages, format) = (_pages, _format);
        var extension = format == ScanFileFormat.Png ? ".png" : ".jpg";
        Status = "Saving…";
        _save = Task.Run(async () =>
        {
            var stem = "scan-" + _now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var free = stem;
            for (var copy = 2; Names(free, pages.Count, extension).Any(File.Exists); copy++)
            {
                free = $"{stem}-{copy}";
            }
            var names = Names(free, pages.Count, extension);
            for (var i = 0; i < pages.Count; i++)
            {
                var saved = await _service.SaveAsync(pages[i], names[i], format);
                if (!saved.Success)
                {
                    return saved.Message;
                }
            }
            return $"Saved {Path.GetFileName(names[0])}{(names.Count > 1 ? $" and {names.Count - 1} more" : string.Empty)}.";
        });
    }

    public void Tick()
    {
        if (_listing is { IsCompleted: true } listed)
        {
            _listing = null;
            if (listed.IsFaulted || !listed.Result.IsSupported || listed.Result.Failure is not null)
            {
                Status = listed.IsFaulted ? listed.Exception!.GetBaseException().Message : listed.Result.Failure ?? "Scanning is not supported on this system.";
                return;
            }
            Scanners = [.. listed.Result.Scanners.Select(device => new ScannerRow(device))];
            _current = Scanners.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
            Status = Scanners.Count == 0 ? "No scanner was found." : "Press S to scan.";
        }
        if (_scan is { IsCompleted: true } scanned)
        {
            _scan = null;
            if (!scanned.IsCompletedSuccessfully)
            {
                Status = scanned.IsCanceled ? "The scan was cancelled." : scanned.Exception!.GetBaseException().Message;
                return;
            }
            Status = scanned.Result.Message;
            if (scanned.Result.Success)
            {
                _pages = scanned.Result.Pages;
                _page = 0;
                StepPage(0);
            }
        }
        if (_save is { IsCompleted: true } saved)
        {
            _save = null;
            Status = saved.IsFaulted ? saved.Exception!.GetBaseException().Message : saved.Result;
        }
    }

    public void Dispose()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    private void Change(ScanOptions options)
    {
        _options = options;
        OnPropertyChanged(nameof(Settings));
    }

    private List<string> Names(string stem, int count, string extension) =>
        [.. Enumerable.Range(1, count).Select(number => Path.Combine(_folder, count == 1 ? stem + extension : $"{stem}-{number}{extension}"))];

    /// <summary>The page as shades of characters, its proportions kept: a character is about twice as tall as wide.</summary>
    private static List<string> Render(ScanPage page)
    {
        using var bitmap = SkiaSharp.SKBitmap.Decode(page.Encoded);
        if (bitmap is null || bitmap.Width == 0 || bitmap.Height == 0)
        {
            return ["(no preview)"];
        }
        var scale = Math.Min((double)PreviewWidth / bitmap.Width, PreviewHeight * 2.0 / bitmap.Height);
        var width = Math.Max(1, (int)(bitmap.Width * scale));
        var height = Math.Max(1, (int)(bitmap.Height * scale / 2));
        const string Shades = "█▓▒░ ";
        var lines = new List<string>(height);
        for (var row = 0; row < height; row++)
        {
            var text = new char[width];
            for (var column = 0; column < width; column++)
            {
                var pixel = bitmap.GetPixel(column * bitmap.Width / width, row * bitmap.Height / height);
                var light = (0.299 * pixel.Red) + (0.587 * pixel.Green) + (0.114 * pixel.Blue);
                text[column] = Shades[Math.Min(Shades.Length - 1, (int)(light * Shades.Length / 256))];
            }
            lines.Add(new string(text));
        }
        return lines;
    }
}
