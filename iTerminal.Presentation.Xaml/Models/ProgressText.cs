namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The progress line of the media viewers: elapsed time, a bar and the length.</summary>
public static class ProgressText
{
    public static string Line(TimeSpan position, TimeSpan duration, int width)
    {
        var elapsed = Time(position);
        if (duration <= TimeSpan.Zero)
        {
            return elapsed;
        }

        var total = Time(duration);
        var cells = width - elapsed.Length - total.Length - 2;
        if (cells < 4)
        {
            return $"{elapsed} / {total}";
        }

        var done = (int)Math.Round(cells * Math.Clamp(position / duration, 0, 1));
        return $"{elapsed} {new string('█', done)}{new string('░', cells - done)} {total}";
    }

    private static string Time(TimeSpan time) =>
        time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time:mm\\:ss}";
}
