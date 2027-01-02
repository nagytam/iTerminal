using iConsole.Tasks;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// One copy, move or paste from the panels, run as a background task of the <see cref="TaskManager"/> so that it waits in the same queue as
/// every other task: the Task Manager pauses it, moves it earlier or later, and cancels it. All transfers share one lane, so they run one
/// after another, and each opens its progress window when it starts. Cancelling either the task or its progress window cancels the other.
/// </summary>
public sealed class TransferRunTask : BackgroundTask
{
    /// <summary>The lane every transfer runs in: one transfer at a time.</summary>
    public const string TransferLane = "transfers";

    private readonly TransferProgressModel _progress;
    private readonly Func<PauseGate, Task> _body;
    private readonly Action? _started;

    /// <param name="title">The operation's name, as the Task Manager lists it.</param>
    /// <param name="progress">The progress window's state; the run reports to it and finishes it.</param>
    /// <param name="body">The transfer itself. It checks the gate between its rows, so a paused transfer waits there.</param>
    /// <param name="started">Called on the worker when the transfer starts, to open its progress window.</param>
    public TransferRunTask(string title, TransferProgressModel progress, Func<PauseGate, Task> body, Action? started = null)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(body);
        Name = title;
        Description = title;
        _progress = progress;
        _body = body;
        _started = started;
    }

    public override string? Lane => TransferLane;

    public override async Task ExecuteAsync()
    {
        // The progress window's Esc ends the task, and the Task Manager's cancel ends the window's run.
        using var cancelWithWindow = CancellationToken.Register(_progress.Cancel);
        using var cancelWithTask = _progress.Token.Register(() => CancellationTokenSource.Cancel());
        try
        {
            _started?.Invoke();
            await _body(PauseGate);
        }
        catch (OperationCanceledException)
        {
            // A cancel is the user's own: the run ends as cancelled rather than failed.
        }
        finally
        {
            _progress.Finish();
        }
    }
}
