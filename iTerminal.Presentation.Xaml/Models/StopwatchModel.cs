using System.Globalization;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Domain.Model.Watch;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The stopwatch over the application's <see cref="WatchStopwatch"/> (one for the whole run, so it keeps going while the dialog is shut):
/// its state, the time in large digits, and the laps, newest first, each with its split.
/// </summary>
public sealed class StopwatchModel(WatchStopwatch stopwatch, IDateTimeProviderService clock) : ObservableModel
{
    private string _shown = string.Empty;

    /// <summary>The width the digits are centred in; set by the dialog.</summary>
    public int Width { get; set; } = 60;

    public string State => stopwatch.IsRunning ? "Running" : stopwatch.Elapsed(clock.Now) > TimeSpan.Zero ? StoppedText : "Ready";

    /// <summary>The time in the large digits, centred.</summary>
    public string Digits
    {
        get
        {
            var time = WatchStopwatch.Format(stopwatch.Elapsed(clock.Now));
            var offset = new string(' ', Math.Max(0, (Width - iConsole.Controls.Digits.Measure(time, DigitsStyle.Large)) / 2));
            return string.Join('\n', iConsole.Controls.Digits.Render(time, DigitsStyle.Large).Select(line => offset + line));
        }
    }

    /// <summary>The laps, newest first: number, time and split; or how to take one.</summary>
    public string Laps
    {
        get
        {
            var laps = stopwatch.Laps;
            if (laps.Count == 0)
            {
                return "No laps yet. Press L while it runs.";
            }
            return "Laps\n" + string.Join('\n', Enumerable.Range(0, laps.Count).Reverse().Select(index => string.Format(CultureInfo.InvariantCulture,
                " {0,3}  {1}   {2}", index + 1, WatchStopwatch.Format(laps[index]), WatchStopwatch.Format(index == 0 ? laps[index] : laps[index] - laps[index - 1]))));
        }
    }

    public static string Footer => "Space start/stop  L lap  R reset (when stopped)  Esc close";

    private static string StoppedText => "Stopped";

    public void Toggle() => Changed(() => stopwatch.Toggle(clock.Now));

    public void Lap() => Changed(() => stopwatch.Lap(clock.Now));

    /// <summary>Back to zero, laps and all; only while stopped, so a running time is not lost to a stray key.</summary>
    public void Reset() => Changed(() =>
    {
        if (!stopwatch.IsRunning)
        {
            stopwatch.Reset();
        }
    });

    /// <summary>On every idle pass: the digits are read again when the time shown has moved on.</summary>
    public void Tick()
    {
        var shown = WatchStopwatch.Format(stopwatch.Elapsed(clock.Now));
        if (shown != _shown)
        {
            _shown = shown;
            OnPropertyChanged(nameof(Digits));
        }
    }

    private void Changed(Action action)
    {
        action();
        OnPropertyChanged(string.Empty);
    }
}
