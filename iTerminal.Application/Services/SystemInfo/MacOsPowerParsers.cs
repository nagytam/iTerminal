using System.Globalization;
using System.Text.RegularExpressions;

namespace iTerminal.Application.Services.SystemInfo;

/// <summary>
/// Reads <c>pmset -g batt</c>, the battery report of macOS, into the battery readings the system information dialog shows. A Mac
/// without a battery prints no battery line, so the result is empty for it.
///
/// <para>The lines look like <c>" -InternalBattery-0 (id=1234567)	76%; discharging; 3:22 remaining present: true"</c>. The state
/// word and the time are the parts that change between macOS versions, so an unknown state is reported as unknown rather than
/// guessed at.</para>
/// </summary>
public static partial class MacOsPowerParsers
{
    /// <summary>The batteries of a <c>pmset -g batt</c> report, keyed by their name (<c>InternalBattery-0</c>).</summary>
    public static IReadOnlyDictionary<string, BatteryReading> ParseBatteries(string report)
    {
        var batteries = new Dictionary<string, BatteryReading>(StringComparer.Ordinal);
        foreach (string line in report.Split('\n'))
        {
            Match match = BatteryLine().Match(line);
            if (!match.Success)
            {
                continue;
            }

            string state = match.Groups["state"].Value.Trim();
            string remaining = match.Groups["time"].Value;
            // The state is "discharging" or "AC attached; not charging"; the words that tell them apart can sit in either part.
            BatteryStatus status = StatusOf(state + " " + remaining);
            TimeSpan? time = RemainingOf(remaining);
            bool charging = status is BatteryStatus.Charging;

            batteries[match.Groups["name"].Value] = new BatteryReading(
                status,
                double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture),
                charging ? null : time,
                charging ? time : null,
                Manufacturer: null,
                Model: null,
                Technology: null,
                DesignWattHours: null,
                FullWattHours: null,
                Cycles: null,
                PowerWatts: null);
        }

        return batteries;
    }

    /// <summary>The state word of a battery line. "not charging" is checked before "charging", which it contains.</summary>
    internal static BatteryStatus StatusOf(string state)
    {
        string text = state.ToLowerInvariant();
        if (text.Contains("not charging", StringComparison.Ordinal)) return BatteryStatus.NotCharging;
        if (text.Contains("discharging", StringComparison.Ordinal)) return BatteryStatus.Discharging;
        if (text.Contains("finishing charge", StringComparison.Ordinal) || text.Contains("charging", StringComparison.Ordinal)) return BatteryStatus.Charging;
        if (text.Contains("charged", StringComparison.Ordinal)) return BatteryStatus.Full;
        return BatteryStatus.Unknown;
    }

    /// <summary>The "H:MM remaining" of a battery line; null when pmset has no estimate yet.</summary>
    internal static TimeSpan? RemainingOf(string text)
    {
        Match match = RemainingTime().Match(text);
        if (!match.Success)
        {
            return null;
        }

        var span = new TimeSpan(int.Parse(match.Groups["hours"].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups["minutes"].Value, CultureInfo.InvariantCulture), 0);
        return span > TimeSpan.Zero ? span : null;
    }

    [GeneratedRegex(@"^\s*-(?<name>\S+)\s+\(id=\d+\)\s+(?<percent>\d{1,3})%;\s*(?<state>[^;]*);(?<time>[^;]*)", RegexOptions.CultureInvariant)]
    private static partial Regex BatteryLine();

    [GeneratedRegex(@"(?<hours>\d+):(?<minutes>\d{2})\s+remaining", RegexOptions.CultureInvariant)]
    private static partial Regex RemainingTime();
}
