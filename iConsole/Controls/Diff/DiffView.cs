using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iConsole.Controls.Diff;

/// <summary>
/// A side-by-side diff: the left file's lines in one column, the right file's in the other, with a divider between them. Each row
/// is a <see cref="DiffRow"/>; a removed line is drawn in the error colour on the left, an added line in green on the right, and
/// the two lines of a changed row in the same colours, so an edit shows beside its old self. The row under the cursor takes the
/// selection colours.
/// <para>
/// The control scrolls with the cursor: Up, Down, Page Up, Page Down, Home and End move it, and <see cref="JumpToHunk"/> moves it
/// to the next or previous run of differing rows. Each column takes half the width, less the divider, and every row of the box is
/// painted, so a short list leaves no stale rows behind.
/// </para>
/// </summary>
public sealed class DiffView : Control
{
    /// <summary>The width of the line number that comes before each line's text.</summary>
    private const int NumberWidth = 5;

    /// <summary>Rows the wheel moves the cursor by in one notch.</summary>
    private const int WheelRows = 3;

    private readonly ConxelString _line = new();
    private IReadOnlyList<DiffRow> _rows = [];
    private IReadOnlyList<int> _hunkStarts = [];
    private int _cursor;
    private int _scroll;

    public DiffView(IThemeService themeService)
        : base(themeService)
    {
        CanFocus = true;
    }

    /// <summary>The rows, in order. Setting them puts the cursor on the first difference, or on the first row when the files are the same.</summary>
    public IReadOnlyList<DiffRow> Rows
    {
        get => _rows;
        set
        {
            _rows = value ?? [];
            _hunkStarts = HunkStartsOf(_rows);
            _cursor = _hunkStarts.Count > 0 ? _hunkStarts[0] : 0;
            _scroll = 0;
            EnsureCursorVisible();
            Refresh();
        }
    }

    /// <summary>The index of the first row of each run of differing rows.</summary>
    public IReadOnlyList<int> HunkStarts => _hunkStarts;

    /// <summary>The row under the cursor, or null when there are no rows.</summary>
    public DiffRow? CurrentRow => _cursor >= 0 && _cursor < _rows.Count ? _rows[_cursor] : null;

    /// <summary>The index of the row under the cursor.</summary>
    public int CursorRow
    {
        get => _cursor;
        set
        {
            _cursor = Math.Clamp(value, 0, Math.Max(0, _rows.Count - 1));
            EnsureCursorVisible();
            Refresh();
        }
    }

    /// <summary>The number of the difference the cursor is on, counted from 1, or 0 when there are none.</summary>
    public int CurrentHunkNumber
    {
        get
        {
            return _hunkStarts.Count(start => start <= _cursor);
        }
    }

    /// <summary>The column the divider sits in, for a control <paramref name="width"/> columns wide.</summary>
    public static int DividerColumn(int width) => Math.Max(8, (width - 1) / 2);

    /// <summary>
    /// Moves the cursor to the next (or the previous) run of differing rows, and reports whether there was one to move to.
    /// </summary>
    public bool JumpToHunk(bool next)
    {
        int? target = next
            ? _hunkStarts.Where(start => start > _cursor).Cast<int?>().FirstOrDefault()
            : _hunkStarts.Where(start => start < _cursor).Cast<int?>().LastOrDefault();
        if (target is not { } index)
        {
            return false;
        }
        CursorRow = index;
        return true;
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        EnsureCursorVisible();
        var colorScheme = ThemeService.CurrentColorScheme;
        var column = DividerColumn(width);
        var rightWidth = width - column - 1;
        // A row is built whole, left column, divider, right column, and written in one piece, as the list controls write theirs:
        // a part written on its own at an offset is not kept by the buffer.
        for (var y = 0; y < height; y++)
        {
            var index = _scroll + y;
            if (index < _rows.Count)
            {
                var row = _rows[index];
                var selected = index == _cursor;
                var leftForeground = LeftColor(row.Kind, colorScheme, selected, out var leftBackground);
                var rightForeground = RightColor(row.Kind, colorScheme, selected, out var rightBackground);
                _line.Reset(Fit(Cell(row.LeftNumber, row.Left), column), column, leftForeground, leftBackground);
                _line.Append("│", colorScheme.Foreground, colorScheme.Background);
                _line.Append(Fit(Cell(row.RightNumber, row.Right), rightWidth), rightForeground, rightBackground);
            }
            else
            {
                _line.Reset(string.Empty, column, colorScheme.Foreground, colorScheme.Background);
                _line.Append("│", colorScheme.Foreground, colorScheme.Background);
                _line.Append(string.Empty, colorScheme.Foreground, colorScheme.Background);
                _line.Expand(width, colorScheme.Foreground, colorScheme.Background);
            }
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, (uint)(AbsolutePosition.Y + y)), ViewSize, _line);
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        var relativeX = mouseEvent.Position.X - AbsolutePosition.X;
        var relativeY = mouseEvent.Position.Y - AbsolutePosition.Y;
        var isInside = relativeX >= 0 && relativeX < ViewSize.Width && relativeY >= 0 && relativeY < ViewSize.Height;
        if (!isInside || !IsEnabled)
        {
            return handled;
        }

