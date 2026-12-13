using System.Globalization;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>An alarm of the list: on or off, its time and its label.</summary>
public sealed record AlarmRow(WatchAlarm Alarm)
{
    public override string ToString() => $"{(Alarm.Enabled ? "on" : "off"),-4}  {Alarm.Time.ToString("HH:mm", CultureInfo.InvariantCulture)}  {Alarm.DisplayLabel}";
}

/// <summary>
/// The alarms, kept in the settings by the application's <see cref="WatchStore"/>, in time order, with the next one that will ring above
/// the list. An alarm rings every day at its time while it is on; the entry box adds one (<c>07:30 Wake up</c>), Space switches the one
/// under the cursor on or off, and Del removes it after a y.
/// </summary>
public sealed class AlarmsModel(WatchStore store, IDateTimeProviderService clock) : ObservableModel
{
    private IReadOnlyList<AlarmRow> _rows = [];
    private AlarmRow? _current;
    private string _entry = string.Empty;
    private string _message = string.Empty;
    private string? _asked;

    public IReadOnlyList<AlarmRow> Alarms
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public AlarmRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The next alarm to ring and how long until it does, or that none is set.</summary>
    public string Heading
    {
        get
        {
            var now = clock.Now;
            var next = _rows.Select(row => row.Alarm).Where(alarm => alarm.Enabled)
                .Select(alarm => (Alarm: alarm, Until: UntilNext(alarm, now))).OrderBy(entry => entry.Until).ToList();
            return next.Count == 0
                ? "No alarm is set"
                : $"Next alarm: {next[0].Alarm.Time.ToString("HH:mm", CultureInfo.InvariantCulture)}, in {Countdown.Format(next[0].Until)}";
        }
    }

    /// <summary>The alarm typed: HH:mm, then a label.</summary>
    public string Entry
    {
        get => _entry;
        set
        {
            if (Set(ref _entry, value ?? string.Empty))
            {
                Message = string.Empty;
            }
        }
    }

    /// <summary>Why the entry was refused, or the question before a removal.</summary>
    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public bool IsAsking => _asked is not null;

    public static string Empty => " No alarms. Type one above, e.g. 07:30 Wake up, and press Enter.";

    public static string Footer => "Enter add  Tab list  Space on/off  Del remove  Esc close";

    /// <summary>Adds the alarm typed; false, with the reason in <see cref="Message"/>, when it cannot be read.</summary>
    public bool Add()
    {
        if (!WatchAlarm.TryParse(_entry, out var time, out var label, out var error))
        {
            Message = error;
            return false;
        }
        var alarm = store.AddAlarm(time, label);
        Entry = string.Empty;
        Refresh();
        Current = _rows.FirstOrDefault(row => row.Alarm.Uid == alarm.Uid) ?? _current;
        return true;
    }

    /// <summary>Space: the alarm under the cursor on or off.</summary>
    public void Toggle()
    {
        if (_current is { } row)
        {
            store.ReplaceAlarm(row.Alarm with { Enabled = !row.Alarm.Enabled });
            Refresh();
        }
    }

    /// <summary>Del: asks about the alarm under the cursor; the next key answers.</summary>
    public void AskRemove()
    {
        if (_current is { } row)
        {
            _asked = row.Alarm.Uid;
            Message = $"Remove \"{row.Alarm.DisplayLabel}\"? y removes it, any other key keeps it.";
        }
    }

    public void Answer(bool remove)
    {
        if (remove && _asked is { } uid)
        {
            store.RemoveAlarm(uid);
        }
        _asked = null;
        Message = string.Empty;
        Refresh();
    }

    /// <summary>Reads the alarms again, in time order then by label, keeping the cursor on the same alarm; the heading counts down.</summary>
    public void Refresh()
    {
        AlarmRow[] rows = [.. store.Alarms.OrderBy(alarm => alarm.Time).ThenBy(alarm => alarm.Label, StringComparer.Ordinal).Select(alarm => new AlarmRow(alarm))];
        if (!rows.SequenceEqual(_rows))
        {
            var uid = _current?.Alarm.Uid;
            Alarms = rows;
            Current = rows.FirstOrDefault(row => row.Alarm.Uid == uid) ?? rows.FirstOrDefault();
        }
        OnPropertyChanged(nameof(Heading));
    }

    /// <summary>
    /// How long until the alarm next rings, in whole minutes the way it is set: one whose minute has passed today waits for tomorrow,
    /// and one that has already rung today too.
    /// </summary>
    private static TimeSpan UntilNext(WatchAlarm alarm, DateTime now)
    {
        var until = alarm.Time.ToTimeSpan() - new TimeSpan(now.Hour, now.Minute, 0);
        if (until < TimeSpan.Zero || (until == TimeSpan.Zero && alarm.LastRungOn == DateOnly.FromDateTime(now)))
        {
            until += TimeSpan.FromDays(1);
        }
        return until;
    }
}
