using iConsole.Data;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the side-by-side diff, laid out for the width the list has.</summary>
public sealed record DiffLine(int Index, DiffRow Row, int Column)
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
        var cell = number is null ? string.Empty : $"{number,5} {text?.Replace('\t', ' ')}";
        return cell.Length > Column ? cell[..Column] : cell.PadRight(Column);
    }
}

/// <summary>
/// Command > Compare files: two text files side by side (<see cref="TextDiff"/>), the left panel's against the right one's, or two files marked in one
/// panel. The files are read and compared on a background task. N and P jump to the next and the previous difference; W ignores white
/// space, C ignores case. Binary files are only said to be identical or not.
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
    private int _width = 76;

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

    public static string Footer => "N next  P previous difference  W ignore spaces  C ignore case  Esc close";

    public void Start()
    {
        var options = new TextDiffOptions(_ignoreWhitespace, _ignoreCase);
        Status = "Comparing…";
        _work = Task.Run(async () =>
        {
            var leftBytes = await File.ReadAllBytesAsync(left);
            var rightBytes = await File.ReadAllBytesAsync(right);
            if (leftBytes.AsSpan().Contains((byte)0) || rightBytes.AsSpan().Contains((byte)0))
            {
                return leftBytes.AsSpan().SequenceEqual(rightBytes) ? null : new TextDiffResult([], false);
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
            Status = _result is null ? "Binary files: they are identical." : "Binary files: they differ.";
            return;
        }
        Layout();
        Status = _result.Summary() + Options();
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
        Rows = [.. _result.Rows.Select((row, index) => new DiffLine(index, row, column))];
        Current = _rows.Count == 0 ? null : _rows[Math.Min(at, _rows.Count - 1)];
    }

    private static string[] Lines(byte[] bytes) =>
        System.Text.Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
}
