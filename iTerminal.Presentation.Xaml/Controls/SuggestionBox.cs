using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The suggestion list under a path box: one line per suggestion, inside a box of double lines as the original's completion list is
/// drawn. With no suggestions it draws nothing, so the page under it stays empty.
/// </summary>
public sealed class SuggestionBox(IThemeService themeService) : Control(themeService)
{
    private IReadOnlyList<string> _lines = [];

    public IReadOnlyList<string> Lines
    {
        get => _lines;
        set
        {
            _lines = value;
            StateHasChanged();
        }
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        var colors = ThemeService.CurrentColorScheme;
        var rows = new List<string>();
        if (_lines.Count > 0 && width >= 4)
        {
            var inner = width - 2;
            rows.Add("╔" + new string('═', inner) + "╗");
            foreach (var line in _lines)
            {
                var text = line.Length > inner ? line[..inner] : line.PadRight(inner);
                rows.Add("║" + text + "║");
            }
            rows.Add("╚" + new string('═', inner) + "╝");
        }
        for (var row = 0; row < height; row++)
        {
            var text = row < rows.Count ? rows[row] : string.Empty;
            text = text.Length > width ? text[..width] : text.PadRight(width);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1),
                new ConxelString(text, colors.Foreground, colors.Background, false, false, false, false));
        }
    }
}
