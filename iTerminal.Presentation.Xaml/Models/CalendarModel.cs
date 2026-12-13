using System.Globalization;
using iTerminal.Application.Services.NetworkTime;
using iTerminal.Presentation.Model.Calendar;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One meeting of the chosen day.</summary>
public sealed record MeetingRow(Meeting Meeting)
{
    public override string ToString() => Meeting.Describe();
}

/// <summary>
/// Ctrl+D: the month, the meetings of the chosen day and the clock's offset from the time server. A meeting is typed as
/// "HH:mm [minutes] title". The chosen day is in brackets and a day with meetings has a star.
/// </summary>
public sealed class CalendarModel : ObservableModel
{
    public const string Footer = "Arrows day  PgUp/PgDn month  N add  E edit  Del delete  S sync";

    private readonly MeetingStore _store;
    private readonly INetworkTimeService _time;
    private readonly DateOnly _today;
    private DateOnly _day;
    private IReadOnlyList<string> _month = [];
    private IReadOnlyList<MeetingRow> _meetings = [];
    private MeetingRow? _current;
    private string _entry = string.Empty;
    private string _status = string.Empty;
    private Meeting? _editing;
    private Meeting? _deleting;
    private Task<NetworkTimeSample>? _sync;

    public CalendarModel(MeetingStore store, INetworkTimeService time, DateTime now)
    {
        _store = store;
        _time = time;
        _today = DateOnly.FromDateTime(now);
        _day = _today;
        Show();
    }

    public DateOnly Day => _day;

    public IReadOnlyList<string> Month
    {
        get => _month;
        private set
        {
            _month = value;
            OnPropertyChanged(nameof(Month));
        }
    }

    public IReadOnlyList<MeetingRow> Meetings
    {
        get => _meetings;
        private set
        {
            _meetings = value;
            OnPropertyChanged(nameof(Meetings));
        }
    }

    public MeetingRow? Current { get => _current; set => Set(ref _current, value); }

    public string Entry { get => _entry; set => Set(ref _entry, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool IsAsking => _deleting is not null;

    public void MoveDays(int days) => MoveTo(_day.AddDays(days));

    public void MoveMonths(int months) => MoveTo(_day.AddMonths(months));

    public void GoToToday() => MoveTo(_today);

    public void ChooseMeeting(int step)
    {
        if (_meetings.Count == 0)
        {
            return;
        }
        var at = _current is null ? 0 : Math.Clamp(_meetings.ToList().IndexOf(_current) + step, 0, _meetings.Count - 1);
        _current = _meetings[at];
        OnPropertyChanged(nameof(Current));
    }

    public void BeginAdd()
    {
        _editing = null;
        Entry = string.Empty;
        Status = "Start time, optional minutes and a title, e.g. 14:30 45 Standup";
    }

    public bool BeginEdit()
    {
        if (_current?.Meeting is not { } meeting)
        {
            return false;
        }
        _editing = meeting;
        Entry = $"{meeting.Start:HH\\:mm} {meeting.DurationMinutes} {meeting.Title}";
        Status = "Change it, then Enter.";
        return true;
    }

    /// <summary>Saves what is typed; false, with the reason, when it is not a meeting.</summary>
    public bool Save()
    {
        if (!Meeting.TryParse(_entry, _day, out var meeting, out var error))
        {
            Status = error;
            return false;
        }
        var stored = _editing is { } old ? _store.Replace(old, meeting! with { Uid = old.Uid }) : _store.Add(meeting!);
        _editing = null;
        Entry = string.Empty;
        Status = "Saved.";
        Show(stored);
        return true;
    }

    public void CancelEntry()
    {
        _editing = null;
        Entry = string.Empty;
        Status = string.Empty;
    }

    public void AskDelete()
    {
        if (_current?.Meeting is { } meeting)
        {
            _deleting = meeting;
            Status = $"Delete \"{meeting.Title}\"? (y/n)";
        }
    }

    public void Answer(bool yes)
    {
        if (_deleting is not { } meeting)
        {
            return;
        }
        _deleting = null;
        Status = string.Empty;
        if (yes)
        {
            _store.Remove(meeting);
            Show();
        }
    }

    public void Sync()
    {
        if (_sync is null)
        {
            Status = "Asking the time server…";
            _sync = Task.Run(() => _time.QueryAsync());
        }
    }

    public void Tick()
    {
        if (_sync is { IsCompleted: true } done)
        {
            _sync = null;
            Status = done.IsFaulted
                ? done.Exception!.GetBaseException().Message
                : $"{done.Result.Server}: the clock is {done.Result.Offset.TotalSeconds:+0.000;-0.000} s off.";
        }
    }

    private void MoveTo(DateOnly day)
    {
        _day = day;
        _editing = null;
        Status = string.Empty;
        Show();
    }

    private void Show(Meeting? chosen = null)
    {
        var first = new DateOnly(_day.Year, _day.Month, 1);
        var lines = new List<string> { first.ToString("MMMM yyyy", CultureInfo.InvariantCulture), " Mo  Tu  We  Th  Fr  Sa  Su" };
        var week = new string(' ', 4 * (((int)first.DayOfWeek + 6) % 7));
        for (var day = first; day.Month == first.Month; day = day.AddDays(1))
        {
            var number = day.Day.ToString(CultureInfo.InvariantCulture).PadLeft(2);
            week += (day == _day ? $"[{number}" : $" {number}") + (day == _day ? "]" : _store.On(day).Count > 0 ? "*" : " ");
            if (day.DayOfWeek == DayOfWeek.Sunday)
            {
                lines.Add(week);
                week = string.Empty;
            }
        }
        if (week.Length > 0)
        {
            lines.Add(week);
        }
        Month = lines;
        Meetings = [.. _store.On(_day).Select(meeting => new MeetingRow(meeting))];
        _current = Meetings.FirstOrDefault(row => row.Meeting == chosen) ?? Meetings.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
    }
}
