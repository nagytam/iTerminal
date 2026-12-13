using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Markup;
using iConsole.Services;

namespace iConsole.Controls;

/// <summary>
/// Read-only text over several rows, as WPF's <c>TextBlock</c>: each line of <see cref="Text"/> (split at line breaks) is one row, cut at
/// the width, and rows past the height are not drawn. Every row of the control is painted each time, blank ones too, since nothing clears
/// a layer between frames. Bindable from markup: <c>&lt;TextBlock Text="{Binding Forecast}" /&gt;</c>.
/// </summary>
[ContentProperty(nameof(Text))]
public class TextBlock(IThemeService themeService) : Control(themeService ?? NullThemeService.Instance)
{
    private string _text = string.Empty;

    /// <summary>The text; a line break starts a new row.</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? string.Empty;
            StateHasChanged();
        }
    }

    public Color ForegroundColor { get; set; } = (themeService ?? NullThemeService.Instance).CurrentColorScheme.Foreground;

    public Color BackgroundColor { get; set; } = (themeService ?? NullThemeService.Instance).CurrentColorScheme.Background;

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        var width = (int)ViewSize.Width;
        var height = (int)ViewSize.Height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var lines = _text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var row = 0; row < height; row++)
        {
            var line = row < lines.Length ? lines[row] : string.Empty;
            var fitted = line.Length > width ? line[..width] : line.PadRight(width);
            buffer.Write(ZOrder, AbsolutePosition + new Position(0, row), new Size(width, 1), new ConxelString(fitted, ForegroundColor, BackgroundColor));
        }
    }
}