        if (mouseEvent.WheelDelta != 0)
        {
            CursorRow = _cursor + (mouseEvent.WheelDelta > 0 ? -WheelRows : WheelRows);
            return true;
        }

        if (mouseEvent.LeftClicked || mouseEvent.RightClicked)
        {
            if (!IsFocused)
            {
                SetFocus();
            }
            if (_rows.Count > 0)
            {
                CursorRow = _scroll + (int)relativeY;
            }
            return true;
        }
        return handled;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down || keyEvent.Control || keyEvent.Alt || keyEvent.Shift)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        var page = Math.Max(1, (int)ViewSize.Height - 1);
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow:
                CursorRow = _cursor - 1;
                return true;
            case ConsoleKey.DownArrow:
                CursorRow = _cursor + 1;
                return true;
            case ConsoleKey.PageUp:
                CursorRow = _cursor - page;
                return true;
            case ConsoleKey.PageDown:
                CursorRow = _cursor + page;
                return true;
            case ConsoleKey.Home:
                CursorRow = 0;
                return true;
            case ConsoleKey.End:
                CursorRow = _rows.Count - 1;
                return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The start of each run of rows that differ.</summary>
    public static IReadOnlyList<int> HunkStartsOf(IReadOnlyList<DiffRow> rows)
    {
        var starts = new List<int>();
        var inside = false;
        for (var i = 0; i < rows.Count; i++)
        {
            var differs = rows[i].Kind != DiffRowKind.Same;
            if (differs && !inside)
            {
                starts.Add(i);
            }
            inside = differs;
        }
        return starts;
    }

    private void EnsureCursorVisible()
    {
        var height = (int)ViewSize.Height;
        if (height <= 0)
        {
            return;
        }
        if (_cursor < _scroll)
        {
            _scroll = _cursor;
        }
        else if (_cursor >= _scroll + height)
        {
            _scroll = _cursor - height + 1;
        }
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, _rows.Count - height));
    }

    private Color LeftColor(DiffRowKind kind, ColorScheme colorScheme, bool selected, out Color background)
    {
        if (!IsEnabled)
        {
            background = colorScheme.DisabledBackground;
            return colorScheme.DisabledForeground;
        }
        if (selected)
        {
            return SelectionColors(colorScheme, out background);
        }
        background = colorScheme.Background;
        return kind is DiffRowKind.LeftOnly or DiffRowKind.Changed ? colorScheme.Error : colorScheme.Foreground;
    }

    private Color RightColor(DiffRowKind kind, ColorScheme colorScheme, bool selected, out Color background)
    {
        if (!IsEnabled)
        {
            background = colorScheme.DisabledBackground;
            return colorScheme.DisabledForeground;
        }
        if (selected)
        {
            return SelectionColors(colorScheme, out background);
        }
        background = colorScheme.Background;
        return kind is DiffRowKind.RightOnly or DiffRowKind.Changed ? Color.Green : colorScheme.Foreground;
    }

    private Color SelectionColors(ColorScheme colorScheme, out Color background)
    {
        if (IsFocused)
        {
            background = colorScheme.SelectedFocusedBackground;
            return colorScheme.SelectedFocusedForeground;
        }
        background = colorScheme.SelectedBackground;
        return colorScheme.SelectedForeground;
    }

    /// <summary>Cuts or pads <paramref name="text"/> to <paramref name="width"/> columns.</summary>
    private static string Fit(string text, int width) => text.Length > width ? text[..width] : text.PadRight(width);

    /// <summary>One side of a row: its line number, then its text with the tabs drawn as spaces. Empty when the side has no line.</summary>
    private static string Cell(int? number, string? text)
    {
        if (number is null)
        {
            return string.Empty;
        }
        return $"{number,NumberWidth} {text?.Replace('\t', ' ')}";
    }
}
