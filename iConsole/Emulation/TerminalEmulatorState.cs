using iConsole.Helper;

namespace iConsole.Emulation;

/// <summary>
/// A value-comparable copy of the emulator's state, taken by <see cref="TerminalEmulator.Snapshot"/>. Two snapshots are
/// equal when every part of the active screen and its modes is equal. The title and the scrollback rows are not part of
/// the comparison; the scrollback is compared by its row count.
/// </summary>
public sealed class TerminalEmulatorState : IEquatable<TerminalEmulatorState>
{
    public TerminalEmulatorState(
        EmulatorRow[] grid,
        int cursorRow,
        int cursorColumn,
        bool cursorVisible,
        EmulatorPen pen,
        bool pendingWrap,
        EmulatorSavedCursor? savedCursor,
        int scrollTop,
        int scrollBottom,
        EmulatorCharset g0,
        EmulatorCharset g1,
        bool shiftOut,
        char? heldHighSurrogate,
        bool originMode,
        bool autowrap,
        bool alternateBuffer,
        int scrollbackRows)
    {
        Grid = grid;
        CursorRow = cursorRow;
        CursorColumn = cursorColumn;
        CursorVisible = cursorVisible;
        Pen = pen;
        PendingWrap = pendingWrap;
        SavedCursor = savedCursor;
        ScrollTop = scrollTop;
        ScrollBottom = scrollBottom;
        G0 = g0;
        G1 = g1;
        ShiftOut = shiftOut;
        HeldHighSurrogate = heldHighSurrogate;
        OriginMode = originMode;
        Autowrap = autowrap;
        AlternateBuffer = alternateBuffer;
        ScrollbackRows = scrollbackRows;
    }

    public EmulatorRow[] Grid { get; }
    public int CursorRow { get; }
    public int CursorColumn { get; }
    public bool CursorVisible { get; }
    public EmulatorPen Pen { get; }
    public bool PendingWrap { get; }
    public EmulatorSavedCursor? SavedCursor { get; }
    public int ScrollTop { get; }
    public int ScrollBottom { get; }
    public EmulatorCharset G0 { get; }
    public EmulatorCharset G1 { get; }
    public bool ShiftOut { get; }
    public char? HeldHighSurrogate { get; }
    public bool OriginMode { get; }
    public bool Autowrap { get; }
    public bool AlternateBuffer { get; }
    public int ScrollbackRows { get; }

    public bool Equals(TerminalEmulatorState? other)
    {
        if (other is null || Grid.Length != other.Grid.Length) return false;
        for (var row = 0; row < Grid.Length; row++)
        {
            if (!Grid[row].Equals(other.Grid[row])) return false;
        }

        return CursorRow == other.CursorRow
            && CursorColumn == other.CursorColumn
            && CursorVisible == other.CursorVisible
            && Pen.Equals(other.Pen)
            && PendingWrap == other.PendingWrap
            && Nullable.Equals(SavedCursor, other.SavedCursor)
            && ScrollTop == other.ScrollTop
            && ScrollBottom == other.ScrollBottom
            && G0 == other.G0
            && G1 == other.G1
            && ShiftOut == other.ShiftOut
            && HeldHighSurrogate == other.HeldHighSurrogate
            && OriginMode == other.OriginMode
            && Autowrap == other.Autowrap
            && AlternateBuffer == other.AlternateBuffer
            && ScrollbackRows == other.ScrollbackRows;
    }

    public override bool Equals(object? obj) => obj is TerminalEmulatorState other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Grid.Length);
        hash.Add(CursorRow);
        hash.Add(CursorColumn);
        hash.Add(AlternateBuffer);
        hash.Add(ScrollbackRows);
        return hash.ToHashCode();
    }
}
