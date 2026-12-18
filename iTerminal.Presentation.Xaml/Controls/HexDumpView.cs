using System.Text;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Localization;
using iConsole.Model;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The bytes of a file as a hex dump, in the layout of the original's hex view:
/// <code>
/// 00000000  48 65 6C 6C 6F 2C 20 57  6F 72 6C 64 21 0A 00 00  |Hello, World!...|
/// </code>
/// Read-only (the viewer), the cursor is a row: Up and Down move it by row, and <see cref="ShowOffset"/> puts it on the row of a byte.
/// Editable (the editor), the cursor is a byte: a hex digit replaces the high nibble of the byte under it, the next digit the low one,
/// and the cursor then moves on. Only bytes are overwritten, so the length never changes. Arrows move by byte and by row; Home and End
/// go to the ends of the row, Ctrl+Home and Ctrl+End to the ends of the file.
/// </summary>
public sealed class HexDumpView : Control
{
    private const int BytesPerRowDefault = 16;
    private const int WheelRows = 3;
    private const string HexDigits = "0123456789ABCDEF";

    private byte[] _data = [];
    private long _cursor;
    private bool _lowNibble;

    public HexDumpView(IThemeService themeService) : base(themeService)
    {
        ScrollableModel = new ScrollableModel();
        CanFocus = true;
    }

    /// <summary>Raised when a byte changes value. Retyping the same value is not an edit.</summary>
    public event EventHandler? Edited;

    /// <summary>
    /// Asked before each change: when it answers true the bytes are shown but not typed over. The editor passes the text editor's
    /// read-only state, so the hex view and the text view stay read-only together.
    /// </summary>
    public Func<bool>? ReadOnlyCheck { get; set; }

    /// <summary>True when the bytes can be typed over (the editor); false for a read-only dump (the viewer).</summary>
    public bool Editable { get; set; }

    /// <summary>Bytes per row. The layout and the hex column positions follow it.</summary>
    public int BytesPerRow { get; } = BytesPerRowDefault;

    public ScrollableModel ScrollableModel { get; }

    /// <summary>The bytes as the control holds them; an edit changes them in place.</summary>
    public byte[] Bytes => _data;

    /// <summary>The size of the dump in bytes.</summary>
    public long Length => _data.Length;

    /// <summary>The offset of the byte under the cursor, or 0 for an empty dump.</summary>
    public long CursorOffset => _data.Length == 0 ? 0 : Math.Min(_cursor, _data.Length - 1);

    /// <summary>Shows <paramref name="bytes"/> from the start, with the cursor on the first byte in its high nibble.</summary>
    public void Load(byte[] bytes)
    {
        _data = bytes ?? [];
        _cursor = 0;
        _lowNibble = false;
        ScrollableModel.CursorPosition.Y = 0;
        ScrollableModel.ScrollPosition.Y = 0;
        ScrollableModel.ScrollableSize = new Size(ViewSize.Width, RowCount);
        StateHasChanged();
    }

    /// <summary>
    /// Puts the cursor on byte <paramref name="offset"/> and scrolls so its row sits a third of the way down the view. An offset past
    /// the end goes to the last byte; an empty dump has nothing to go to.
    /// </summary>
    public void ShowOffset(long offset)
    {
        if (_data.Length == 0)
        {
            return;
        }

        _lowNibble = false;
        _cursor = Math.Clamp(offset, 0, _data.Length - 1);
        long row = _cursor / BytesPerRow;
        int visibleRows = Math.Max(1, (int)ViewSize.Height);
        long maxScroll = Math.Max(0, RowCount - visibleRows);
        ScrollableModel.CursorPosition.Y = row;
        ScrollableModel.ScrollPosition.Y = Math.Clamp(row - visibleRows / 3, 0, maxScroll);
        StateHasChanged();
    }

    private int RowCount => _data.Length == 0 ? 0 : (_data.Length + BytesPerRow - 1) / BytesPerRow;

    /// <summary>The column where byte <paramref name="index"/> of a row is drawn: the offset, then the hex pairs with a gap after the first half.</summary>
    public static int HexColumn(int index, int bytesPerRow) =>
        10 + 3 * index + (index >= bytesPerRow / 2 ? 1 : 0);

    /// <summary>The column where the ASCII rendering of byte <paramref name="index"/> of a row is drawn.</summary>
    public static int AsciiColumn(int index, int bytesPerRow) =>
        HexColumn(bytesPerRow - 1, bytesPerRow) + 5 + index;

