using SkiaSharp;
using iTerminal.Application.Services.Scanning;

namespace iTerminal.Presentation.Dialogs.Scanning;

/// <summary>Turns a scanned page into the picture the scanner dialog shows: decoding it and an ASCII preview.</summary>
public static class ScanPreview
{
    /// <summary>The characters of the ASCII preview, from the lightest to the darkest.</summary>
    internal const string AsciiRamp = " .:-=+*#%@";


    /// <summary>Decodes a scanned page, or returns null when SkiaSharp cannot read it.</summary>
    public static SKBitmap? Decode(ScanPage page) => SKBitmap.Decode(page.Encoded);

    /// <summary>
    /// The picture as characters: one sample per cell, darker pixels as denser characters. It is a preview of
    /// what the page holds, not a faithful copy: thin lines can drop out between samples.
    /// </summary>
    public static IReadOnlyList<string> AsciiPreview(SKBitmap bitmap, int columns, int rows)
    {
        if (columns <= 0 || rows <= 0 || bitmap.Width <= 0 || bitmap.Height <= 0)
        {
            return [];
        }

        var lines = new List<string>(rows);
        for (int row = 0; row < rows; row++)
        {
            var line = new char[columns];
            int y = Math.Min(bitmap.Height - 1, (int)((row + 0.5) * bitmap.Height / rows));
            for (int column = 0; column < columns; column++)
            {
                int x = Math.Min(bitmap.Width - 1, (int)((column + 0.5) * bitmap.Width / columns));
                SKColor pixel = bitmap.GetPixel(x, y);
                double luminance = (0.299 * pixel.Red + 0.587 * pixel.Green + 0.114 * pixel.Blue) / 255.0;
                int index = (int)Math.Round((1.0 - luminance) * (AsciiRamp.Length - 1));
                line[column] = AsciiRamp[Math.Clamp(index, 0, AsciiRamp.Length - 1)];
            }

            lines.Add(new string(line));
        }

        return lines;
    }
}
