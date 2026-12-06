using System.Text;

using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>The control sequences: CSI, the private modes, the saved cursor, the charset, and the snapshot.</summary>
public sealed partial class TerminalEmulator
{
    private EmulatorBuffer _primary;
    private EmulatorBuffer _alternate;
    private EmulatorBuffer _active;
    private bool _alternateActive;

    /// <summary>The state DECSC saved for the alternate screen by <c>?1049</c>, which is kept apart from the per-buffer saves.</summary>
    private EmulatorSavedCursor? _savedFor1049;

    private int _row;
    private int _column;
    private bool _pendingWrap;
    private EmulatorPen _pen = new(SgrAttribute.None, EmulatorColor.Default, EmulatorColor.Default);
    private bool _originMode;
    private bool _autowrap = true;
    private bool _cursorVisible = true;
    private bool _applicationCursorKeys;
    private readonly StringBuilder _responses = new();
    private EmulatorCharset _g0 = EmulatorCharset.Ascii;
    private EmulatorCharset _g1 = EmulatorCharset.Ascii;
    private bool _shiftOut;

    private void DispatchCsi(char final)
    {
        var text = _csiParameters.ToString();
        if (_csiIgnored || HasOversizedParameter(text)) return;

        if (_csiPrivate == '?')
        {
            if (final is 'h' or 'l')
            {
                foreach (var part in text.Split(';'))
                {
                    var mode = Number(part);
                    if (mode > 0) ApplyPrivateMode(mode, final == 'h');
                }
            }
            return;
        }

        if (_csiPrivate == '>' && final == 'c' && text is "" or "0")
        {
            // Secondary device attributes: a terminal type, a firmware version and no ROM cartridge.
            Reply("\u001b[>0;95;0c");
        }

        if (_csiPrivate != '\0') return;

        switch (final)
        {
            case 'A': MoveCursorVertically(-Argument(text, 0, 1)); break;
            case 'B' or 'e': MoveCursorVertically(Argument(text, 0, 1)); break;
            case 'C' or 'a': _pendingWrap = false; _column = Math.Min(Columns - 1, _column + Argument(text, 0, 1)); break;
            case 'D': _pendingWrap = false; _column = Math.Max(0, _column - Argument(text, 0, 1)); break;
            case 'E': MoveCursorVertically(Argument(text, 0, 1)); _column = 0; break;
            case 'F': MoveCursorVertically(-Argument(text, 0, 1)); _column = 0; break;
            case 'G' or '`': _pendingWrap = false; _column = Math.Clamp(Argument(text, 0, 1) - 1, 0, Columns - 1); break;
            case 'H' or 'f': MoveCursorTo(Argument(text, 0, 1) - 1, Argument(text, 1, 1) - 1); break;
            case 'd': MoveCursorToRow(Argument(text, 0, 1) - 1); break;
            case 's' when text.Length == 0: SaveCursor(); break;
            case 'u' when text.Length == 0: RestoreCursor(); break;
            case 'J': EraseDisplay(Argument(text, 0, 0)); break;
            case 'K': EraseLine(Argument(text, 0, 0)); break;
            case 'X': EraseCells(_row, _column, _column + Argument(text, 0, 1)); _pendingWrap = false; break;
            case '@': InsertCells(Argument(text, 0, 1)); break;
            case 'P': DeleteCells(Argument(text, 0, 1)); break;
            case 'L': InsertLines(Argument(text, 0, 1)); break;
            case 'M': DeleteLines(Argument(text, 0, 1)); break;
            case 'r': SetScrollRegion(text); break;
            case 'S': ScrollRegionUp(Argument(text, 0, 1)); break;
            case 'T': ScrollRegionDown(Argument(text, 0, 1)); break;
            case 'm': ApplySgr(text); break;
            case 'c' when text is "" or "0": Reply("\u001b[?62;22c"); break;
            case 'n' when text == "5": Reply("\u001b[0n"); break;
            case 'n' when text == "6": ReportCursorPosition(); break;
            default:
                // Every other sequence is parsed and ignored, with no state change.
                break;
        }
    }

    /// <summary>Queues the reply to a cursor position request, relative to the top margin in origin mode, as xterm does.</summary>
    private void ReportCursorPosition()
    {
        var row = _row - (_originMode ? _active.Top : 0) + 1;
        Reply($"\u001b[{row};{_column + 1}R");
    }

    private void Reply(string text) => _responses.Append(text);

