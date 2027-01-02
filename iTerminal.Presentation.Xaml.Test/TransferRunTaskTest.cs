using iConsole.Tasks;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class TransferRunTaskTest
{
    [TestMethod]
    public void Lane_IsTheSharedTransferLane()
    {
        var task = new TransferRunTask("Copy", new TransferProgressModel("Copy", "Copying"), _ => Task.CompletedTask);

        Assert.AreEqual(TransferRunTask.TransferLane, task.Lane);
    }

    [Timeout(30_000)]
    [TestMethod]
    public async Task Run_OpensItsWindowBeforeTheBody_AndFinishesTheWindowAfter()
    {
        var progress = new TransferProgressModel("Copy", "Copying");
        var order = new List<string>();
        var task = new TransferRunTask("Copy", progress, _ =>
        {
            order.Add("body");
            return Task.CompletedTask;
        }, () => order.Add("started"));

        await task.RunAsync();

        CollectionAssert.AreEqual(new[] { "started", "body" }, order);
        Assert.IsTrue(progress.Finished);
        Assert.AreEqual(iConsole.Data.TaskStatus.Completed, task.Status);
    }

    /// <summary>Esc in the progress window ends the task, and the task's own cancel ends the window's run.</summary>
    [Timeout(30_000)]
    [TestMethod]
    public async Task CancellingTheWindow_CancelsTheTask()
    {
        var progress = new TransferProgressModel("Copy", "Copying");
        var task = new TransferRunTask("Copy", progress, gate => Task.Delay(Timeout.Infinite, progress.Token));

        var run = task.RunAsync();
        progress.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsTrue(task.CancellationTokenSource.IsCancellationRequested);
        Assert.AreEqual(iConsole.Data.TaskStatus.Canceled, task.Status);
        Assert.IsTrue(progress.Finished);
    }

    [Timeout(30_000)]
    [TestMethod]
    public async Task CancellingTheTask_CancelsTheWindow()
    {
        var progress = new TransferProgressModel("Copy", "Copying");
        var task = new TransferRunTask("Copy", progress, gate => Task.Delay(Timeout.Infinite, progress.Token));

        var run = task.RunAsync();
        task.CancellationTokenSource.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsTrue(progress.Token.IsCancellationRequested);
        Assert.AreEqual(iConsole.Data.TaskStatus.Canceled, task.Status);
    }

    [Timeout(30_000)]
    [TestMethod]
    public async Task PausedBeforeTheBodyWaits_UntilResumed()
    {
        var progress = new TransferProgressModel("Copy", "Copying");
        var task = new TransferRunTask("Copy", progress, gate => gate.WaitWhilePausedAsync(CancellationToken.None));
        task.PauseGate.Pause();

        var run = task.RunAsync();
        await Task.Delay(100);
        Assert.IsFalse(run.IsCompleted, "The body ran while the task was paused.");

        task.PauseGate.Resume();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.AreEqual(iConsole.Data.TaskStatus.Completed, task.Status);
    }
}
