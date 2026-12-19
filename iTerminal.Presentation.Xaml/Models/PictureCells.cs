using iTerminal.Application.Games;
using iTerminal.Application.Media.Video;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>Decoded pixels as rows of character cells for the board control, centred in the room given.</summary>
public static class PictureCells
{
    public static IReadOnlyList<GameCell[]> From(VideoFrame picture, AsciiColorMode mode, int areaColumns, int areaRows)
    {
        var frame = new AsciiFrame(picture.Columns, picture.Rows);
        AsciiArt.Render(picture.Rgb, frame, mode);
        var left = new string(' ', Math.Max(0, (areaColumns - frame.Columns) / 2));
        List<GameCell[]> rows = [.. Enumerable.Repeat(Array.Empty<GameCell>(), Math.Max(0, (areaRows - frame.Rows) / 2))];
        for (var y = 0; y < frame.Rows; y++)
        {
            var row = new GameCell[frame.Columns + 1];
            row[0] = new GameCell(left, null, null, false);
            for (var x = 0; x < frame.Columns; x++)
            {
                var at = (y * frame.Columns) + x;
                row[x + 1] = new GameCell(frame.Characters[at].ToString(), frame.Foregrounds[at], null, false);
            }
            rows.Add(row);
        }
        return rows;
    }
}
