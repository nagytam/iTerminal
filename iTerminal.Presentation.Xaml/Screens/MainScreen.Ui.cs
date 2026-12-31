using iTerminal.Presentation.Services;
using System.Collections.Concurrent;
using iConsole.Commands;
using iTerminal.Presentation.Controls.Contents;

namespace iTerminal.Presentation.Xaml.Screens;

/// <summary>
/// Work from other threads, such as the assistant's actions, reaches the screen through here. It is queued and run on the screen's idle
/// pass, the one place the control tree is changed; a caller that needs the answer waits for it only as long as its limit.
/// </summary>
public sealed partial class MainScreen
{
    private readonly ConcurrentQueue<Action> _posted = new();

    /// <summary>Runs <paramref name="work"/> on the next idle pass, from any thread, without waiting for it.</summary>
    internal void PostToIdle(Action work) => _posted.Enqueue(work);

    /// <summary>
    /// Runs async work on the next idle pass and returns its result. When the pass does not take the work within <paramref name="limit"/>,
    /// the caller gets <paramref name="whenNotRun"/> and the work is never started.
    /// </summary>
    internal Task<T> RunOnIdleAsync<T>(Func<Task<T>> work, T whenNotRun, TimeSpan limit)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var claim = new IdleClaim();
        _posted.Enqueue(() =>
        {
            if (Interlocked.CompareExchange(ref claim.State, IdleClaim.Claimed, IdleClaim.Waiting) == IdleClaim.Waiting)
            {
                _ = RunWorkAsync(work, done);
            }
        });
        _ = Task.Delay(limit).ContinueWith(_ =>
        {
            if (Interlocked.CompareExchange(ref claim.State, IdleClaim.Abandoned, IdleClaim.Waiting) == IdleClaim.Waiting)
            {
                done.TrySetResult(whenNotRun);
            }
        }, TaskScheduler.Default);
        return done.Task;
    }

    /// <summary>Runs the work posted since the last idle pass, in the order they were posted. Called on the idle pass.</summary>
    private void RunPosted()
    {
        while (_posted.TryDequeue(out var work))
        {
            work();
        }
    }

    /// <summary>Runs async work and sets the caller's result from it, so an exception the work throws reaches the caller.</summary>
    private static async Task RunWorkAsync<T>(Func<Task<T>> work, TaskCompletionSource<T> done)
    {
        try
        {
            done.TrySetResult(await work());
        }
        catch (Exception exception)
        {
            done.TrySetException(exception);
        }
    }

    /// <summary>Puts the panel named <paramref name="panel"/> (<c>left</c> or <c>right</c>) in focus; any other name leaves the focus where it is.</summary>
    internal void FocusPanel(string panel)
    {
        if (panel == PanelNames.Left)
        {
            LeftPanel.Activate();
        }
        else if (panel == PanelNames.Right)
        {
            RightPanel.Activate();
        }
    }

    /// <summary>The XAML tool's command by its id (<c>Calculator</c>, <c>UnitConverter</c>, ...), or null when there is no such tool.</summary>
    internal ICommand? ToolCommand(string id) => _tools.GetValueOrDefault(id);

    /// <summary>The state of one posted request: waiting for the idle pass, taken by it, or given up by its caller.</summary>
    private sealed class IdleClaim
    {
        public const int Waiting = 0;
        public const int Claimed = 1;
        public const int Abandoned = 2;

        public int State = Waiting;
    }
}