    /// <summary>
    /// The text a program is waiting for, such as the answer to a cursor position or device attributes query. It must be
    /// written back to the program, in order. Reading it clears it.
    /// </summary>
    public string TakeResponses()
    {
        if (_responses.Length == 0) return string.Empty;
        var text = _responses.ToString();
        _responses.Clear();
        return text;
    }

    /// <summary>A parameter above 65,535 discards the whole sequence.</summary>
    private static bool HasOversizedParameter(string text) =>
        text.Split(';').SelectMany(group => group.Split(':')).Any(part => Number(part) > MaxCsiParameterValue);

    /// <summary>The first number of a parameter, where an empty or unreadable one is 0.</summary>
    private static int Number(string part)
    {
        var colon = part.IndexOf(':');
        var head = colon < 0 ? part : part[..colon];
        return int.TryParse(head, out var value) ? value : 0;
    }

    /// <summary>The parameter at <paramref name="index"/>; a missing one, or a 0, means <paramref name="fallback"/>.</summary>
    private static int Argument(string text, int index, int fallback)
    {
        var parts = text.Split(';');
        if (index >= parts.Length) return fallback;
        var value = Number(parts[index]);
        return value == 0 ? fallback : value;
    }

    private void MoveCursorVertically(int delta)
    {
        _pendingWrap = false;
        var (low, high) = VerticalLimits();
        _row = Math.Clamp(_row + delta, low, high);
    }

    private void MoveCursorTo(int row, int column)
    {
        _pendingWrap = false;
        MoveCursorToRow(row);
        _column = Math.Clamp(column, 0, Columns - 1);
    }

    private void MoveCursorToRow(int row)
    {
        _pendingWrap = false;
        var (low, high) = VerticalLimits();
        _row = Math.Clamp(_originMode ? row + _active.Top : row, low, high);
    }

    /// <summary>With origin mode the rows are the scroll region's; without it, the whole screen's.</summary>
    private (int Low, int High) VerticalLimits() =>
        _originMode ? (_active.Top, _active.Bottom) : (0, Rows - 1);

    private void SetScrollRegion(string text)
    {
        var top = Argument(text, 0, 1) - 1;
        var bottom = Argument(text, 1, Rows) - 1;
        top = Math.Clamp(top, 0, Rows - 1);
        bottom = Math.Clamp(bottom, 0, Rows - 1);
        if (top >= bottom) return;

        _active.Top = top;
        _active.Bottom = bottom;
        MoveCursorTo(0, 0);
    }

    private void EraseDisplay(int mode)
    {
        _pendingWrap = false;
        switch (mode)
        {
            case 0:
                EraseCells(_row, _column, Columns);
                EraseRows(_row + 1, Rows - 1);
                break;
            case 1:
                EraseRows(0, _row - 1);
                EraseCells(_row, 0, _column + 1);
                break;
            case 2:
                EraseRows(0, Rows - 1);
                break;
            case 3:
                EraseRows(0, Rows - 1);
                _scrollback.Clear();
                break;
        }
    }

    private void EraseLine(int mode)
    {
        _pendingWrap = false;
        switch (mode)
        {
            case 0: EraseCells(_row, _column, Columns); break;
            case 1: EraseCells(_row, 0, _column + 1); break;
            case 2: EraseCells(_row, 0, Columns); break;
        }
    }

    private void ApplySgr(string text)
    {
        foreach (var change in AnsiSgr.Parse(text))
        {
            switch (change.Kind)
            {
                case SgrKind.Reset:
                    _pen = new EmulatorPen(SgrAttribute.None, EmulatorColor.Default, EmulatorColor.Default);
                    break;
                case SgrKind.Attribute:
                    var attributes = change.On
                        ? _pen.Attributes | change.Flag
                        : _pen.Attributes & ~change.Flag;
                    _pen = _pen with { Attributes = attributes };
                    break;
                case SgrKind.ForegroundPalette: _pen = _pen with { Foreground = EmulatorColor.Palette(change.Index) }; break;
                case SgrKind.BackgroundPalette: _pen = _pen with { Background = EmulatorColor.Palette(change.Index) }; break;
                case SgrKind.ForegroundDefault: _pen = _pen with { Foreground = EmulatorColor.Default }; break;
                case SgrKind.BackgroundDefault: _pen = _pen with { Background = EmulatorColor.Default }; break;
                case SgrKind.ForegroundRgb: _pen = _pen with { Foreground = EmulatorColor.FromRgb(change.Red, change.Green, change.Blue) }; break;
                case SgrKind.BackgroundRgb: _pen = _pen with { Background = EmulatorColor.FromRgb(change.Red, change.Green, change.Blue) }; break;
            }
        }
    }

