using iConsole.Data;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the side-by-side diff, laid out for the width the list has.</summary>
public sealed record DiffLine(int Index, DiffRow Row, int Column, bool IsHex = false)
{
    public override string ToString()
    {
        var mark = Row.Kind switch
        {
            DiffRowKind.Same => ' ',
            DiffRowKind.LeftOnly => '<',
            DiffRowKind.RightOnly => '>',
            _ => '|',
        };
        return $"{Side(Row.LeftNumber, Row.Left)} {mark} {Side(Row.RightNumber, Row.Right)}";
    }

    private string Side(int? number, string? text)
    {
        var cell = number is null ? string.Empty : IsHex ? $"{number:x5} {text}" : $"{number,5} {text?.Replace('\t', ' ')}";
        return cell.Length > Column ? cell[..Column] : cell.PadRight(Column);
    }
}

/// <summary>
/// Command > Compare files: two text files side by side (<see cref="TextDiff"/>), the left panel's against the right one's, or two files marked in one
/// panel. The files are read and compared on a background task. N and P jump to the next and the previous difference; W ignores white
/// space, C ignores case. Binary files are shown as hex, eight bytes a row with their text beside them, and the rows that differ marked; the
/// first 256 KB of each are laid out, and the status line counts the differing bytes of the whole files.
/// </summary>
public sealed class FileDiffModel(string left, string right) : ObservableModel
{
    private IReadOnlyList<DiffLine> _rows = [];
    private DiffLine? _current;
    private TextDiffResult? _result;
    private Task<TextDiffResult?>? _work;
    private string _status = "Comparing…";
    private bool _ignoreWhitespace;
    private bool _ignoreCase;
    private bool _hex;
    private int _width = 76;
    private bool _binary;
    private string _binarySummary = string.Empty;

    /// <summary>The bytes of each binary file laid out as rows; the comparison itself covers the whole files.</summary>
    public const int HexLimit = 256 * 1024;

    /// <summary>The bytes a hex row holds.</summary>
    public const int HexRowBytes = 8;

    public string Heading => $"{left}  <->  {right}";

    public IReadOnlyList<DiffLine> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public DiffLine? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The list's width: each side takes half, less the marker in the middle.</summary>
    public int Width
    {
        get => _width;
        set
        {
            if (value > 0 && value != _width)
            {
                _width = value;
                Layout();
            }
        }
    }

    public static string Footer => "N/P next/previous  W spaces  C case  F4 hex  Esc close";

    public void Start()
    {
        var options = new TextDiffOptions(_ignoreWhitespace, _ignoreCase);
        Status = "Comparing…";
        _work = Task.Run(async () =>
        {
            var leftBytes = await File.ReadAllBytesAsync(left);
            var rightBytes = await File.ReadAllBytesAsync(right);
            if (_hex || leftBytes.AsSpan().Contains((byte)0) || rightBytes.AsSpan().Contains((byte)0))
            {
                _binary = true;
                return CompareBytes(leftBytes, rightBytes);
            }
            _binary = false;
            return TextDiff.Compare(Lines(leftBytes), Lines(rightBytes), options);
        });
    }

