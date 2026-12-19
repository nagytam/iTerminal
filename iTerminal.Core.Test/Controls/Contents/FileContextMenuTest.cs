using iTerminal.Presentation.Controls.Contents;
using iConsole.Data;
using iConsole.Interfaces;
using Moq;

namespace iTerminal.Core.Test.Controls.Contents;

/// <summary>What the right-click menu offers — worked out from the commands the panel already has.</summary>
[TestClass]
public class FileContextMenuTest
{
    private static Mock<IContentModel> ModelWithFocusedEntry(string name)
    {
        var entry = new Mock<IEntry>();
        entry.SetupGet(e => e.DisplayName).Returns(name);
        entry.SetupGet(e => e.Url).Returns(new Url(Path.Combine(Path.GetTempPath(), name)));
        var model = new Mock<IContentModel>();
        model.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        return model;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NothingIsOfferedOnTheParentRow()
    {
        var model = ModelWithFocusedEntry("..");

        Assert.AreEqual(0, FileContextMenu.Build(model.Object, [], null, () => Task.CompletedTask).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NothingIsOfferedWithoutARow()
    {
        var model = new Mock<IContentModel>();
        model.Setup(m => m.GetFocusedEntry()).Returns((IEntry?)null);

        Assert.AreEqual(0, FileContextMenu.Build(model.Object, [], null, () => Task.CompletedTask).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenIsAlwaysFirstAndRunsWhatEnterDoes()
    {
        var model = ModelWithFocusedEntry("notes.txt");
        var opened = false;

        var items = FileContextMenu.Build(model.Object, [], null, () =>
        {
            opened = true;
            return Task.CompletedTask;
        });

        Assert.AreEqual(1, items.Count);
        StringAssert.StartsWith(items[0].Text, "Open");
        await items[0].Execute!();
        Assert.IsTrue(opened);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheKeyOfARow_IsItsShortcut_NotPaddingInItsTitle()
    {
        var items = FileContextMenu.Build(ModelWithFocusedEntry("notes.txt").Object, [], null, () => Task.CompletedTask);

        Assert.AreEqual("Open", items[0].Text);
        Assert.AreEqual("Enter", items[0].Shortcut);
        Assert.IsNull(items[0].HotKey, "no hot keys until the menu is grouped");
    }
}
