using System.Text;
using iConsole.Controls.Diff;
using iConsole.Data;
using iConsole.Helper;
using iTerminal.Presentation.Services.Compare;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The two files of Diff/Merge files.</summary>
public enum MergeSide
{
    Left,
    Right,
}

/// <summary>A question the dialog is waiting to have answered; the next key answers it.</summary>
public enum MergePrompt
{
    None,
    SaveLeft,
    SaveRight,
    Discard,
}

/// <summary>
/// Diff/Merge files: two text files side by side, with their lines kept in memory so that a difference can be copied from one
/// file to the other (F5 copies the difference under the cursor from the left file to the right one, F6 the other way), undone
/// (U), and written back (F2 for the left file, Shift+F2 for the right one). Each write asks first, and so does leaving with
/// unsaved changes. The files are read and compared on background tasks.
/// <para>
/// Binary files are refused. The files are read as UTF-8 and written back as UTF-8 without a byte order mark, with the line
/// endings and the final newline each file had. A file the dialog has not changed is not written.
/// </para>
/// </summary>
public sealed class DiffMergeModel(string left, string right) : ObservableModel
{
    private const int MaxUndo = 100;

    private readonly Stack<Snapshot> _undo = new();
    private List<string> _leftLines = [];
    private List<string> _rightLines = [];
    private TextFormat _leftFormat = TextFormat.Plain;
    private TextFormat _rightFormat = TextFormat.Plain;
    private bool _leftDirty;
    private bool _rightDirty;
    private TextDiffResult? _result;
    private IReadOnlyList<DiffRow> _rows = [];
    private Task<(TextFile Left, TextFile Right)?>? _load;
    private Task<TextDiffResult>? _diff;
    private Task? _save;
    private MergeSide? _savingSide;
    private int? _cursorHint;
    private bool _rowsPending;
    private string _summary = "Reading…";
    private int _position;
    private string _status = "Reading…";
    private string _heading = string.Empty;
    private string _rule = string.Empty;
    private int _width = 76;
    private MergePrompt _prompt;
    private bool _closeRequested;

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

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The question waiting for an answer, or <see cref="MergePrompt.None"/>.</summary>
    public MergePrompt Prompt
    {
        get => _prompt;
        private set => Set(ref _prompt, value);
    }

    /// <summary>True once the user has answered yes to leaving with unsaved changes.</summary>
    public bool CloseRequested => _closeRequested;

    public bool HasUnsavedChanges => _leftDirty || _rightDirty;

    /// <summary>The list's width: the heading and the rule follow the divider of the difference list.</summary>
    public int Width
    {
        get => _width;
        set
        {
            if (value > 0 && value != _width)
            {
                _width = value;
                Relayout();
            }
        }
    }

    /// <summary>The footer in the bottom border, fitted to the box's width.</summary>
    public string Footer(int width)
    {
        var text = Prompt switch
        {
            MergePrompt.SaveLeft or MergePrompt.SaveRight or MergePrompt.Discard => " Y:yes  any other key:no ",
            _ => " N/P:next/prev difference  F5:left to right  F6:right to left  U:undo  F2:save left  Shift+F2:save right  Esc:close ",
        };
        return text.FitHints(Math.Max(0, width));
    }

    /// <summary>Starts reading and comparing the two files.</summary>
    public void Start()
    {
        _load = Task.Run(async () =>
        {
            var leftBytes = await File.ReadAllBytesAsync(left);
            var rightBytes = await File.ReadAllBytesAsync(right);
            if (leftBytes.AsSpan().Contains((byte)0) || rightBytes.AsSpan().Contains((byte)0))
            {
                return null;
            }
            return ((TextFile Left, TextFile Right)?)(Parse(leftBytes), Parse(rightBytes));
        });
        Relayout();
    }

