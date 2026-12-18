using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The keys a dialog draws in its bottom border, centred, as the original's boxes carry them. A pop-up window draws its border with no
/// footer, so a dialog that has one draws it over the bottom line after its own chrome.
/// </summary>
internal static class BorderFooter
{
    public static void Draw(IBuffer buffer, int zOrder, Position origin, Size size, ColorScheme colorScheme, Color foreground, string footer)
    {
        var width = (int)size.Width;
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(Math.Max(0, width - 2)) + Border.BottomRight;
        var line = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(zOrder, new Position(origin.X, origin.Y + size.Height - 1), new Size(line.Count, 1), line);
    }
}
