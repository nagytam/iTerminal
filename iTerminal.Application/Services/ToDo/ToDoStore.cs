using System.Text.Json;
using iTerminal.Application.Services;
using iTerminal.Domain.Model.ToDo;

namespace iTerminal.Application.Services.ToDo;

/// <summary>
/// The tasks the person keeps, as one JSON list in the settings table under <see cref="SettingsKey"/>. Kept
/// out of the database for the same reason as the calendar's meetings: a new table would change the
/// schema stamp and clear every cached table at start-up.
/// </summary>
/// <remarks>
/// The list dialog writes through this store on the UI thread and <see cref="TakeDueReminders"/> is called from the
/// reminder job's thread, so every member takes <c>_gate</c>.
/// </remarks>
public sealed class ToDoStore(ISettingsService settingsService)
{
    public const string SettingsKey = "ToDoTasks";

    private static readonly JsonSerializerOptions Json = new();

    private readonly Lock _gate = new();
    private readonly List<ToDoTask> _tasks = [];
    private bool _loaded;

    /// <summary>
    /// Open tasks first; then by due date with undated tasks last; then high priority ahead of normal ahead
    /// of low; then by subject. Done tasks stay in the list (Outlook keeps them) and sink below the open ones.
    /// </summary>
    public IReadOnlyList<ToDoTask> Visible(bool showCompleted)
    {
        lock (_gate)
        {
            EnsureLoaded();
            return _tasks
                .Where(t => showCompleted || !t.IsComplete)
                .OrderBy(t => t.IsComplete)
                .ThenBy(t => t.DueDate is null)
                .ThenBy(t => t.DueDate)
                .ThenBy(t => Rank(t.Priority))
                .ThenBy(t => t.Subject, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    public void Add(ToDoTask task)
    {
        lock (_gate)
        {
            EnsureLoaded();
            _tasks.Add(task);
            Save();
        }
    }

    /// <summary>Replaces the task with the same <see cref="ToDoTask.Id"/>.</summary>
    public void Update(ToDoTask task)
    {
        lock (_gate)
        {
            EnsureLoaded();
            var index = _tasks.FindIndex(t => t.Id == task.Id);
            if (index < 0)
            {
                return;
            }

            _tasks[index] = task;
            Save();
        }
    }

    public void Remove(Guid id)
    {
        lock (_gate)
        {
            EnsureLoaded();
            if (_tasks.RemoveAll(t => t.Id == id) > 0)
            {
                Save();
            }
        }
    }

    /// <summary>
    /// The open tasks whose reminder time has come by <paramref name="now"/>. Each is returned once: its reminder is
    /// cleared and saved in the same step, so a reminder is never given twice, even when the job and a restart race.
    /// </summary>
    public IReadOnlyList<ToDoTask> TakeDueReminders(DateTime now)
    {
        lock (_gate)
        {
            EnsureLoaded();
            var due = new List<ToDoTask>();
            for (var i = 0; i < _tasks.Count; i++)
            {
                var task = _tasks[i];
                if (!task.IsComplete && task.RemindAt is { } at && at <= now)
                {
                    due.Add(task);
                    _tasks[i] = task with { RemindAt = null };
                }
            }

            if (due.Count > 0)
            {
                Save();
            }

            return due;
        }
    }

    private static int Rank(ToDoPriority priority) => priority switch
    {
        ToDoPriority.High => 0,
        ToDoPriority.Normal => 1,
        _ => 2,
    };

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var json = settingsService.Get(SettingsKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                // A null entry ("[null]") is not a task; the rest of the list is still good.
                _tasks.AddRange((JsonSerializer.Deserialize<List<ToDoTask>>(json, Json) ?? []).Where(task => task is not null));
            }
        }
        catch (JsonException)
        {
            // A damaged value must not stop the list opening; the next save replaces it.
        }
    }

    private void Save()
    {
        settingsService.Set(SettingsKey, JsonSerializer.Serialize(_tasks, Json));
        settingsService.Write();
    }
}
