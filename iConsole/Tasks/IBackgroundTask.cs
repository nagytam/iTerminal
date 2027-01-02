namespace iConsole.Tasks;

public interface IBackgroundTask
{
    string Name { get; }
    string DisplayName { get; }
    TaskPriority Priority { get; }
    CancellationTokenSource CancellationTokenSource { get; }

    /// <summary>Where the task is paused and resumed; the task checks it at its checkpoints.</summary>
    PauseGate PauseGate { get; }

    /// <summary>
    /// The lane the task runs in, or null for none. Two tasks in one lane never run at once: the second waits in the queue until the
    /// first has finished, so work that must go one after another (copies into one drive) is queued rather than overlapped.
    /// </summary>
    string? Lane => null;
    Task RunAsync();
}