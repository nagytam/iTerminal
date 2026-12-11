using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// A hover panel of plain text lines, for a widget that has details to show and no controls: the date, the running tasks, the
/// weather. It is as wide as its longest line and as tall as its lines, with a space at each side.
/// </summary>
public sealed class HoverInfoPanel : Control
{
    private readonly IReadOnlyList<string> _lines;

    public HoverInfoPanel(IReadOnlyList<string> lines, IThemeService themeService)
        : base(themeService)
    {
        _lines = lines;
        int longest = lines.Count == 0 ? 0 : lines.Max(line => line.Length);
        ViewSize = new Size(Math.Max(16, longest + 2), Math.Max(1, lines.Count));
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        int width = (int)ViewSize.Width;
        for (int row = 0; row < ViewSize.Height; row++)
        {
            string text = row < _lines.Count ? " " + _lines[row] : string.Empty;
            string fitted = (text.Shrink(width) ?? string.Empty).ExpandRight(width);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1), new ConxelString(fitted, colorScheme.Foreground, colorScheme.Background));
        }
    }
}
