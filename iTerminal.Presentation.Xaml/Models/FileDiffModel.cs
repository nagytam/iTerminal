using iConsole.Data;
using iConsole.Helper;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// A row of the side-by-side diff, laid out for the width the list has. The divider between the two columns is drawn on every row, as the
/// original draws it; a changed row is told apart by its text, and a row only one file has is blank on the other side.
/// </summary>
public sealed record DiffLine(int Index, DiffRow Row, int Column, bool IsHex = false)
{
    public override string ToString() => $"{Side(Row.LeftNumber, Row.Left)}│{Side(Row.RightNumber, Row.Right)}";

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
/// first 256 KB of each are laid out, and the status line counts the differing bytes of the whole files. The heading names the two files by
/// their file:/// addresses, as the original's does, and the status and the footer are the original's wording.
/// </summary>
public sealed class FileDiffModel(string left, string right) : ObservableModel
{
    private IReadOnlyList<DiffLine> _rows = [];
    private DiffLine? _current;
    private TextDiffResult? _result;
    private Task<TextDiffResult?>? _work;
    private string _status = "Reading…";
    private string _heading = string.Empty;
    private string _rule = string.Empty;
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

    public string Heading
    {
        get => _heading;
        private set => Set(ref _heading, value);
    }

    /// <summary>The rule under the heading, across the width of the list.</summary>
    public string Rule
    {
        get => _rule;
        private set => Set(ref _rule, value);
    }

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

    /// <summary>The list's width: each side takes half, less the divider in the middle.</summary>
    public int Width
    {
        get => _width;
        set
        {
            if (value > 0 && value != _width)
            {
                _width = value;
                Relayout();
                Layout();
            }
        }
    }

    /// <summary>The footer in the bottom border, as the original's dialog draws it, fitted to the box's width.</summary>
    public string Footer(int width)
    {
        var hexView = _hex || _binary;
        var toggle = _binary ? string.Empty : _hex ? "  F4:text" : "  F4:hex";
        var text = hexView
            ? $" N/P:next/prev difference{toggle}  ↑↓ PgUp PgDn wheel  Esc:close "
            : $" N/P:next/prev difference  W:whitespace  C:case{toggle}  ↑↓ PgUp PgDn wheel ←→:scroll  Esc:close ";
        return text.FitHints(Math.Max(0, width));
    }

    public void Start()
    {
        Relayout();
        var options = new TextDiffOptions(_ignoreWhitespace, _ignoreCase);
        Status = "Reading…";
        _work = Task.Run(async () =>
        {
            var leftBytes = await File.ReadAllBytesAsync(left);
            var rightBytes = await File.ReadAllBytesAsync(right);
            _binary = leftBytes.AsSpan().Contains((byte)0) || rightBytes.AsSpan().Contains((byte)0);
            if (_hex || _binary)
            {
                return CompareBytes(leftBytes, rightBytes);
            }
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
        Jump(next: true);
        RefreshStatus();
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
            RefreshStatus();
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

    /// <summary>
    /// The status line as the original's: the summary, the number of the difference the cursor is on, and the options in force. A binary
    /// file is shown as hex and says so.
    /// </summary>
    private void RefreshStatus()
    {
        if (_result is null)
        {
            return;
        }
        var hunks = _result.HunkStarts.Count;
        var at = _current?.Index ?? -1;
        var position = hunks > 0 ? $"  ({Math.Max(1, _result.HunkStarts.Count(start => start <= at))}/{hunks})" : string.Empty;
        var options = _binary || _hex
            ? " [hex]"
            : (_ignoreWhitespace ? " [ignore whitespace]" : string.Empty) + (_ignoreCase ? " [ignore case]" : string.Empty);
        Status = (_binary ? _binarySummary : _result.Summary()) + position + options;
    }

    /// <summary>The column the divider between the two files sits in, for a list of <paramref name="width"/> columns.</summary>
    public static int DividerColumn(int width) => Math.Max(8, (width - 1) / 2);

    private void Layout()
    {
        if (_result is null)
        {
            return;
        }
        var column = DividerColumn(_width);
        var at = _current?.Index ?? 0;
        Rows = [.. _result.Rows.Select((row, index) => new DiffLine(index, row, column, _binary))];
        Current = _rows.Count == 0 ? null : _rows[Math.Min(at, _rows.Count - 1)];
    }

    /// <summary>
    /// The heading and the rule, for the width the list has: each file's address over its column, with the divider where the rows' divider is,
    /// and the rule across the box. The heading is one column narrower than the box's inner width (the margin takes the first column, and the
    /// left address starts after it, as the original's does); the right address has a space before it, as the original's has.
    /// </summary>
    private void Relayout()
    {
        var column = DividerColumn(_width);
        Heading = Fit(Address(left), column - 1) + "│" + Fit(" " + Address(right), _width - column - 1);
        Rule = new string('═', _width);
    }

    private static string Address(string path) => new Url(path).FullUrl;

    private static string Fit(string text, int width) => (text.Shrink(width) ?? string.Empty).ExpandRight(width);

    /// <summary>
    /// The two files as hex rows side by side: a row whose bytes differ is Changed, one only a longer file has is LeftOnly or RightOnly.
    /// The differing bytes of the whole files are counted, and the places they lie in, for the status line.
    /// </summary>
    private TextDiffResult CompareBytes(byte[] leftBytes, byte[] rightBytes)
    {
        var longest = Math.Max(leftBytes.Length, rightBytes.Length);
        long differing = 0;
        long places = 0;
        var previousDiffers = false;
        for (var i = 0; i < longest; i++)
        {
            var differs = i >= leftBytes.Length || i >= rightBytes.Length || leftBytes[i] != rightBytes[i];
            if (differs)
            {
                differing++;
                if (!previousDiffers)
                {
                    places++;
                }
            }
            previousDiffers = differs;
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
            ? "Binary files — identical, byte for byte."
            : $"Binary files — they differ ({leftBytes.Length:N0} and {rightBytes.Length:N0} bytes): {differing:N0} bytes in {places:N0} place(s). Shift+F12 shows their checksums."
              + (longest > HexLimit ? $" The first {HexLimit / 1024} KB are shown." : string.Empty);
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