    /// <summary>On the idle passes: the rows, once the comparison is done.</summary>
    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        if (work.IsFaulted)
        {
            Status = $"Could not compare: {work.Exception?.GetBaseException().Message}";
            return;
        }
        _result = work.Result;
        if (_result is null || _result.Rows.Count == 0)
        {
            Rows = [];
            Status = "Both files are empty.";
            return;
        }
        Layout();
        Status = _binary ? _binarySummary : _result.Summary() + Options();
        Jump(next: true);
    }

    /// <summary>The next (or the previous) run of differing rows, after (or before) the cursor.</summary>
    public void Jump(bool next)
    {
        if (_result is null || _result.HunkStarts.Count == 0)
        {
            return;
        }
        var at = _current?.Index ?? -1;
        int? target = next
            ? _result.HunkStarts.Where(start => start > at).Cast<int?>().FirstOrDefault()
            : _result.HunkStarts.Where(start => start < at).Cast<int?>().LastOrDefault();
        if (target is { } index)
        {
            Current = _rows[index];
        }
    }

    /// <summary>F4: text files as hex too, and back.</summary>
    public void ToggleHex()
    {
        _hex = !_hex;
        Start();
    }

    public void ToggleWhitespace()
    {
        _ignoreWhitespace = !_ignoreWhitespace;
        Start();
    }

    public void ToggleCase()
    {
        _ignoreCase = !_ignoreCase;
        Start();
    }

    private string Options() =>
        (_ignoreWhitespace ? "  [ignoring spaces]" : string.Empty) + (_ignoreCase ? "  [ignoring case]" : string.Empty);

    private void Layout()
    {
        if (_result is null)
        {
            return;
        }
        var column = Math.Max(8, (_width - 3) / 2);
        var at = _current?.Index ?? 0;
        Rows = [.. _result.Rows.Select((row, index) => new DiffLine(index, row, column, _binary))];
        Current = _rows.Count == 0 ? null : _rows[Math.Min(at, _rows.Count - 1)];
    }

    /// <summary>
    /// The two files as hex rows side by side: a row whose bytes differ is Changed, one only a longer file has is LeftOnly or RightOnly.
    /// The differing bytes of the whole files are counted for the status line.
    /// </summary>
    private TextDiffResult CompareBytes(byte[] leftBytes, byte[] rightBytes)
    {
        var longest = Math.Max(leftBytes.Length, rightBytes.Length);
        long differing = 0;
        long first = -1;
        for (var i = 0; i < longest; i++)
        {
            if (i >= leftBytes.Length || i >= rightBytes.Length || leftBytes[i] != rightBytes[i])
            {
                differing++;
                if (first < 0)
                {
                    first = i;
                }
            }
        }
        var shown = Math.Min(longest, HexLimit);
        var rows = new List<DiffRow>((shown + HexRowBytes - 1) / HexRowBytes);
        for (var offset = 0; offset < shown; offset += HexRowBytes)
        {
            var leftChunk = Chunk(leftBytes, offset);
            var rightChunk = Chunk(rightBytes, offset);
            var kind = leftChunk is null ? DiffRowKind.RightOnly
                : rightChunk is null ? DiffRowKind.LeftOnly
                : leftChunk.AsSpan().SequenceEqual(rightChunk) ? DiffRowKind.Same : DiffRowKind.Changed;
            rows.Add(new DiffRow(kind, leftChunk is null ? null : offset, leftChunk is null ? null : Hex(leftChunk),
                rightChunk is null ? null : offset, rightChunk is null ? null : Hex(rightChunk)));
        }
        _binarySummary = differing == 0
            ? $"Binary files, {leftBytes.Length:N0} bytes: they are identical."
            : $"Binary files: {differing:N0} bytes differ, the first at 0x{first:x}"
              + (leftBytes.Length != rightBytes.Length ? $"; {leftBytes.Length:N0} against {rightBytes.Length:N0} bytes" : string.Empty)
              + (longest > HexLimit ? $"; the first {HexLimit / 1024} KB are shown." : ".");
        return new TextDiffResult(rows, false);
    }

    private static byte[]? Chunk(byte[] bytes, int offset) =>
        offset >= bytes.Length ? null : bytes[offset..Math.Min(bytes.Length, offset + HexRowBytes)];

    private static string Hex(byte[] chunk) =>
        // Two bytes a group: "0011 2233 4455 6677", so a row fits half an 80-column screen with its text.
        string.Join(' ', chunk.Chunk(2).Select(pair => string.Concat(pair.Select(b => b.ToString("x2"))))).PadRight(HexRowBytes / 2 * 5 - 1)
        + " " + new string([.. chunk.Select(b => b is >= 0x20 and < 0x7f ? (char)b : '.')]);

    private static string[] Lines(byte[] bytes) =>
        System.Text.Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
}
