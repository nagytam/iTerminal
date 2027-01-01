using System.Globalization;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>The ASCII plot of a function over a range, for the text of the studio's output.</summary>
public static class MathPlot
{
    private const int Width = 60;
    private const int Height = 16;
    private const int LabelWidth = 10;

    public static string Render(Func<double, double?> sample, double lower, double upper, string variable)
    {
        if (!(upper > lower)) throw new MathException("The plot range must increase.");

        var xs = Enumerable.Range(0, Width).Select(i => lower + (upper - lower) * i / (Width - 1)).ToArray();
        double?[] ys = xs.Select(sample).ToArray();
        double[] finite = ys.Where(y => y is { } value && double.IsFinite(value)).Select(y => y!.Value).ToArray();
        if (finite.Length == 0) throw new MathException("The function has no real values on this range.");

        double min = finite.Min();
        double max = finite.Max();
        if (max - min < 1e-12)
        {
            min -= 1;
            max += 1;
        }

        int Row(double y) => System.Math.Clamp((int)System.Math.Round((max - y) / (max - min) * (Height - 1)), 0, Height - 1);
        var grid = new char[Height, Width];
        for (int r = 0; r < Height; r++)
        {
            for (int c = 0; c < Width; c++) grid[r, c] = ' ';
        }

        if (min < 0 && max > 0)
        {
            int axis = Row(0);
            for (int c = 0; c < Width; c++) grid[axis, c] = '-';
        }

        for (int c = 0; c < Width; c++)
        {
            if (ys[c] is { } y && double.IsFinite(y)) grid[Row(y), c] = '*';
        }

        var lines = new List<string>
        {
            $"{variable} in [{Format(lower)}, {Format(upper)}]",
        };
        for (int r = 0; r < Height; r++)
        {
            string label = RowLabel(r, max, min);
            var row = new string(Enumerable.Range(0, Width).Select(c => grid[r, c]).ToArray());
            lines.Add($"{label.PadLeft(LabelWidth)} |{row}");
        }

        lines.Add(new string(' ', LabelWidth + 2) + new string('-', Width));
        lines.Add(new string(' ', LabelWidth + 2) + Format(lower).PadRight(Width - Format(upper).Length) + Format(upper));
        return string.Join('\n', lines);
    }

    private static string RowLabel(int row, double max, double min)
    {
        if (row == 0) return Format(max);
        return row == Height - 1 ? Format(min) : string.Empty;
    }

    private static string Format(double value) => value.ToString("G4", CultureInfo.InvariantCulture);
}
