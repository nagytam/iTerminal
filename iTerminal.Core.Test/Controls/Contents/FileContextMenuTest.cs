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

    /// <summary>A model whose row is <paramref name="url"/>, with the panel service handing that model out.</summary>
    private static iTerminal.Presentation.Commands.PrintDialogCommand PrintFor(string path)
    {
        var entry = new Mock<IEntry>();
        entry.SetupGet(e => e.DisplayName).Returns(Path.GetFileName(path));
        entry.SetupGet(e => e.Url).Returns(new Url(path));
        var model = new Mock<IContentModel>();
        model.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        model.Setup(m => m.ExistsFile(It.IsAny<Url>())).Returns(!Directory.Exists(path));
        model.Setup(m => m.ExistsFileAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(!Directory.Exists(path));
        model.Setup(m => m.ExistsFolder(It.IsAny<Url>())).Returns(Directory.Exists(path));
        model.Setup(m => m.ExistsFolderAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(Directory.Exists(path));
        var service = new Mock<IContentModelService>();
        service.Setup(s => s.GetFocusedModel()).Returns(model.Object);
        return new iTerminal.Presentation.Commands.PrintDialogCommand(null!, service.Object);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Print_IsOfferedOnALocalFile_ButNotOnAFolder()
    {
        var folder = Directory.CreateTempSubdirectory("iTerminal.Menu.");
        try
        {
            var file = Path.Combine(folder.FullName, "report.txt");
            File.WriteAllText(file, "x");
            var onFile = PrintFor(file);
            var onFolder = PrintFor(folder.FullName);

            var fileRows = FileContextMenu.Build(ModelWithFocusedEntry("report.txt").Object, [onFile], null, () => Task.CompletedTask);
            var folderRows = FileContextMenu.Build(ModelWithFocusedEntry("sub").Object, [onFolder], null, () => Task.CompletedTask);

            Assert.IsTrue(onFile.CanExecute() && onFolder.CanExecute(), "Print always runs: it is the queue manager too");
            Assert.IsTrue(fileRows.Any(r => r.Text.StartsWith("Print")));
            Assert.IsFalse(folderRows.Any(r => r.Text.StartsWith("Print")));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Print_IsNotOfferedOnAnotherDrivesRow()
    {
        var remote = PrintFor("memdrive://docs/report.txt");

        var rows = FileContextMenu.Build(ModelWithFocusedEntry("report.txt").Object, [remote], null, () => Task.CompletedTask);

        Assert.IsFalse(remote.HasPrintableFile);
        Assert.IsFalse(rows.Any(r => r.Text.StartsWith("Print")));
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
