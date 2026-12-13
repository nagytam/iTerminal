using System.Globalization;
using iTerminal.Application.Services.ToDo;
using iTerminal.Domain.Model.ToDo;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One task in the list: its box, priority, subject, due date and reminder; an open task past its date says so.</summary>
public sealed record ToDoRow(ToDoTask Task, DateOnly Today)
{
    public override string ToString()
    {
        var priority = Task.Priority switch
        {
            ToDoPriority.High => "!",
            ToDoPriority.Low => "↓",
            _ => " ",
        };
        var due = Task.DueDate is { } date ? $"  due {date:yyyy-MM-dd}" + (!Task.IsComplete && date < Today ? " (overdue)" : string.Empty) : string.Empty;
        var remind = Task.RemindAt is { } at ? "  ~" + at.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : string.Empty;
        return $"[{(Task.IsComplete ? "x" : " ")}] {priority} {Task.Subject}{due}{remind}";
    }
}

/// <summary>What the entry line is typing.</summary>
public enum TaskEntryMode
{
    None,
    New,
    Edit,
    Reminder,
}

/// <summary>
/// Tools > Tasks: the task list, open tasks above the done ones. N, Enter or Insert types a new task (<c>!Subject @yyyy-MM-dd</c>: "!" is
/// high priority, "@" the due date); E or F2 changes the highlighted one; Space marks it done or open (done clears its reminder); P steps its
/// priority; R sets a reminder time (<c>15:30</c> or <c>2026-11-01T09:00</c>, empty clears it); D or Delete removes it after a y; H hides or
/// shows the done ones. The highlight follows the task, so it stays on it when the list re-sorts.
/// </summary>
public sealed class ToDoModel(ToDoStore store, iConsole.Services.IDateTimeProviderService clock) : ObservableModel
{
    public const string Footer = "N new  E edit  Space done  P priority  R remind  D delete  H done tasks  Esc close";

    private IReadOnlyList<ToDoRow> _rows = [];
    private ToDoRow? _current;
    private string _entry = string.Empty;
    private string _status = string.Empty;
    private bool _showDone = true;
    private TaskEntryMode _mode;
    private ToDoTask? _subject;
    private ToDoTask? _pendingDelete;

    public IReadOnlyList<ToDoRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public ToDoRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The entry line's text.</summary>
    public string Entry
    {
        get => _entry;
        set => Set(ref _entry, value);
    }

    /// <summary>What the entry line asks for.</summary>
    public string EntryLabel => _mode switch
    {
        TaskEntryMode.Reminder => "Remind at",
        TaskEntryMode.Edit => "Change",
        _ => "New task",
    };

    public TaskEntryMode Mode => _mode;

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingDelete is not null;

    /// <summary>The list read again from the store, the highlight kept on the same task.</summary>
    public void Load(Guid? select = null)
    {
        var today = DateOnly.FromDateTime(clock.Now);
        var keep = select ?? _current?.Task.Id;
        Rows = [.. store.Visible(_showDone).Select(task => new ToDoRow(task, today))];
        _current = Rows.FirstOrDefault(row => row.Task.Id == keep) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
        var open = store.Visible(false).Count;
        Status = $"{open} open, {store.Visible(true).Count - open} done" + (_showDone ? string.Empty : " (hidden)") + ".";
    }

    /// <summary>N: the entry line types a new task.</summary>
    public void BeginNew() => Begin(TaskEntryMode.New, null, string.Empty);

    /// <summary>E: the highlighted task goes into the entry line as it would be typed.</summary>
    public bool BeginEdit()
    {
        if (_current?.Task is not { } task)
        {
            return false;
        }
        Begin(TaskEntryMode.Edit, task, (task.Priority == ToDoPriority.High ? "!" : string.Empty)
            + task.Subject
            + (task.DueDate is { } due ? " @" + due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : string.Empty));
        return true;
    }