    /// <summary>On the idle passes: the results of the reads, the comparisons and the writes, as they land.</summary>
    public void Tick()
    {
        if (_load is { IsCompleted: true } load)
        {
            _load = null;
            if (load.IsFaulted)
            {
                Status = $"Could not read the files: {load.Exception?.GetBaseException().Message}";
                return;
            }
            if (load.Result is not { } files)
            {
                Status = "Binary files cannot be merged.";
                return;
            }
            _leftLines = files.Left.Lines;
            _leftFormat = files.Left.Format;
            _rightLines = files.Right.Lines;
            _rightFormat = files.Right.Format;
            Recompute(null);
        }

        if (_diff is { IsCompleted: true } diff)
        {
            _diff = null;
            if (diff.IsFaulted)
            {
                Status = $"Could not compare: {diff.Exception?.GetBaseException().Message}";
                return;
            }
            _result = diff.Result;
            _rows = _result.Rows;
            _rowsPending = true;
            _summary = _result.Summary();
            _position = 0;
            RefreshStatus();
            Relayout();
        }

        if (_save is { IsCompleted: true } save)
        {
            _save = null;
            var side = _savingSide;
            _savingSide = null;
            if (save.IsFaulted)
            {
                Status = $"Could not save: {save.Exception?.GetBaseException().Message}";
                return;
            }
            if (side is MergeSide.Left)
            {
                _leftDirty = false;
            }
            else if (side is MergeSide.Right)
            {
                _rightDirty = false;
            }
            Status = $"Saved {Path.GetFileName(side is MergeSide.Left ? left : right)}.";
            Relayout();
        }
    }

    /// <summary>The rows to show when they have changed since the last call; the cursor row to put back, when there is one.</summary>
    public bool TakeRows(out IReadOnlyList<DiffRow> rows, out int? cursorRow)
    {
        rows = _rows;
        cursorRow = _cursorHint;
        if (!_rowsPending)
        {
            return false;
        }
        _rowsPending = false;
        _cursorHint = null;
        return true;
    }

    /// <summary>Tells the model where the cursor is among the differences, for the status line (1 based; 0 for none).</summary>
    public void NoteCursor(int position)
    {
        _position = position;
        RefreshStatus();
    }

    /// <summary>
    /// Copies the difference under <paramref name="rowIndex"/> from <paramref name="from"/> to the other file. Returns false when
    /// the row is not a difference.
    /// </summary>
    public bool CopyDifference(int rowIndex, MergeSide from)
    {
        if (_result is null || rowIndex < 0 || rowIndex >= _rows.Count || _rows[rowIndex].Kind == DiffRowKind.Same)
        {
            Status = "No difference under the cursor.";
            return false;
        }

        var start = rowIndex;
        while (start > 0 && _rows[start - 1].Kind != DiffRowKind.Same)
        {
            start--;
        }
        var end = rowIndex;
        while (end < _rows.Count && _rows[end].Kind != DiffRowKind.Same)
        {
            end++;
        }

        var hunk = _rows.Skip(start).Take(end - start).ToList();
        var fromLeft = from == MergeSide.Left;
        Func<DiffRow, int?> sourceNumber = fromLeft ? row => row.LeftNumber : row => row.RightNumber;
        Func<DiffRow, string?> sourceText = fromLeft ? row => row.Left : row => row.Right;
        Func<DiffRow, int?> targetNumber = fromLeft ? row => row.RightNumber : row => row.LeftNumber;
        var target = fromLeft ? _rightLines : _leftLines;

        var incoming = hunk.Where(row => sourceNumber(row) is not null).Select(row => sourceText(row) ?? string.Empty).ToList();
        var count = hunk.Count(row => targetNumber(row) is not null);
        int insertAt;
        if (hunk.FirstOrDefault(row => targetNumber(row) is not null) is { } first)
        {
            insertAt = targetNumber(first)!.Value - 1;
        }
        else if (end < _rows.Count && targetNumber(_rows[end]) is { } next)
        {
            insertAt = next - 1;
        }
        else
        {
            insertAt = target.Count;
        }

        PushUndo();
        target.RemoveRange(insertAt, count);
        target.InsertRange(insertAt, incoming);
        if (fromLeft)
        {
            _rightDirty = true;
        }
        else
        {
            _leftDirty = true;
        }

        Status = $"Copied {incoming.Count} line(s) to the {(fromLeft ? "right" : "left")} file.";
        Recompute(start);
        return true;
    }

