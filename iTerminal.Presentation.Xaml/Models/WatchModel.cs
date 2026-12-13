using System.Globalization;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A clock, an alarm, a lap or a timer; the list keeps its cursor on the same one while the times change.</summary>
public sealed record WatchRow(string Id, string Text)
{
    public override string ToString() => Text;

    public bool Equals(WatchRow? other) => other is not null && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);
}

public enum WatchPage
{
    WorldClock,
    Alarm,
    Stopwatch,
    Timers,
}

/// <summary>
/// The watch: the world clock, the alarms, the stopwatch and the timers. The stores are the application's own, so what is set here
/// rings, runs and is kept as it is from the application's panels.
/// </summary>
public sealed class WatchModel(WatchStore store, WatchTimers timers, WatchStopwatch stopwatch, Func<DateTime> utcNow) : ObservableModel
{
    private static readonly string[] Names = ["World clock", "Alarm", "Stopwatch", "Timers"];
    private IReadOnlyList<WatchRow> _rows = [];
    private WatchRow? _current;
    private WatchRow? _removing;
    private string _entry = string.Empty;
    private string _status = string.Empty;
    private string _big = string.Empty;

    public WatchPage Page { get; private set; }

    public string Heading => string.Join("  ", Names.Select((name, index) => index == (int)Page ? $"[{name}]" : name));

    /// <summary>The time the page is about: the clock here, or the stopwatch.</summary>
    public string Big { get => _big; private set => Set(ref _big, value); }

    public IReadOnlyList<WatchRow> Rows { get => _rows; private set => Set(ref _rows, value); }

    public WatchRow? Current { get => _current; set => Set(ref _current, value); }

    public string Entry { get => _entry; set => Set(ref _entry, value ?? string.Empty); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _removing is not null;

    public string Hints => Page switch
    {
        WatchPage.WorldClock => "N add zone  Del remove  Left/Right page  Esc close",
        WatchPage.Alarm => "N add  Space on/off  Del remove  Left/Right page  Esc close",
        WatchPage.Stopwatch => "Space start/stop  L lap  R reset  Left/Right page  Esc close",
        _ => "N add  Space start/pause  R restart  Del remove  Esc close",
    };

    public string EntryLabel => Page switch
    {
        WatchPage.WorldClock => "Zone, e.g. Europe/Budapest",
        WatchPage.Alarm => "HH:mm label",
        WatchPage.Timers => "minutes or m:ss, label",
        _ => "-",
    };

    public void Switch(int step)
    {
        Page = (WatchPage)(((int)Page + step + Names.Length) % Names.Length);
        _removing = null;
        _current = null;
        Entry = string.Empty;
        Status = string.Empty;
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Hints));
        OnPropertyChanged(nameof(EntryLabel));
        Tick();
    }

    /// <summary>Adds what the box holds; false, with the reason in the status, when it says nothing.</summary>
    public bool Add()
    {
        var text = _entry.Trim();
        var error = string.Empty;
        switch (Page)
        {
            case WatchPage.WorldClock:
                if (!WatchTimeZones.TryFind(text, out var zone))
                {
                    error = $"\"{text}\" is not a time zone.";
                }
                else if (!store.AddWorldClock(zone.Id))
                {
                    error = "That zone is already listed.";
                }
                break;
            case WatchPage.Alarm:
                if (WatchAlarm.TryParse(text, out var time, out var label, out error))
                {
                    store.AddAlarm(time, label);
                }
                break;
            case WatchPage.Timers:
                if (WatchTimer.TryParse(text, out var duration, out var name, out error))
                {
                    timers.Toggle(timers.Add(name, duration).Uid, utcNow().ToLocalTime());
                }
                break;
            default:
                return false;
        }
        Status = error;
        if (error.Length > 0)
        {
            return false;
        }
        Entry = string.Empty;
        Tick();
        return true;
    }

    /// <summary>Space: the stopwatch starts or stops, an alarm is switched, a timer starts or pauses.</summary>
    public void Toggle()
    {
        var now = utcNow().ToLocalTime();
        if (Page == WatchPage.Stopwatch)
        {
            stopwatch.Toggle(now);
        }
        else if (Page == WatchPage.Timers && _current is { } timer)
        {
            timers.Toggle(timer.Id, now);
        }
        else if (Page == WatchPage.Alarm && store.Alarms.FirstOrDefault(alarm => alarm.Uid == _current?.Id) is { } alarm)
        {
            store.ReplaceAlarm(alarm with { Enabled = !alarm.Enabled });
        }
        Tick();
    }

    public void Lap()
    {
        if (Page == WatchPage.Stopwatch)
        {
            stopwatch.Lap(utcNow().ToLocalTime());
            Tick();
        }
    }

    /// <summary>R: a stopped stopwatch goes back to zero; a timer starts again from its full time.</summary>
    public void Restart()
    {
        if (Page == WatchPage.Stopwatch && !stopwatch.IsRunning)
        {
            stopwatch.Reset();
        }
        else if (Page == WatchPage.Timers && _current is { } timer)
        {
            timers.Restart(timer.Id);
        }
        Tick();
    }

    public void AskRemove()
    {
        // The first clock is this computer's, which is not removed.
        if (Page != WatchPage.Stopwatch && _current is { Id.Length: > 0 } row)
        {
            _removing = row;
            Status = $"Remove {row.Text.Trim()}? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_removing is not { } row)
        {
            return;
        }
        _removing = null;
        Status = string.Empty;
        if (!yes)
        {
            return;
        }
        switch (Page)
        {
            case WatchPage.WorldClock:
                store.RemoveWorldClock(row.Id);
                break;
            case WatchPage.Alarm:
                store.RemoveAlarm(row.Id);
                break;
            default:
                timers.Remove(row.Id);
                break;
        }
        Tick();
    }

    /// <summary>On every idle pass: the times move.</summary>
    public void Tick()
    {
        var utc = utcNow();
        var now = utc.ToLocalTime();
        var rows = new List<WatchRow>();
        var big = WatchTimeZones.FormatTime(now);
        switch (Page)
        {
            case WatchPage.WorldClock:
                rows.AddRange(store.WorldClocks.Select(id => WatchTimeZones.TryFind(id, out var zone)
                    ? new WatchRow(id, $"{WatchTimeZones.FormatTime(WatchTimeZones.ConvertFromUtc(utc, zone))}  {id}")
                    : new WatchRow(id, $"--:--:--  {id}")));
                break;
            case WatchPage.Alarm:
                rows.AddRange(store.Alarms.Select(alarm => new WatchRow(alarm.Uid,
                    $"{alarm.Time.ToString("HH:mm", CultureInfo.InvariantCulture)}  {(alarm.Enabled ? "on " : "off")}  {alarm.DisplayLabel}")));
                break;
            case WatchPage.Stopwatch:
                big = WatchStopwatch.Format(stopwatch.Elapsed(now)) + (stopwatch.IsRunning ? "  running" : string.Empty);
                rows.AddRange(stopwatch.Laps.Select((lap, index) => new WatchRow($"lap{index}", $"Lap {index + 1}  {WatchStopwatch.Format(lap)}")));
                break;
            default:
                rows.AddRange(timers.Rows(now).Select(timer => new WatchRow(timer.Uid,
                    $"{WatchStopwatch.Format(timer.Remaining)}  {timer.State,-7}  {timer.Label}")));
                break;
        }
        Big = big;
        if (!rows.Select(row => row.Text).SequenceEqual(_rows.Select(row => row.Text)))
        {
            var keep = _current;
            Rows = rows;
            _current = rows.FirstOrDefault(row => row.Equals(keep)) ?? rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
        }
    }
}
