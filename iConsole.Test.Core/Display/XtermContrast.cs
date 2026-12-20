using iConsole.Display;

namespace iConsole.Test.Core.Display;

/// <summary>
/// WCAG contrast of two palette colours, on the standard xterm palette (the values most terminals use by default).
/// A user's own palette may differ, so a test built on this guards the common palettes, not every one.
/// </summary>
public static class XtermContrast
{
    public static (double R, double G, double B) Rgb(Color color) => color switch
    {
        Color.Black => (0, 0, 0),
        Color.DarkBlue => (0x00, 0x00, 0xEE),
        Color.Blue => (0x5C, 0x5C, 0xFF),
        Color.DarkGreen => (0x00, 0xCD, 0x00),
        Color.Green => (0x00, 0xFF, 0x00),
        Color.DarkCyan => (0x00, 0xCD, 0xCD),
        Color.Cyan => (0x00, 0xFF, 0xFF),
        Color.DarkRed => (0xCD, 0x00, 0x00),
        Color.Red => (0xFF, 0x00, 0x00),
        Color.DarkYellow => (0xCD, 0xCD, 0x00),
        Color.Yellow => (0xFF, 0xFF, 0x00),
        Color.Gray => (0x7F, 0x7F, 0x7F),
        Color.White => (0xFF, 0xFF, 0xFF),
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "No xterm value is listed for this colour."),
    };

    public static double RelativeLuminance(Color color)
    {
        static double Linear(double channel)
        {
            var value = channel / 255;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var (r, g, b) = Rgb(color);
        return (0.2126 * Linear(r)) + (0.7152 * Linear(g)) + (0.0722 * Linear(b));
    }

    /// <summary>The WCAG contrast ratio of a label on a background, from 1 to 21.</summary>
    public static double Ratio(Color label, Color background)
    {
        var a = RelativeLuminance(label);
        var b = RelativeLuminance(background);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }
}