    /// <summary>A hex digit typed as a value 0 to 15; false for any other character.</summary>
    public static bool TryHexValue(char c, out int value)
    {
        value = c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            >= 'A' and <= 'F' => c - 'A' + 10,
            _ => -1,
        };
        return value >= 0;
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        ScrollableModel.ViewSize = ViewSize;
        ScrollableModel.ScrollableSize = new Size(ViewSize.Width, RowCount);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || !IsEnabled || _data.Length == 0)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        if (Editable && !keyEvent.Alt && !keyEvent.Control && TryHexValue(keyEvent.KeyChar, out int value))
        {
            TypeDigit(value);
            return true;
        }

        if (keyEvent.Alt)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        int row = BytesPerRow;
        long page = row * Math.Max(1, (int)ViewSize.Height);
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.LeftArrow when Editable:
                MoveTo(CursorOffset - 1);
                return true;
            case ConsoleKey.RightArrow when Editable:
                MoveTo(CursorOffset + 1);
                return true;
            case ConsoleKey.UpArrow:
                MoveTo(CursorOffset - row);
                return true;
            case ConsoleKey.DownArrow:
                MoveTo(CursorOffset + row);
                return true;
            case ConsoleKey.PageUp:
                MoveTo(CursorOffset - page);
                return true;
            case ConsoleKey.PageDown:
                MoveTo(CursorOffset + page);
                return true;
            case ConsoleKey.Home when keyEvent.Control || !Editable:
                MoveTo(0);
                return true;
            case ConsoleKey.End when keyEvent.Control || !Editable:
                MoveTo(_data.Length - 1);
                return true;
            case ConsoleKey.Home:
                MoveTo(CursorOffset - CursorOffset % row);
                return true;
            case ConsoleKey.End:
                MoveTo(Math.Min(CursorOffset - CursorOffset % row + row - 1, _data.Length - 1));
                return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>A click moves the cursor to its row and keeps the column; the wheel moves it three rows.</summary>
    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        bool isHandled = await base.HandleMouseEventAsync(mouseEvent);
        long relativeX = mouseEvent.Position.X - AbsolutePosition.X;
        long relativeY = mouseEvent.Position.Y - AbsolutePosition.Y;
        if (!IsEnabled || RowCount == 0 || relativeX < 0 || relativeX >= ViewSize.Width || relativeY < 0 || relativeY >= ViewSize.Height)
        {
            return isHandled;
        }

        if (mouseEvent.WheelDelta != 0)
        {
            long target = CursorOffset / BytesPerRow + (mouseEvent.WheelDelta > 0 ? -WheelRows : WheelRows);
            MoveTo(Math.Clamp(target, 0, RowCount - 1) * BytesPerRow + CursorOffset % BytesPerRow);
            return true;
        }

        if (mouseEvent.LeftClicked)
        {
            long row = ScrollableModel.ScrollPosition.Y + relativeY;
            if (row < RowCount)
            {
                if (!IsFocused)
                {
                    SetFocus();
                }

                long column = CursorOffset % BytesPerRow;
                MoveTo(Math.Min(row * BytesPerRow + column, _data.Length - 1));
                return true;
            }
        }

        return isHandled;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (!IsEnabled || _data.Length == 0)
        {
            yield break;
        }

        if (Editable)
        {
            yield return ("0-9 A-F", UiText.Get("Editor.HintHexDigit", "Type a hex digit"));
            yield return ("Arrows", UiText.Get("Editor.HintHexMove", "Move the cursor"));
            yield return ("Home/End", UiText.Get("Editor.HintHexRow", "Start or end of the row"));
            yield break;
        }

        yield return ("Up/Down", UiText.Get("Hint.ScrollRow", "Scroll a row"));
        yield return ("PageUp/PageDown", UiText.Get("Hint.ScrollPage", "Scroll a page"));
        yield return ("Home/End", UiText.Get("Hint.FirstOrLastRow", "First or last row"));
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        var scrollOffset = (int)ScrollableModel.ScrollPosition.Y;
        var cursorRow = _data.Length == 0 ? -1 : (int)(CursorOffset / BytesPerRow);

        for (int y = 0; y < (int)ViewSize.Height; y++)
        {
            var rowIndex = scrollOffset + y;
            if (rowIndex >= RowCount)
            {
                // Every row is painted, the ones past the data blank: a layer is not cleared between frames, so a shorter dump would
                // keep showing the rows it no longer has.
                buffer.Write(ZOrder,
                    new Position(AbsolutePosition.X, (uint)(AbsolutePosition.Y + y)),
                    ViewSize,
                    new ConxelString(string.Empty.PadRight((int)ViewSize.Width), colorScheme.Foreground, colorScheme.Background));
                continue;
            }

            var isCursor = rowIndex == cursorRow;
            Color fg, bg;
            if (!IsEnabled)
            {
                fg = colorScheme.DisabledForeground;
                bg = colorScheme.DisabledBackground;
            }
            else if (isCursor)
            {
                fg = IsFocused ? colorScheme.SelectedFocusedForeground : colorScheme.SelectedForeground;
                bg = IsFocused ? colorScheme.SelectedFocusedBackground : colorScheme.SelectedBackground;
            }
            else
            {
                fg = colorScheme.Foreground;
                bg = colorScheme.Background;
            }

            buffer.Write(ZOrder,
                new Position(AbsolutePosition.X, (uint)(AbsolutePosition.Y + y)),
                ViewSize,
                new ConxelString(FormatRow(rowIndex), fg, bg));
        }

        DrawCursorByte(buffer, scrollOffset);
    }

    /// <summary>The byte under the cursor is drawn again over its row, in the cursor colours: its two hex digits, then its ASCII form.</summary>
    private void DrawCursorByte(IBuffer buffer, int scrollOffset)
    {
        if (!Editable || _data.Length == 0 || !IsEnabled)
        {
            return;
        }

        var colorScheme = ThemeService.CurrentColorScheme;

        long index = CursorOffset;
        long visibleRow = index / BytesPerRow - scrollOffset;
        if (visibleRow < 0 || visibleRow >= ViewSize.Height)
        {
            return;
        }

        int column = (int)(index % BytesPerRow);
        byte value = _data[index];
        Color fg = IsFocused ? colorScheme.SelectedFocusedForeground : colorScheme.SelectedForeground;
        Color bg = IsFocused ? colorScheme.SelectedFocusedBackground : colorScheme.SelectedBackground;
        long y = AbsolutePosition.Y + visibleRow;
        buffer.Write(ZOrder,
            new Position(AbsolutePosition.X + HexColumn(column, BytesPerRow), (uint)y),
            new Size(2, 1),
            new ConxelString($"{value:X2}", fg, bg));
        char ascii = value is >= 32 and < 127 ? (char)value : '.';
        buffer.Write(ZOrder,
            new Position(AbsolutePosition.X + AsciiColumn(column, BytesPerRow), (uint)y),
            new Size(1, 1),
            new ConxelString(ascii.ToString(), fg, bg));
    }

    /// <summary>Lays out one row as the original does: the offset, the hex pairs with a gap after the first half, then the ASCII column between bars.</summary>
    private string FormatRow(int rowIndex)
    {
        int bytesPerRow = BytesPerRow;
        int offset = rowIndex * bytesPerRow;
        var text = new StringBuilder(64);
        text.Append(offset.ToString("X8"));
        text.Append("  ");

        int half = bytesPerRow / 2;
        for (int i = 0; i < bytesPerRow; i++)
        {
            if (i > 0)
            {
                text.Append(' ');
            }

            if (i == half)
            {
                text.Append(' ');
            }

            int byteOffset = offset + i;
            if (byteOffset < _data.Length)
            {
                byte b = _data[byteOffset];
                text.Append(HexDigits[b >> 4]);
                text.Append(HexDigits[b & 0xF]);
            }
            else
            {
                text.Append("  ");
            }
        }

        text.Append("  |");
        for (int i = 0; i < bytesPerRow; i++)
        {
            int byteOffset = offset + i;
            char glyph = ' ';
            if (byteOffset < _data.Length)
            {
                glyph = _data[byteOffset] is >= 32 and < 127 ? (char)_data[byteOffset] : '.';
            }

            text.Append(glyph);
        }

        text.Append('|');
        int width = Math.Max(text.Length, (int)ViewSize.Width);
        return text.ToString().PadRight(width);
    }

    private void TypeDigit(int value)
    {
        if (ReadOnlyCheck?.Invoke() == true)
        {
            return;
        }

        long index = CursorOffset;
        byte current = _data[index];
        byte updated = _lowNibble
            ? (byte)((current & 0xF0) | value)
            : (byte)((value << 4) | (current & 0x0F));
        if (updated != current)
        {
            _data[index] = updated;
            Edited?.Invoke(this, EventArgs.Empty);
        }

        if (_lowNibble)
        {
            _lowNibble = false;
            MoveTo(index + 1);
        }
        else
        {
            _lowNibble = true;
            StateHasChanged();
        }
    }

    /// <summary>Puts the cursor on byte <paramref name="index"/> (clamped to the file), with the high nibble next.</summary>
    private void MoveTo(long index)
    {
        if (_data.Length == 0)
        {
            return;
        }

        _cursor = Math.Clamp(index, 0, _data.Length - 1);
        _lowNibble = false;
        ScrollableModel.CursorPosition.Y = _cursor / BytesPerRow;
        ScrollableModel.ScrollToVisible();
        StateHasChanged();
    }
}
