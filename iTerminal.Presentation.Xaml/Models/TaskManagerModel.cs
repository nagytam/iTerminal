using iConsole.Data;
using iConsole.Localization;
using iConsole.Tasks;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A background task of the list, and whether it was paused when the list was read.</summary>
public sealed record TaskRow(IBackgroundTask Task, bool Paused)
{
    public override string ToString() => (Paused ? iConsole.Localization.UiText.Get("Tasks.Paused", "[paused]") + " " : string.Empty) + Task.DisplayName;
}

/// <summary>
/// The task manager: the background tasks of the <see cref="TaskManager"/>, read again on the dialog's idle passes since the workers
/// change the list from their own threads. P pauses or resumes the task under the cursor, Ctrl+Up/Down moves a queued one, and Del asks
/// before it cancels one, since cancelling throws away what it has done.
/// </summary>
public sealed class TaskManagerModel(TaskManager tasks) : ObservableModel
{
    private IReadOnlyList<TaskRow> _rows = [];
    private TaskRow? _current;
    private IBackgroundTask? _asked;

    public IReadOnlyList<TaskRow> Tasks
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public TaskRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The dialog's title: the count, or the question while a cancel waits for its answer.</summary>
    public string Title => _asked is { } asked
        ? string.Format(UiText.Get("Dialog.TaskManagerCancelQuestion", "Cancel \"{0}\"?"), asked.DisplayName)
        : string.Format(UiText.Get("Dialog.TaskManagerTitle", "Task Manager ({0})"), _rows.Count);

    public bool IsAsking => _asked is not null;

    public static string Empty => UiText.Get("Empty.Tasks", " No background tasks are running.") + "  " + UiText.Get("Hint.Part.EscClose", "Esc:close");

    /// <summary>Reads the tasks again, when they or their pause states changed, keeping the cursor on the same task.</summary>
    public void Refresh()
    {
        TaskRow[] rows = [.. tasks.Tasks.AsSnapshot().Select(task => new TaskRow(task, task.PauseGate.IsPaused))];
        if (rows.SequenceEqual(_rows))
        {
            return;
        }
        var cursor = _current?.Task;
        Tasks = rows;
        Current = rows.FirstOrDefault(row => ReferenceEquals(row.Task, cursor)) ?? rows.FirstOrDefault();
        OnPropertyChanged(nameof(Title));
    }

    public void TogglePause()
    {
        if (_current is { } row)
        {
            tasks.SetPaused(row.Task, !row.Task.PauseGate.IsPaused);
            Refresh();
        }
    }

    public void Move(bool earlier)
    {
        if (_current is { } row)
        {
            tasks.MoveInQueue(row.Task, earlier);
            Refresh();
        }
    }

    /// <summary>Del: asks about the task under the cursor; the next key answers.</summary>
    public void AskCancel()
    {
        _asked = _current?.Task;
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsAsking));
    }

    /// <summary>The answer: true cancels the task asked about, false keeps it running.</summary>
    public async Task AnswerAsync(bool cancel)
    {
        var asked = _asked;
        _asked = null;
        if (cancel && asked is not null)
        {
            await asked.CancellationTokenSource.CancelAsync();
        }
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsAsking));
    }
}
