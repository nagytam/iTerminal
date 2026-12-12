using iTerminal.Presentation.Dialogs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Core.Dialogs;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

[TestClass]
public class ProcessManagerDialogTest
{
    private const int CpuColumn = 2;
    private const int MemoryColumn = 3;
    private const int AffinityColumn = 4;

    private static ProcessManagerDialog Create() =>
        new(Mock.Of<IBeepService>(), new ProcessService(), new DateTimeProviderService(), TestTheme(), new SystemTimeProvider());

    /// <summary>The dialog samples on a worker and applies the result from OnIdle, so the wait has to keep the idle pass running.</summary>
    private static Task WaitForDialogAsync(ProcessManagerDialog dialog, Func<bool> condition, string because) =>
        WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return condition();
        }, because);

    private static Task WaitForListAsync(ProcessManagerDialog dialog) =>
        WaitForDialogAsync(dialog, () => dialog.RowsForTest.Count > 2, "the process list to fill");

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListsTheRunningProcesses()
    {
        var dialog = Create();
        await ShowAsync(dialog);

        await WaitForListAsync(dialog);
        Assert.AreEqual("Process manager", dialog.Title);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShowsMemoryAndProcessorUseForEachProcess()
    {
        var dialog = Create();
        var root = await ShowAsync(dialog);

        // The processor share needs a second sample, so the first refresh after the list fills is the one that shows it.
        await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.CpuPercent is not null), "a processor share to be measured");
        var screen = Render(dialog);
        AssertScreenContains(screen, "CPU");
        AssertScreenContains(screen, "Memory");
        // The list is sorted by processor use, so on a busy machine the test host is not on the first screen; check the rows.
        string own = Process.GetCurrentProcess().ProcessName;
        Assert.IsTrue(dialog.RowsForTest.Any(p => p.Name == own), $"expected the process list to contain '{own}'.");
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBusiestProcessIsFirstByDefault()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.CpuPercent is not null), "a processor share to be measured");

        Assert.AreEqual(CpuColumn, dialog.SortColumnForTest);
        Assert.IsTrue(dialog.SortDescendingForTest);
        var cpu = dialog.RowsForTest.Select(p => p.CpuPercent ?? -1).ToList();
        CollectionAssert.AreEqual(cpu.OrderByDescending(v => v).ToList(), cpu);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFilterNarrowsTheList()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        var all = dialog.RowsForTest.Count;

        dialog.FilterBoxForTest.Text = Process.GetCurrentProcess().ProcessName;

        await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Count > 0 && dialog.RowsForTest.Count < all, "the filter to apply");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFilterThatMatchesNothingSaysSo()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        dialog.FilterBoxForTest.Text = "no-process-is-called-this-" + Guid.NewGuid().ToString("N");

        await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Count == 0, "the filter to empty the list");
        AssertScreenContains(Render(dialog), "No process matches the filter.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ArrowKeysMoveTheListWhileTheFilterHasFocus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        Assert.IsTrue(dialog.FilterBoxForTest.IsFocused, "the filter has focus from the start");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));

        Assert.AreEqual(1, (int)dialog.TableForTest.ScrollableModel.CursorPosition.Y);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlRightAndCtrlDownChangeTheSortWhileTheTableHasFocus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        dialog.TableForTest.SetFocus();

        // Right moves to Memory and keeps the order that suits it: the biggest first.
        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true)));
        Assert.AreEqual(MemoryColumn, dialog.SortColumnForTest);
        Assert.IsTrue(dialog.SortDescendingForTest);

        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.DownArrow, false, false, true)));
        Assert.IsFalse(dialog.SortDescendingForTest);

        // Right moves on to Affinity, then wraps around from the last column to the first.
        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true)));
        Assert.AreEqual(AffinityColumn, dialog.SortColumnForTest);
        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true)));
        Assert.AreEqual(0, dialog.SortColumnForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlLeftAndRightStayWithTheFilterWhileItHasFocus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        int before = dialog.SortColumnForTest;

        await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true));

        Assert.AreEqual(before, dialog.SortColumnForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheCursorStaysOnTheSameProcessWhenTheOrderChanges()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        dialog.TableForTest.SetFocus();
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        int chosen = dialog.TableForTest.SelectedRow!.Id;

        await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.RightArrow, false, false, true));
        dialog.OnIdle();

        Assert.AreEqual(chosen, dialog.TableForTest.SelectedRow!.Id);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReopeningDoesNotMultiplyTheFilterHandlers()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        dialog.OnInitializeLayout();
        dialog.OnInitializeLayout();
        var changes = 0;
        dialog.TableForTest.ScrollableModel.PropertyChanged += (_, _) => changes++;

        dialog.FilterBoxForTest.Text = "x";
        dialog.OnIdle();

        // One rebuild per keystroke, however many times the dialog was laid out.
        Assert.IsTrue(changes <= 6, $"{changes} scroll-model changes for one keystroke");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeClosesIt()
    {
        var dialog = Create();
        var root = await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlEndAndCtrlHomeJumpToTheLastAndFirstProcessWhileTheFilterHasFocus()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);
        int last = dialog.RowsForTest.Count - 1;

        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.End, false, false, true)));
        Assert.AreEqual(last, (int)dialog.TableForTest.ScrollableModel.CursorPosition.Y);

        Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.Home, false, false, true)));
        Assert.AreEqual(0, (int)dialog.TableForTest.ScrollableModel.CursorPosition.Y);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task PlainEndStaysWithTheFilterBox()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        await dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.End, false, false, false));

        Assert.AreEqual(0, (int)dialog.TableForTest.ScrollableModel.CursorPosition.Y);
    }

    [TestMethod]
    public void FormatAffinityWritesTheProcessorsInRanges()
    {
        Assert.AreEqual("all", ProcessManagerDialog.FormatAffinity(0xFF, 8));
        Assert.AreEqual("0-1,3,6", ProcessManagerDialog.FormatAffinity(0b0100_1011, 8));
        Assert.AreEqual("none", ProcessManagerDialog.FormatAffinity(0, 8));
        Assert.AreEqual("none", ProcessManagerDialog.FormatAffinity(0x1_0000_0000, 8), "processors the machine does not have are ignored");
        Assert.AreEqual("-", ProcessManagerDialog.FormatAffinity(null, 8));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShowsTheProcessorAffinityOfEachProcess()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        Assert.IsTrue(dialog.RowsForTest.Any(p => p.AffinityMask is not null), "the samples carry the affinity");
        AssertScreenContains(Render(dialog), "Affinity");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task PauseHoldsTheListUntilResumed()
    {
        var dialog = Create();
        var root = await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        await dialog.PauseButtonForTest.TriggerHotKeyAsync();
        Assert.IsTrue(dialog.IsPausedForTest);
        Assert.AreEqual("Resume", dialog.PauseButtonForTest.Title);
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "Paused");

        using Process sleeper = StartSleeper();
        try
        {
            // Wait longer than the refresh interval: a running dialog would have listed the new process by now.
            await Task.Delay(ProcessManagerDialog.RefreshInterval * 2.5);
            dialog.OnIdle();
            Assert.IsFalse(dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "a paused list does not pick up new processes");

            await dialog.PauseButtonForTest.TriggerHotKeyAsync();
            Assert.IsFalse(dialog.IsPausedForTest);
            Assert.AreEqual("Pause", dialog.PauseButtonForTest.Title);
            await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "the list to pick up the process after resume");
        }
        finally
        {
            if (!sleeper.HasExited)
            {
                sleeper.Kill();
            }
        }
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KillRemovesTheProcessFromAPausedListAtOnce()
    {
        using Process sleeper = StartSleeper();
        try
        {
            var dialog = Create();
            await ShowAsync(dialog);
            await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "the started process to be listed");
            await dialog.PauseButtonForTest.TriggerHotKeyAsync();
            // The pause hotkey moves the focus to its button, so the process is chosen again on the table.
            SelectProcess(dialog, sleeper.Id);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete));
            await dialog.HandleKeyEventAsync(new KeyEvent('y', ConsoleKey.Y, false, false, false));

            await WaitUntilAsync(() => sleeper.HasExited, "the process to end after y", 10_000);
            await WaitForDialogAsync(dialog, () => !dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "the ended process to leave the paused list");
            Assert.IsTrue(dialog.IsPausedForTest, "the kill keeps the list paused");
        }
        finally
        {
            if (!sleeper.HasExited)
            {
                sleeper.Kill();
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SummaryTotalsTheProcessesShown()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        var screen = Render(dialog);
        AssertScreenContains(screen, $"{dialog.RowsForTest.Count} of ");
        AssertScreenContains(screen, "memory");
        AssertScreenContains(screen, "CPU");
    }

    private static Process StartSleeper() =>
        Process.Start(new ProcessStartInfo(OperatingSystem.IsWindows() ? "ping" : "sleep", OperatingSystem.IsWindows() ? "-n 120 127.0.0.1" : "120")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        })!;

    /// <summary>Moves the cursor onto the row of the process with <paramref name="id"/> and gives the table the focus.</summary>
    private static void SelectProcess(ProcessManagerDialog dialog, int id)
    {
        int index = dialog.RowsForTest.ToList().FindIndex(p => p.Id == id);
        Assert.IsTrue(index >= 0, $"expected process {id} in the list.");
        dialog.TableForTest.ScrollableModel.CursorPosition.Y = index;
        dialog.TableForTest.SetFocus();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DeleteAsksBeforeEndingTheSelectedProcessAndYEndsIt()
    {
        using Process sleeper = StartSleeper();
        try
        {
            var dialog = Create();
            await ShowAsync(dialog);
            await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "the started process to be listed");
            SelectProcess(dialog, sleeper.Id);

            Assert.IsTrue(await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete)));
            Assert.IsTrue(dialog.IsAskingToKillForTest, "Delete asks first");
            Assert.IsFalse(sleeper.HasExited, "nothing ends before the answer");

            Assert.IsTrue(await dialog.HandleKeyEventAsync(new KeyEvent('y', ConsoleKey.Y, false, false, false)));
            Assert.IsFalse(dialog.IsAskingToKillForTest);
            await WaitUntilAsync(() => sleeper.HasExited, "the process to end after y", 10_000);
        }
        finally
        {
            if (!sleeper.HasExited)
            {
                sleeper.Kill();
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnyAnswerOtherThanYLeavesTheProcessRunning()
    {
        using Process sleeper = StartSleeper();
        try
        {
            var dialog = Create();
            await ShowAsync(dialog);
            await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.Id == sleeper.Id), "the started process to be listed");
            SelectProcess(dialog, sleeper.Id);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete));
            await dialog.HandleKeyEventAsync(new KeyEvent('n', ConsoleKey.N, false, false, false));

            Assert.IsFalse(dialog.IsAskingToKillForTest);
            Assert.IsFalse(sleeper.HasExited, "n keeps the process");
        }
        finally
        {
            if (!sleeper.HasExited)
            {
                sleeper.Kill();
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheProcessManagerDoesNotOfferToEndItself()
    {
        var dialog = Create();
        await ShowAsync(dialog);
        await WaitForDialogAsync(dialog, () => dialog.RowsForTest.Any(p => p.Id == Environment.ProcessId), "the own process to be listed");
        SelectProcess(dialog, Environment.ProcessId);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete));

        Assert.IsFalse(dialog.IsAskingToKillForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscTakesTheKillQuestionDownAndKeepsTheDialogOpen()
    {
        var dialog = Create();
        var root = await ShowAsync(dialog);
        await WaitForListAsync(dialog);

        // Ask about another process, so the question is up when Esc arrives; the own process is never offered.
        var other = dialog.RowsForTest.First(p => p.Id != Environment.ProcessId);
        SelectProcess(dialog, other.Id);
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Delete));
        Assert.IsTrue(dialog.IsAskingToKillForTest);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(dialog.IsAskingToKillForTest);
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog), "the first Esc leaves the dialog open");
    }
}