    /// <summary>U: the last copy or undo is taken back. Returns false when there is nothing to undo.</summary>
    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            Status = "Nothing to undo.";
            return false;
        }

        var snapshot = _undo.Pop();
        _leftLines = snapshot.Left;
        _rightLines = snapshot.Right;
        _leftDirty = snapshot.LeftDirty;
        _rightDirty = snapshot.RightDirty;
        Recompute(null);
        Status = "Undone.";
        return true;
    }

    /// <summary>F2 and Shift+F2: asks before the file is written. Returns false when the file has no changes to write.</summary>
    public bool RequestSave(MergeSide side)
    {
        if (_save is not null)
        {
            Status = "A save is still running.";
            return false;
        }
        if (side == MergeSide.Left ? !_leftDirty : !_rightDirty)
        {
            Status = $"Nothing to save on the {(side == MergeSide.Left ? "left" : "right")} file.";
            return false;
        }
        var name = Path.GetFileName(side == MergeSide.Left ? left : right);
        Prompt = side == MergeSide.Left ? MergePrompt.SaveLeft : MergePrompt.SaveRight;
        Status = $"Write the merged text to {name}? Y/N";
        return true;
    }

    /// <summary>Esc with unsaved changes: asks before the dialog is closed.</summary>
    public void RequestDiscard()
    {
        Prompt = MergePrompt.Discard;
        Status = "Close and lose the unsaved changes? Y/N";
    }

    /// <summary>Answers the question the dialog is waiting on. Any key other than Y answers no.</summary>
    public void Answer(bool yes)
    {
        var prompt = Prompt;
        Prompt = MergePrompt.None;
        if (!yes)
        {
            Status = "Cancelled.";
            RefreshStatus();
            return;
        }

        switch (prompt)
        {
            case MergePrompt.SaveLeft:
                Write(MergeSide.Left);
                break;
            case MergePrompt.SaveRight:
                Write(MergeSide.Right);
                break;
            case MergePrompt.Discard:
                _closeRequested = true;
                break;
        }
    }

    private void Write(MergeSide side)
    {
        var lines = side == MergeSide.Left ? _leftLines.ToList() : _rightLines.ToList();
        var format = side == MergeSide.Left ? _leftFormat : _rightFormat;
        var path = side == MergeSide.Left ? left : right;
        var text = string.Join(format.LineEnding, lines) + (format.FinalNewline && lines.Count > 0 ? format.LineEnding : string.Empty);
        _savingSide = side;
        Status = $"Saving {Path.GetFileName(path)}…";
        _save = Task.Run(() => File.WriteAllText(path, text, new UTF8Encoding(false)));
    }

    private void Recompute(int? cursorHint)
    {
        _cursorHint = cursorHint;
        var leftSnapshot = _leftLines.ToList();
        var rightSnapshot = _rightLines.ToList();
        _diff = Task.Run(() => TextDiff.Compare(leftSnapshot, rightSnapshot));
    }

    private void PushUndo()
    {
        _undo.Push(new Snapshot(_leftLines.ToList(), _rightLines.ToList(), _leftDirty, _rightDirty));
        if (_undo.Count > MaxUndo)
        {
            var kept = _undo.Take(MaxUndo).Reverse().ToList();
            _undo.Clear();
            foreach (var snapshot in kept)
            {
                _undo.Push(snapshot);
            }
        }
    }

    private void RefreshStatus()
    {
        var position = _position > 0 && _result is { HunkStarts.Count: > 0 } ? $"  ({_position}/{_result.HunkStarts.Count})" : string.Empty;
        var dirty = HasUnsavedChanges ? "  [unsaved]" : string.Empty;
        Status = _summary + position + dirty;
    }

    /// <summary>The heading: each file's address over its half of the list, with the divider where the list's divider is.</summary>
    private void Relayout()
    {
        var column = DiffView.DividerColumn(_width);
        Heading = Fit(Name(left, _leftDirty), column - 1) + "│" + Fit(" " + Name(right, _rightDirty), _width - column - 1);
        Rule = new string('═', _width);
        RefreshStatus();
    }

    private static string Name(string path, bool dirty) => new Url(path).RedactedUrl + (dirty ? " *" : string.Empty);

    private static string Fit(string text, int width) => (text.Shrink(width) ?? string.Empty).ExpandRight(width);

    private static TextFile Parse(byte[] bytes)
    {
        var text = Encoding.UTF8.GetString(bytes);
        var eol = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        var finalNewline = normalized.EndsWith('\n');
        if (normalized.Length == 0)
        {
            return new TextFile([], new TextFormat(eol, false));
        }
        var body = finalNewline ? normalized[..^1] : normalized;
        return new TextFile([.. body.Split('\n')], new TextFormat(eol, finalNewline));
    }

    private sealed record TextFile(List<string> Lines, TextFormat Format);

    private sealed record TextFormat(string LineEnding, bool FinalNewline)
    {
        public static TextFormat Plain { get; } = new("\n", false);
    }

    private sealed record Snapshot(List<string> Left, List<string> Right, bool LeftDirty, bool RightDirty);
}
