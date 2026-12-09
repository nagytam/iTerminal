using System.Globalization;
using System.Text.RegularExpressions;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Reads how far a runtime dependency's install has got from the lines in the service's log. The download lines are
/// localized, so they are read by their sizes and the "MB" unit rather than their words: "Downloading x: 3.0 of 10.0 MB"
/// and "x letöltése: 3,0 / 10,0 MB" carry the same two numbers. Playwright and the package managers draw a percentage
/// instead, and every redraw of their bar arrives as a line of its own.
/// </summary>
internal static partial class RuntimeDependencyProgress
{
    /// <summary>The service's line that opens each dependency's install; progress above it belongs to an earlier one.</summary>
    private const string InstallStart = ": installing ";

    /// <summary>The service's line for a dependency that failed; nothing after it is progress of this install.</summary>
    private const string Failure = "could not be installed";

    /// <summary>
    /// The newest progress the log reports, or null when there is none to show as a bar (nothing yet, an unknown size,
    /// or the install has failed or started its next dependency).
    /// </summary>
    internal static UpdateDialog.UpdateProgress? Parse(IReadOnlyList<string> log)
    {
        for (int i = log.Count - 1; i >= 0; i--)
        {
            string line = log[i];
            if (line.Contains(InstallStart, StringComparison.Ordinal) || line.Contains(Failure, StringComparison.Ordinal))
            {
                return null;
            }

            Match sizes = SizesLine().Match(line);
            if (sizes.Success
                && Number(sizes.Groups["got"].Value) is { } received
                && Number(sizes.Groups["total"].Value) is { } total
                && total > 0)
            {
                return new UpdateDialog.UpdateProgress(
                    Math.Clamp(received / total, 0, 1),
                    $"{sizes.Groups["got"].Value} / {sizes.Groups["total"].Value} MB",
                    sizes.Groups["stage"].Value.Trim());
            }

            Match complete = CompletedLine().Match(line);
            if (complete.Success)
            {
                return new UpdateDialog.UpdateProgress(1, $"{complete.Groups[1].Value} MB", line[..complete.Index].TrimEnd());
            }

            Match percent = PercentLine().Match(line);
            if (percent.Success && Number(percent.Groups[1].Value) is { } share)
            {
                // The bar's own drawing and the percentage are not words; what is left is the size and the time remaining.
                string label = string.Join(' ', Bar().Replace(line, " ").Replace(percent.Value, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
                return new UpdateDialog.UpdateProgress(Math.Clamp(share / 100, 0, 1), label.Length > 0 ? label : percent.Value);
            }
        }

        return null;
    }

    private static double? Number(string text) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : null;

    /// <summary>"Downloading x: 3.0 of 10.0 MB", "x letöltése: 3,0 / 10,0 MB" and the package managers' "12.0 MB / 29.2 MB".</summary>
    [GeneratedRegex(@"^(?<stage>.*?)[:\s]*(?<got>\d+(?:[.,]\d+)?)\s*(?:MB)?\s*(?:of|/)\s*(?<total>\d+(?:[.,]\d+)?)\s*MB\b")]
    private static partial Regex SizesLine();

    /// <summary>"Downloaded x (10.0 MB, checksum verified)": a size in parentheses, which no progress line has.</summary>
    [GeneratedRegex(@"\((\d+(?:[.,]\d+)?) MB")]
    private static partial Regex CompletedLine();

    /// <summary>"45%" in a bar or on its own.</summary>
    [GeneratedRegex(@"(\d{1,3}(?:[.,]\d+)?)%")]
    private static partial Regex PercentLine();

    /// <summary>The drawn bar, <c>[=====    ]</c>, or the block characters of the package managers.</summary>
    [GeneratedRegex(@"\[[^\]]*\]|[█▌▊▉░━]+")]
    private static partial Regex Bar();
}
