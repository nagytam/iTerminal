using iConsole.Controls;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Application.Services.Watch;
using iTerminal.Domain.Model.Watch;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A countdown of the list: its state, the time left and its label.</summary>
public sealed record TimerRow(WatchTimerRow Row)
{
    public override string ToString()
    {
        var state = Row.State switch
        {
            WatchTimerState.Running => "Running",
            WatchTimerState.Paused => "Paused",
            WatchTimerState.Done => "Done",
            _ => "Ready",
        };
        return $"{state,-8} {Countdown.Format(Row.Remaining),8}  {(Row.Label.Length == 0 ? "Timer" : Row.Label)}";
    }
}

/// <summary>
/// The countdowns of this session, over the application's <see cref="WatchTimers"/>: a new one starts at once from the entry box
/// (<c>5 Tea</c> for five minutes, <c>05:00 Eggs</c> in m:ss), and the one under the cursor is paused or resumed, restarted, or removed
/// after a y. The rows are read again on the idle passes, as the times count down.
/// </summary>
public sealed class TimersModel(WatchTimers timers, IDateTimeProviderService clock) : ObservableModel
{
    private IReadOnlyList<TimerRow> _rows = [];
    private TimerRow? _current;
    private string _entry = string.Empty;
    private string _message = string.Empty;
    private string? _asked;

    public IReadOnlyList<TimerRow> Timers
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public TimerRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The new timer typed: minutes or m:ss, then a label.</summary>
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

    public static string Empty => " No timers. Type one above, e.g. 5 Tea or 05:00 Eggs, and press Enter.";

    public static string Footer => "Enter start  Tab list  Space pause/resume  R restart  Del remove  Esc close";

    /// <summary>Starts the timer typed; false, with the reason in <see cref="Message"/>, when it cannot be read.</summary>
    public bool Add()
    {
        if (!WatchTimer.TryParse(_entry, out var duration, out var label, out var error))
        {
            Message = error;
            return false;
        }
        // A new timer starts at once: typing a duration is asking for it to run.
        var timer = timers.Add(label, duration);
        timers.Toggle(timer.Uid, clock.Now);
        Entry = string.Empty;
        Refresh();
        Current = _rows.FirstOrDefault(row => row.Row.Uid == timer.Uid) ?? _current;
        return true;
    }

    public void Toggle() => OnCurrent(uid => timers.Toggle(uid, clock.Now));

    public void Restart() => OnCurrent(timers.Restart);

    /// <summary>Del: asks about the timer under the cursor; the next key answers.</summary>
    public void AskRemove()
    {
        if (_current is { } row)
        {
            _asked = row.Row.Uid;
            Message = $"Remove \"{(row.Row.Label.Length == 0 ? "Timer" : row.Row.Label)}\"? y removes it, any other key keeps it.";
        }
    }

    public void Answer(bool remove)
    {
        if (remove && _asked is { } uid)
        {
            timers.Remove(uid);
        }
        _asked = null;
        Message = string.Empty;
        Refresh();
    }

    /// <summary>Reads the rows again when anything shown changed, keeping the cursor on the same timer.</summary>
    public void Refresh()
    {
        TimerRow[] rows = [.. timers.Rows(clock.Now).Select(row => new TimerRow(row))];
        if (rows.Select(row => row.ToString()).SequenceEqual(_rows.Select(row => row.ToString())))
        {
            return;
        }
        var uid = _current?.Row.Uid;
        Timers = rows;
        Current = rows.FirstOrDefault(row => row.Row.Uid == uid) ?? rows.FirstOrDefault();
    }

    private void OnCurrent(Action<string> action)
    {
        if (_current is { } row)
        {
            action(row.Row.Uid);
            Refresh();
        }
    }
}
