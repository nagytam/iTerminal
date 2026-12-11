using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.SystemInfo;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The battery's charge in the menu bar: "Bat 87%", with a "+" while it charges, and a red band under 15 percent while it
/// discharges. Shown only on a machine that has a battery; the bar hides it otherwise.
/// </summary>
public class BatteryIndicator(BatteryStatusService batteryStatus, IThemeService themeService) : iConsole.Controls.Control(themeService)
{
    /// <summary>Below this charge, while discharging, the indicator is drawn in red.</summary>
    internal const double LowPercent = 15;

    private BatteryStatusService _batteryStatus { get; set; } = batteryStatus;

    /// <summary>The text and band colour to draw, fitted to <paramref name="width"/>: the label goes first when there is no room for it.</summary>
    internal (string Text, Color Background) Describe(int width)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        BatteryReading? reading = _batteryStatus.Reading;
        if (reading is null)
        {
            return (string.Empty.ExpandRight(width), colorScheme.Background);
        }

        string percent = reading.Percent is { } value ? $"{Math.Round(value):0}%" : "?";
        string charging = reading.Status == BatteryStatus.Charging ? "+" : string.Empty;
        string label = UiText.Get("Indicator.Battery", "Bat");
        string[] candidates = [$"{label} {percent}{charging}", $"{percent}{charging}"];
        string text = candidates.FirstOrDefault(candidate => candidate.Length <= width) ?? candidates[^1];
        text = (text.Length > width ? text[..Math.Max(width, 0)] : text).ExpandRight(width);

        bool isLow = reading.Status == BatteryStatus.Discharging && reading.Percent <= LowPercent;
        return (text, isLow ? Color.Red : colorScheme.Background);
    }

    public override void Draw(IBuffer buffer)
    {
        var (text, background) = Describe((int)ViewSize.Width);
        var charge = new ConxelString(text, ThemeService.CurrentColorScheme.Foreground, background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, charge);
    }
}
