using iConsole.Controls.Diff;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test;

/// <summary>Diff/Merge files: copying a difference between the two files, undoing it, and writing a file back after a Y.</summary>
[TestClass]
public class DiffMergeModelTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void Setup() => _folder = Path.Combine(Path.GetTempPath(), "diffmerge-" + Guid.NewGuid().ToString("N"));

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>
    /// Runs the idle passes until <paramref name="done"/> says the model has finished what it started, or the time is up. The
    /// condition is asked once per pass, so one that takes a pending result (<see cref="DiffMergeModel.TakeRows"/>) sees it once.
    /// </summary>
    private static void Pump(DiffMergeModel model, Func<bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            model.Tick();
            if (done())
            {
                return;
            }
            Assert.IsTrue(DateTime.UtcNow < until, "the model did not finish in time");
            Thread.Sleep(5);
        }
    }

    private DiffMergeModel Open(string leftText, string rightText, out string left, out string right)
    {
        Directory.CreateDirectory(_folder);
        left = Path.Combine(_folder, "left.txt");
        right = Path.Combine(_folder, "right.txt");
        File.WriteAllText(left, leftText);
        File.WriteAllText(right, rightText);
        var model = new DiffMergeModel(left, right);
        model.Start();
        Pump(model, () => model.Status.Contains("difference", StringComparison.Ordinal) || model.Status.Contains("identical", StringComparison.Ordinal));
        return model;
    }

    private static void WaitForRows(DiffMergeModel model, out IReadOnlyList<DiffRow> rows)
    {
        IReadOnlyList<DiffRow>? taken = null;
        Pump(model, () => model.TakeRows(out taken, out _));
        rows = taken!;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CopyingALeftDifferenceToTheRightLeavesTheFilesEqualAndUndoRestoresIt()
    {
        var model = Open("a\nb\nc\n", "a\nX\nc\n", out _, out _);
        WaitForRows(model, out _);

        Assert.IsTrue(model.CopyDifference(1, MergeSide.Left));
        WaitForRows(model, out var rows);
        Assert.IsTrue(rows.All(row => row.Kind == DiffRowKind.Same), "after the copy the two sides match");
        Assert.IsTrue(model.HasUnsavedChanges);

        Assert.IsTrue(model.Undo());
        WaitForRows(model, out rows);
        Assert.IsTrue(rows.Any(row => row.Kind == DiffRowKind.Changed), "undo brings the difference back");
        Assert.IsFalse(model.HasUnsavedChanges);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WritingARequestedFileAsksFirstAndKeepsItsLineEnding()
    {
        var model = Open("a\r\nb\r\n", "a\r\nX\r\n", out _, out var right);
        WaitForRows(model, out _);
        Assert.IsTrue(model.CopyDifference(1, MergeSide.Left));
        WaitForRows(model, out _);

        Assert.IsTrue(model.RequestSave(MergeSide.Right));
        Assert.AreEqual(MergePrompt.SaveRight, model.Prompt);
        Assert.AreEqual("a\r\nX\r\n", File.ReadAllText(right), "nothing is written before the answer");

        model.Answer(yes: true);
        Pump(model, () => !model.HasUnsavedChanges);
        Assert.AreEqual("a\r\nb\r\n", File.ReadAllText(right));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnyAnswerOtherThanYesWritesNothing()
    {
        var model = Open("a\n", "b\n", out _, out var right);
        WaitForRows(model, out _);
        Assert.IsTrue(model.CopyDifference(0, MergeSide.Left));
        WaitForRows(model, out _);
        Assert.IsTrue(model.RequestSave(MergeSide.Right));
        model.Answer(yes: false);
        Assert.AreEqual(MergePrompt.None, model.Prompt);
        Assert.AreEqual("b\n", File.ReadAllText(right), "a No leaves the file as it was");
        Assert.IsTrue(model.HasUnsavedChanges, "the merged text is still there to save");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CopyingWhereThereIsNoDifferenceChangesNothing()
    {
        var model = Open("same\n", "same\n", out _, out _);
        WaitForRows(model, out var rows);
        Assert.AreEqual(0, DiffView.HunkStartsOf(rows).Count);
        Assert.IsFalse(model.CopyDifference(0, MergeSide.Right));
        Assert.IsFalse(model.HasUnsavedChanges);
    }
}
