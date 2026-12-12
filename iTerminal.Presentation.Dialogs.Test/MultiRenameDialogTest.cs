using iTerminal.Core.Test.Dialogs;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Commands;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Rename;
using iTerminal.Presentation.Dialogs;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Test.Helper;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

/// <summary>Multi-rename (Edit menu): the pattern, the live preview and the count line.</summary>
[TestClass]
public class MultiRenameDialogTest
{
    private string _root = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "MultiRenameDialogTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_root);
    }

    [TestCleanup]
    public void Cleanup()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch
        {
        }
    }

    private static Label CountLine(MultiRenameDialog dialog) =>
        dialog.Controls.AsSnapshot().OfType<Label>().Single(label => label.Text.Contains("not renamed", StringComparison.Ordinal));

    private static ListBox<string> Preview(MultiRenameDialog dialog)
    {
        var list = dialog.Controls.AsSnapshot().OfType<ListBox<string>>().Single();
        list.UpdateModel();
        return list;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheDefaultPatternRenamesNothingAndSaysSo()
    {
        var model = MarkableTestModel.Create(_root);
        model.SetMark(model.Row("a.txt"), true);
        model.SetMark(model.Row("b.txt"), true);
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), MultiRenameDialogHarness.ServiceFor(model).Object);

        dialog.Prepare(model, FocusedEntry.ActionableUrls(model));

        Assert.AreEqual(2, dialog.Plan.Count);
        Assert.AreEqual(0, dialog.OkCount);
        Assert.AreEqual("0 to rename, 2 not renamed", CountLine(dialog).Text);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ATypedPatternShowsEachOldNameAndItsNewOne()
    {
        var model = MarkableTestModel.Create(_root);
        model.SetMark(model.Row("a.txt"), true);
        model.SetMark(model.Row("b.txt"), true);
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), MultiRenameDialogHarness.ServiceFor(model).Object);
        dialog.Prepare(model, FocusedEntry.ActionableUrls(model));

        MultiRenameDialogHarness.Type(dialog, "[C]_[N:2]");

        Assert.AreEqual(2, dialog.OkCount);
        Assert.AreEqual("2 to rename, 0 not renamed", CountLine(dialog).Text);
        var rows = Preview(dialog);
        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual("a.txt -> a_01.txt", rows.ListModel.ListItems[0].Value);
        Assert.AreEqual("b.txt -> b_02.txt", rows.ListModel.ListItems[1].Value);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AStatusIsShownForARowThatWillNotBeRenamed()
    {
        var model = MarkableTestModel.Create(_root);
        model.AddFile("c.txt", "taken");
        model.SetMark(model.Row("a.txt"), true);
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), MultiRenameDialogHarness.ServiceFor(model).Object);
        dialog.Prepare(model, FocusedEntry.ActionableUrls(model));

        MultiRenameDialogHarness.Type(dialog, "[C]", find: "a", replace: "c");

        Assert.AreEqual(0, dialog.OkCount, "c.txt is already in the folder, so the row is Exists");
        Assert.AreEqual(RenameStatus.Exists, dialog.Plan.Single().Status);
        StringAssert.Contains(Preview(dialog).ListModel.ListItems[0].Value, "already exists");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePreviewListCannotTakeFocus()
    {
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), Mock.Of<IContentModelService>());

        Assert.IsFalse(dialog.Controls.AsSnapshot().OfType<ListBox<string>>().Single().CanFocus,
            "a focusable list would take Enter ahead of the Rename command");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePreviewDrawsAtMostTheLimitButTheCountCoversEveryRow()
    {
        const int count = MultiRenameDialog.PreviewLimit + 700;
        var model = MarkableTestModel.Create(_root);
        for (var index = 0; index < count; index++)
        {
            model.AddFile($"f{index:D5}.txt", "x");
        }

        foreach (var entry in model.FilteredEntries.Where(e => e.DisplayName.StartsWith('f')).ToList())
        {
            model.SetMark(entry, true);
        }

        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), MultiRenameDialogHarness.ServiceFor(model).Object);
        dialog.Prepare(model, FocusedEntry.ActionableUrls(model));
        MultiRenameDialogHarness.Type(dialog, "[C]_x");

        Assert.AreEqual(count, dialog.Plan.Count);
        Assert.AreEqual(MultiRenameDialog.PreviewLimit, Preview(dialog).Count);
        StringAssert.Contains(CountLine(dialog).Text, $"{count} to rename");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ChangingNothingKeepsThePlanAsItWas()
    {
        var model = MarkableTestModel.Create(_root);
        model.SetMark(model.Row("a.txt"), true);
        var dialog = MultiRenameDialogHarness.NewDialog(new TaskManager(), MultiRenameDialogHarness.ServiceFor(model).Object);
        dialog.Prepare(model, FocusedEntry.ActionableUrls(model));
        MultiRenameDialogHarness.Type(dialog, "[C]_x");
        var before = dialog.Plan;

        dialog.RefreshPlanIfChanged();

        Assert.AreSame(before, dialog.Plan);
    }
}
