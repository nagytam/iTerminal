using System.Text;
using iConsole.Display;
using iConsole.Display;
using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>The grid: printing, scrolling, erasing, editing, the wide-pair repair and resize.</summary>
public sealed partial class TerminalEmulator
{
    /// <summary>One of the two screens. Each has its own grid, scroll region and saved cursor.</summary>
    private sealed class EmulatorBuffer
    {
        public EmulatorBuffer(int columns, int rows)
        {
            Grid = new EmulatorCell[rows][];
            for (var row = 0; row < rows; row++)
            {
                Grid[row] = BlankRow(columns, EmulatorColor.Default);
            }
            Top = 0;
            Bottom = rows - 1;
        }

        /// <summary>The rows, top first. Each row is its own array, so a row that leaves the screen can be kept as it is.</summary>
        public EmulatorCell[][] Grid { get; set; }

        /// <summary>The scroll region's first row, inclusive.</summary>
        public int Top { get; set; }

        /// <summary>The scroll region's last row, inclusive.</summary>
        public int Bottom { get; set; }

        /// <summary>The state saved by DECSC (ESC 7) or CSI s in this buffer.</summary>
        public EmulatorSavedCursor? Saved { get; set; }

        public static EmulatorCell[] BlankRow(int columns, EmulatorColor background)
        {
            var row = new EmulatorCell[columns];
            Array.Fill(row, EmulatorCell.BlankWith(background));
            return row;
        }
    }

    



    private EmulatorCell[] BlankRow() => EmulatorBuffer.BlankRow(Columns, _pen.Background);

    private bool IsFullScreenRegion => _active.Top == 0 && _active.Bottom == Rows - 1;

    /// <summary>Prints one character, which may take two cells, honouring the pending wrap and autowrap.</summary>
    private void PrintRune(Rune rune)
    {
        if (rune.Value < 0x20 || rune.Value == 0x7F) return;

        var printed = MapCharset(rune);
        var cells = TextWidth.ToCells(printed.ToString()).ToArray();
        if (cells.Length == 0 || cells.Length > Columns) return;

        if (_pendingWrap)
        {
            _pendingWrap = false;
            WrapLine();
        }

        if (_column + cells.Length > Columns)
        {
            if (!_autowrap) return;
            WrapLine();
        }

        var row = _active.Grid[_row];
        for (var i = 0; i < cells.Length; i++)
        {
            row[_column + i] = new EmulatorCell(cells[i], _pen.Attributes, _pen.Foreground, _pen.Background);
        }
        RepairRow(row);

        _column += cells.Length;
        if (_column >= Columns)
        {
            _column = Columns - 1;
            _pendingWrap = _autowrap;
        }
    }

    private Rune MapCharset(Rune rune)
    {
        var active = _shiftOut ? _g1 : _g0;
        if (active != EmulatorCharset.Graphics || rune.Value < 0x5F || rune.Value > 0x7E) return rune;
        return new Rune(DecGraphics[rune.Value - 0x5F]);
    }

    private void WrapLine()
    {
        _column = 0;
        LineFeed();
    }

    /// <summary>LF, VT, FF and IND: the cursor goes down, and the region scrolls when it is on the region's bottom row.</summary>
    private void LineFeed()
    {
        _pendingWrap = false;
        if (_row == _active.Bottom)
        {
            ScrollRegionUp(1);
        }
        else if (_row < Rows - 1)
        {
            _row++;
        }
    }

    /// <summary>RI: the cursor goes up, and the region scrolls down when it is on the region's top row.</summary>
    private void ReverseIndex()
    {
        _pendingWrap = false;
        if (_row == _active.Top)
        {
            ScrollRegionDown(1);
        }
        else if (_row > 0)
        {
            _row--;
        }
    }

    /// <summary>Scrolls the region up. A row leaves into the scrollback only from the full primary screen.</summary>
    private void ScrollRegionUp(int count, bool toScrollback = true)
    {
        var buffer = _active;
        var size = buffer.Bottom - buffer.Top + 1;
        count = Math.Clamp(count, 0, size);
        if (count == 0) return;

        if (toScrollback && !_alternateActive && IsFullScreenRegion)
        {
            for (var i = 0; i < count; i++)
            {
                _scrollback.Add(new EmulatorRow(buffer.Grid[buffer.Top + i]));
            }
            while (_scrollback.Count > MaxScrollback)
            {
                _scrollback.RemoveAt(0);
            }
        }

        for (var row = buffer.Top; row <= buffer.Bottom - count; row++)
        {
            buffer.Grid[row] = buffer.Grid[row + count];
        }
        for (var row = buffer.Bottom - count + 1; row <= buffer.Bottom; row++)
        {
            buffer.Grid[row] = BlankRow();
        }
    }

    /// <summary>Scrolls the region down. The rows that leave at the bottom are lost.</summary>
    private void ScrollRegionDown(int count)
    {
        var buffer = _active;
        var size = buffer.Bottom - buffer.Top + 1;
        count = Math.Clamp(count, 0, size);
        if (count == 0) return;

        for (var row = buffer.Bottom; row >= buffer.Top + count; row--)
        {
            buffer.Grid[row] = buffer.Grid[row - count];
        }
        for (var row = buffer.Top; row < buffer.Top + count; row++)
        {
            buffer.Grid[row] = BlankRow();
        }
    }

