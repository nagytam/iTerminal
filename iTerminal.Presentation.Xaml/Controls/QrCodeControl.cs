using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>A QR code as text, black on white, two module rows to a line, so a dark code reads as dark on any theme.</summary>
public sealed class QrCodeControl(IThemeService themeService) : Control(themeService)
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
        for (var row = 0; row < ViewSize.Height; row++)
        {
            // A code that does not fit is not drawn at all: a cut one cannot be scanned.
            var fits = lines.Count > 0 && lines.Count <= ViewSize.Height && lines[0].Length <= ViewSize.Width;
            var text = fits && row < lines.Count ? lines[row] : string.Empty;
            var colors = ThemeService.CurrentColorScheme;
            var position = new Position(AbsolutePosition.X, AbsolutePosition.Y + row);
            buffer.Write(ZOrder, position, new Size(ViewSize.Width, 1),
                new ConxelString(new string(' ', (int)ViewSize.Width), colors.Foreground, colors.Background, false, false, false, false));
            if (text.Length > 0)
            {
                buffer.Write(ZOrder, position, new Size(text.Length, 1), new ConxelString(text, Color.Black, Color.White, false, false, false, false));
            }
        }
    }
}
