using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>Fixed lines of text, each padded to the width: a calendar's month, a board, any picture made of characters.</summary>
public sealed class LinesControl(IThemeService themeService) : Control(themeService)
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
        var lines = _lines;
        var width = (int)ViewSize.Width;
        var colors = ThemeService.CurrentColorScheme;
        for (var row = 0; row < ViewSize.Height; row++)
        {
            var text = row < lines.Count ? lines[row] : string.Empty;
            text = text.Length > width ? text[..width] : text.PadRight(width);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(width, 1),
                new ConxelString(text, colors.Foreground, colors.Background, false, false, false, false));
        }
    }
}
