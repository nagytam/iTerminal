using System.Text;
using iConsole.Data;
using iTerminal.Application.Services.Streams;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A stream or attribute in the list.</summary>
public sealed record StreamRow(StreamItem Item)
{
    public override string ToString() => $"{Item.Name,-40} {Item.Size,10:N0} B";
}

/// <summary>
/// Security > Streams: the NTFS alternate data streams (Windows) or extended attributes (Linux, macOS) of the file or folder under the
/// cursor (<see cref="IStreamAttributeService"/>), with a preview of the one under the cursor: as text when its bytes are UTF-8 without
/// control characters, as hex otherwise, and H switches. Del removes one after a y; there is no recycle bin behind it. R reads the list
/// again. Every call runs on a background task, and a preview that answers a row the cursor has left is dropped.
/// </summary>
public sealed class StreamsModel(IStreamAttributeService service, string path) : ObservableModel
{
    private const int PreviewBytes = 4096;

    private IReadOnlyList<StreamRow> _rows = [];
    private StreamRow? _current;
    private IReadOnlyList<string> _preview = [];
    private string _status = "Reading…";
    private Task<StreamListing>? _listing;
    private Task<StreamData>? _reading;
    private StreamRow? _readingRow;
    private StreamRow? _shownRow;
    private StreamData? _data;
    private bool? _forceHex;
    private Task<StreamResult>? _deleting;
    private StreamRow? _pendingDelete;
    private bool _keepStatus;

    public string Heading => $"{service.Kind} of {Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar))}";

    public IReadOnlyList<StreamRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public StreamRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public IReadOnlyList<string> Preview
    {
        get => _preview;
        private set => Set(ref _preview, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingDelete is not null;

    public static string Footer => "H text/hex  Del remove  R read again  Esc close";

    public void Read()
    {
        if (!_keepStatus)
        {
            Status = "Reading…";
        }
        _listing = Task.Run(() => service.ListAsync(path));
    }

    public void ToggleHex()
    {
        if (_data is null)
        {
            return;
        }
        _forceHex = !(_forceHex ?? IsBinary(_data.Bytes));
        ShowPreview();
    }

    public void AskDelete()
    {
        if (_current is not { } row)
        {
            return;
        }
        _pendingDelete = row;
        Status = $"Remove {row.Item.Name}? It cannot be brought back. (y/n)";
    }

    public void Answer(bool yes)
    {
        var row = _pendingDelete;
        _pendingDelete = null;
        if (yes && row is not null)
        {
            Status = $"Removing {row.Item.Name}…";
            _deleting = Task.Run(() => service.DeleteAsync(path, row.Item.Name));
        }
        else
        {
            Status = "Kept.";
        }
    }

    /// <summary>On the idle passes: the list, the deletion's answer, and the preview of the row under the cursor.</summary>
    public void Tick()
    {
        if (_listing is { IsCompleted: true } listing)
        {
            _listing = null;
            var result = listing.IsFaulted ? new StreamListing([], listing.Exception?.GetBaseException().Message) : listing.Result;
            var at = _current;
            Rows = [.. result.Items.Select(item => new StreamRow(item))];
            Current = (at is null ? null : _rows.FirstOrDefault(row => row.Item.Name == at.Item.Name)) ?? _rows.FirstOrDefault();
            if (!_keepStatus)
            {
                Status = result.Failure ?? (_rows.Count == 0 ? $"This has no {service.Kind.ToLowerInvariant()}." : $"{_rows.Count} {service.Kind.ToLowerInvariant()}.");
            }
            _keepStatus = false;
            _shownRow = null;
            if (_current is null)
            {
                _data = null;
                Preview = [];
            }
        }
        if (_deleting is { IsCompleted: true } deleting)
        {
            _deleting = null;
            Status = deleting.IsFaulted ? deleting.Exception?.GetBaseException().Message ?? "Failed." : deleting.Result.Message;
            _keepStatus = true;
            Read();
        }
        if (_reading is { IsCompleted: true } reading)
        {
            _reading = null;
            if (ReferenceEquals(_readingRow, _current))
            {
                _data = reading.IsFaulted ? new StreamData([], 0, reading.Exception?.GetBaseException().Message) : reading.Result;
                _shownRow = _readingRow;
                ShowPreview();
            }
        }
        if (_reading is null && _listing is null && _current is { } row && !ReferenceEquals(row, _shownRow))
        {
            _readingRow = row;
            _forceHex = null;
            _reading = Task.Run(() => service.ReadAsync(path, row.Item.Name, PreviewBytes));
        }
    }

    private void ShowPreview()
    {
        if (_data is not { } data)
        {
            return;
        }
        if (data.Failure is { } failure)
        {
            Preview = [failure];
            return;
        }
        var hex = _forceHex ?? IsBinary(data.Bytes);
        var lines = hex ? HexLines(data.Bytes) : Encoding.UTF8.GetString(data.Bytes).Replace("\r\n", "\n").Split('\n');
        Preview = [$"── {(hex ? "hex" : "text")}{(data.IsTruncated ? $", the first {data.Bytes.Length:N0} of {data.TotalSize:N0} bytes" : string.Empty)} ──", .. lines];
    }

    /// <summary>Text when the bytes are valid UTF-8 without control characters (tab and line ends aside).</summary>
    public static bool IsBinary(byte[] bytes)
    {
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return true;
        }
        return text.Any(c => char.IsControl(c) && c is not '\t' and not '\r' and not '\n');
    }

    public static IReadOnlyList<string> HexLines(byte[] bytes)
    {
        var lines = new List<string>();
        for (var offset = 0; offset < bytes.Length; offset += 16)
        {
            var chunk = bytes.AsSpan(offset, Math.Min(16, bytes.Length - offset));
            var hex = string.Join(' ', chunk.ToArray().Select(b => b.ToString("x2")));
            var ascii = new string([.. chunk.ToArray().Select(b => b is >= 0x20 and < 0x7f ? (char)b : '.')]);
            lines.Add($"{offset:x8}  {hex,-47}  {ascii}");
        }
        return lines;
    }
}