    private void ApplyPrivateMode(int mode, bool on)
    {
        switch (mode)
        {
            case 6:
                _originMode = on;
                if (on) MoveCursorTo(0, 0);
                break;
            case 1:
                _applicationCursorKeys = on;
                break;
            case 7:
                _autowrap = on;
                if (!on) _pendingWrap = false;
                break;
            case 25:
                _cursorVisible = on;
                break;
            case 47:
                SwitchBuffer(on);
                break;
            case 1047:
                SwitchBuffer(on);
                ClearBuffer(_alternate);
                break;
            case 1049:
                if (on)
                {
                    _savedFor1049 = Capture();
                    SwitchBuffer(true);
                    ClearBuffer(_alternate);
                }
                else
                {
                    SwitchBuffer(false);
                    if (_savedFor1049 is { } saved) Restore(saved);
                }
                break;
        }
    }

    private void SwitchBuffer(bool alternate)
    {
        _alternateActive = alternate;
        _active = alternate ? _alternate : _primary;
        _pendingWrap = false;
    }

    private static void ClearBuffer(EmulatorBuffer buffer)
    {
        foreach (var row in buffer.Grid)
        {
            Array.Fill(row, EmulatorCell.Blank);
        }
    }

    private void SaveCursor() => _active.Saved = Capture();

    private void RestoreCursor()
    {
        if (_active.Saved is { } saved) Restore(saved);
    }

    private EmulatorSavedCursor Capture() =>
        new(_row, _column, _pendingWrap, _pen, _originMode, _g0, _g1, _shiftOut);

    private void Restore(EmulatorSavedCursor saved)
    {
        _row = Math.Clamp(saved.Row, 0, Rows - 1);
        _column = Math.Clamp(saved.Column, 0, Columns - 1);
        _pendingWrap = saved.PendingWrap;
        _pen = saved.Pen;
        _originMode = saved.OriginMode;
        _g0 = saved.G0;
        _g1 = saved.G1;
        _shiftOut = saved.ShiftOut;
    }

    /// <summary>ESC ( and ESC ): only DEC special graphics and ASCII are designated. Any other set is ignored.</summary>
    private void DesignateCharset(char designator, bool isG1)
    {
        var charset = designator switch
        {
            '0' => EmulatorCharset.Graphics,
            'B' => EmulatorCharset.Ascii,
            _ => (EmulatorCharset?)null,
        };
        if (charset is not { } set) return;

        if (isG1) _g1 = set;
        else _g0 = set;
    }

    /// <summary>Resizes both buffers. The cursor and the saved cursors are clamped to the new size.</summary>
    public void Resize(int columns, int rows)
    {
        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);
        ResizeBuffer(_primary, columns, rows);
        ResizeBuffer(_alternate, columns, rows);
        Columns = columns;
        Rows = rows;
        _active = _alternateActive ? _alternate : _primary;
        _row = Math.Clamp(_row, 0, rows - 1);
        _column = Math.Clamp(_column, 0, columns - 1);
        _pendingWrap = false;
        _primary.Saved = ClampSaved(_primary.Saved);
        _alternate.Saved = ClampSaved(_alternate.Saved);
        _savedFor1049 = ClampSaved(_savedFor1049);
    }

    private EmulatorSavedCursor? ClampSaved(EmulatorSavedCursor? saved) =>
        saved is { } value
            ? value with { Row = Math.Clamp(value.Row, 0, Rows - 1), Column = Math.Clamp(value.Column, 0, Columns - 1) }
            : null;

    /// <summary>A value-comparable copy of the emulator's state. See the Snapshot section of the spec.</summary>
    public TerminalEmulatorState Snapshot()
    {
        var grid = new EmulatorRow[_active.Grid.Length];
        for (var row = 0; row < grid.Length; row++)
        {
            grid[row] = new EmulatorRow((EmulatorCell[])_active.Grid[row].Clone());
        }

        return new TerminalEmulatorState(
            grid,
            _row,
            _column,
            _cursorVisible,
            _pen,
            _pendingWrap,
            _active.Saved,
            _active.Top,
            _active.Bottom,
            _g0,
            _g1,
            _shiftOut,
            _heldHighSurrogate,
            _originMode,
            _autowrap,
            _alternateActive,
            _scrollback.Count);
    }
}