    /// <summary>Blanks cells <paramref name="from"/> up to, not including, <paramref name="to"/> in one row.</summary>
    private void EraseCells(int rowIndex, int from, int to)
    {
        var row = _active.Grid[rowIndex];
        from = Math.Clamp(from, 0, Columns);
        to = Math.Clamp(to, from, Columns);
        for (var column = from; column < to; column++)
        {
            row[column] = EmulatorCell.BlankWith(_pen.Background);
        }
        RepairRow(row);
    }

    private void EraseRows(int from, int to)
    {
        for (var row = Math.Max(0, from); row <= Math.Min(Rows - 1, to); row++)
        {
            Array.Fill(_active.Grid[row], EmulatorCell.BlankWith(_pen.Background));
            RepairRow(_active.Grid[row]);
        }
    }

    /// <summary>ICH: inserts blanks at the cursor, and the cells pushed past the margin are lost.</summary>
    private void InsertCells(int count)
    {
        var row = _active.Grid[_row];
        count = Math.Clamp(count, 1, Columns - _column);
        for (var column = Columns - 1; column >= _column + count; column--)
        {
            row[column] = row[column - count];
        }
        EraseCellsInRow(row, _column, _column + count);
        _pendingWrap = false;
    }

    /// <summary>DCH: deletes cells at the cursor, shifting the rest of the line left, and fills the end with blanks.</summary>
    private void DeleteCells(int count)
    {
        var row = _active.Grid[_row];
        count = Math.Clamp(count, 1, Columns - _column);
        for (var column = _column; column < Columns - count; column++)
        {
            row[column] = row[column + count];
        }
        EraseCellsInRow(row, Columns - count, Columns);
        _pendingWrap = false;
    }

    private void EraseCellsInRow(EmulatorCell[] row, int from, int to)
    {
        for (var column = from; column < to; column++)
        {
            row[column] = EmulatorCell.BlankWith(_pen.Background);
        }
        RepairRow(row);
    }

    /// <summary>IL: inserts blank lines at the cursor row, within the scroll region. A cursor outside the region does nothing.</summary>
    private void InsertLines(int count)
    {
        if (_row < _active.Top || _row > _active.Bottom) return;
        var saved = (_active.Top, _active.Bottom);
        _active.Top = _row;
        ScrollRegionDown(count);
        (_active.Top, _active.Bottom) = saved;
        _pendingWrap = false;
    }

    /// <summary>DL: deletes lines at the cursor row, within the scroll region. A cursor outside the region does nothing.</summary>
    private void DeleteLines(int count)
    {
        if (_row < _active.Top || _row > _active.Bottom) return;
        var saved = (_active.Top, _active.Bottom);
        _active.Top = _row;
        ScrollRegionUp(count, toScrollback: false);
        (_active.Top, _active.Bottom) = saved;
        _pendingWrap = false;
    }

    /// <summary>
    /// The wide-pair invariant: a wide character is followed by its partner, and a partner follows a wide character.
    /// A cell that breaks it becomes a space, which covers every split an edit can make.
    /// </summary>
    private static void RepairRow(EmulatorCell[] row)
    {
        var index = 0;
        while (index < row.Length)
        {
            var character = row[index].Character;
            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < row.Length && char.IsLowSurrogate(row[index + 1].Character))
                {
                    index += 2;
                    continue;
                }
                row[index] = Blanked(row[index]);
            }
            else if (char.IsLowSurrogate(character) || character == TextWidth.Continuation)
            {
                row[index] = Blanked(row[index]);
            }
            else if (TextWidth.Width(character) == 2)
            {
                if (index + 1 < row.Length && row[index + 1].Character == TextWidth.Continuation)
                {
                    index += 2;
                    continue;
                }
                row[index] = Blanked(row[index]);
            }
            index++;
        }
    }

    private static EmulatorCell Blanked(EmulatorCell cell) =>
        cell with { Character = ' ' };

    /// <summary>Resizes both buffers. Each row keeps its leftmost columns, and the rows are kept from the top.</summary>
    private void ResizeBuffer(EmulatorBuffer buffer, int columns, int rows)
    {
        var grid = new EmulatorCell[rows][];
        for (var row = 0; row < rows; row++)
        {
            grid[row] = EmulatorBuffer.BlankRow(columns, EmulatorColor.Default);
            if (row < buffer.Grid.Length)
            {
                var source = buffer.Grid[row];
                Array.Copy(source, grid[row], Math.Min(source.Length, columns));
            }
            RepairRow(grid[row]);
        }
        buffer.Grid = grid;
        buffer.Top = 0;
        buffer.Bottom = rows - 1;
    }


    private static readonly string DecGraphics =
        " ◆▒␉␌␍␊°±␤␋┘┐┌└┼⎺⎻─⎼⎽├┤┴┬│≤≥π≠£·";
}