    /// <summary>R: the entry line reads the highlighted task's reminder time.</summary>
    public bool BeginReminder()
    {
        if (_current?.Task is not { } task)
        {
            return false;
        }
        Begin(TaskEntryMode.Reminder, task, task.RemindAt is { } at ? at.ToString(ToDoTask.ReminderFormat, CultureInfo.InvariantCulture) : string.Empty);
        Status = "A time (15:30) or a moment (2026-11-01T09:00); empty clears the reminder.";
        return true;
    }

    /// <summary>The entry line's Enter: the task added or changed, or the reminder set. False, with the reason, when the line does not read.</summary>
    public bool Commit()
    {
        switch (_mode)
        {
            case TaskEntryMode.Reminder when _subject is { } reminded:
                if (!ToDoTask.TryParseReminder(_entry, clock.Now, out var at, out var reminderError))
                {
                    Status = reminderError;
                    return false;
                }
                store.Update(reminded with { RemindAt = at });
                End();
                Load(reminded.Id);
                Status = at is null ? "Reminder cleared." : $"Reminder set for {at:yyyy-MM-dd HH:mm}.";
                return true;
            case TaskEntryMode.New or TaskEntryMode.Edit:
                var id = _subject?.Id ?? Guid.NewGuid();
                if (!ToDoTask.TryParse(_entry, id, clock.Now, out var task, out var error) || task is null)
                {
                    Status = error;
                    return false;
                }
                if (_subject is { } original)
                {
                    // Done stays done. The line can only say "!": without it a high task becomes normal, and a low one stays low.
                    var priority = task.Priority == ToDoPriority.High ? ToDoPriority.High
                        : original.Priority == ToDoPriority.High ? ToDoPriority.Normal : original.Priority;
                    store.Update(task with { IsComplete = original.IsComplete, Priority = priority, RemindAt = original.RemindAt });
                }
                else
                {
                    store.Add(task);
                }
                var added = _subject is null;
                End();
                Load(id);
                Status = added ? $"Added {task.Subject}." : $"Changed {task.Subject}.";
                return true;
        }
        return false;
    }

    /// <summary>Esc on the entry line: nothing is changed.</summary>
    public void Cancel()
    {
        End();
        Load();
    }

    /// <summary>Space: done or open again; a done task's reminder is cleared.</summary>
    public void Toggle()
    {
        if (_current?.Task is not { } task)
        {
            return;
        }
        store.Update(task with { IsComplete = !task.IsComplete, RemindAt = task.IsComplete ? task.RemindAt : null });
        Load(task.Id);
    }

    /// <summary>P: normal, high, low, and round.</summary>
    public void CyclePriority()
    {
        if (_current?.Task is not { } task)
        {
            return;
        }
        store.Update(task with { Priority = ToDoTask.NextPriority(task.Priority) });
        Load(task.Id);
    }

    /// <summary>H: the done tasks hidden or shown.</summary>
    public void ToggleDone()
    {
        _showDone = !_showDone;
        Load();
    }

    public void AskDelete()
    {
        if (_current?.Task is not { } task)
        {
            return;
        }
        _pendingDelete = task;
        Status = $"Delete the task {task.Subject}? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_pendingDelete is not { } task)
        {
            return;
        }
        _pendingDelete = null;
        if (yes)
        {
            store.Remove(task.Id);
            Load();
            Status = $"Deleted {task.Subject}.";
        }
        else
        {
            Status = "Kept.";
        }
    }

    private void Begin(TaskEntryMode mode, ToDoTask? subject, string text)
    {
        _mode = mode;
        _subject = subject;
        Entry = text;
        OnPropertyChanged(nameof(EntryLabel));
        Status = mode == TaskEntryMode.New ? "Type the task: !Subject @yyyy-MM-dd (! high priority, @ due date). Enter adds it, Esc cancels." : Status;
    }

    private void End()
    {
        _mode = TaskEntryMode.None;
        _subject = null;
        Entry = string.Empty;
        OnPropertyChanged(nameof(EntryLabel));
    }
}
