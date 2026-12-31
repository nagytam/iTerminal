using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Application.Games;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// A game's board of coloured cells, centred when it fits. The cursor's cell is black on cyan, whatever it holds. A board taller or wider
/// than the control scrolls so the cursor stays on it, and arrows mark the edges it is cut at.
/// </summary>
public sealed class BoardControl(IThemeService themeService) : Control(themeService)
{
    private IReadOnlyList<GameCell[]> _cells = [];

    public IReadOnlyList<GameCell[]> Cells
    {
        get => _cells;
        set
        {
            _cells = value;
            StateHasChanged();
        }
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var cells = _cells;
        var colors = ThemeService.CurrentColorScheme;
        var (width, height) = ((int)ViewSize.Width, (int)ViewSize.Height);
        if (width <= 0 || height <= 0)
        {
            return;
        }
        var cursorRow = Math.Max(0, cells.Select((row, index) => (row, index)).FirstOrDefault(each => each.row.Any(cell => cell.Cursor)).index);
        var first = cells.Count <= height ? 0 : Math.Clamp(cursorRow - (height / 2), 0, cells.Count - height);
        var boardWidth = cells.Count == 0 ? 0 : cells.Max(row => row.Sum(cell => cell.Text.Length));
        // A negative skip is the margin that centres a board narrower than the control.
        var skip = -((width - boardWidth) / 2);
        if (boardWidth > width)
        {
            var column = cells[cursorRow].TakeWhile(cell => !cell.Cursor).Sum(cell => cell.Text.Length);
            skip = Math.Clamp(column - (width / 2), 0, boardWidth - width);
        }
        for (var line = 0; line < height; line++)
        {
            var y = AbsolutePosition.Y + line;
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, y), new Size(width, 1),
                new ConxelString(new string(' ', width), colors.Foreground, colors.Background, false, false, false, false));
            if (first + line >= cells.Count)
            {
                continue;
            }
            var at = -skip;
            foreach (var cell in cells[first + line])
            {
                var start = Math.Max(0, at);
                var end = Math.Min(width, at + cell.Text.Length);
                if (end > start)
                {
                    var foreground = cell.Foreground ?? colors.Foreground;
                    var background = cell.Background ?? colors.Background;
                    if (cell.Cursor)
                    {
                        (foreground, background) = (Color.Black, Color.Cyan);
                    }
                    buffer.Write(ZOrder, new Position(AbsolutePosition.X + start, y), new Size(end - start, 1),
                        new ConxelString(cell.Text[(start - at)..(end - at)], foreground, background, false, false, false, false));
                }
                at += cell.Text.Length;
            }
        }
        if (cells.Count == 0)
        {
            return;
        }
        var shown = Math.Min(cells.Count, height);
        if (first > 0)
        {
            Mark("↑", width - 1, 0);
        }
        if (first + shown < cells.Count)
        {
            Mark("↓", width - 1, shown - 1);
        }
        if (skip > 0)
        {
            Mark("←", 0, shown / 2);
        }
        if (boardWidth > width && skip + width < boardWidth)
        {
            Mark("→", width - 1, shown / 2);
        }

        void Mark(string arrow, int column, int line) =>
            buffer.Write(ZOrder, new Position(AbsolutePosition.X + column, AbsolutePosition.Y + line), new Size(1, 1),
                new ConxelString(arrow, colors.DisabledForeground, colors.Background, false, false, false, false));
    }
}
