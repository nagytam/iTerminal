using iTerminal.Domain.Model.ContentModels;
using iConsole.Interfaces;
using iTerminal.Core.Model.ContentModels;
using iTerminal.Core.Test.Helper;

namespace iTerminal.Core.Test.Model.ContentModels;

/// <summary>
/// A folder of 50 entries or more is listed in batches (<c>FilePanelRefreshTask</c>): each batch is a
/// prefix of the folder, not the folder. A batch used to be applied with the same clamping as a
/// complete listing, so the cursor and the scroll position were pulled back into the batch, and the
/// row the cursor was clamped onto became the remembered row. The complete listing then restored the
/// cursor to that row, and the wheel scroll or the cursor the user had before the refresh was lost.
/// </summary>
[TestClass]
public class ContentModelStreamedRefreshTest
{
    private const int FolderSize = 100;
    private const int BatchSize = 50;
    private string _root = string.Empty;
    private List<IEntry> _folder = [];

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "ContentModelStreamedRefreshTest_" + Guid.NewGuid().ToString("N")[..8]);
        _folder = [.. Enumerable.Range(0, FolderSize).Select(i => (IEntry)new FileSystemEntry(
            $"f{i:000}.txt", Path.Combine(_root, $"f{i:000}.txt")))];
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

    [TestMethod]
    [Timeout(60_000)]
    public void ARefreshThatListsTheFolderInBatchesKeepsTheCursorAndTheScrollPosition()
    {
        var model = MarkableTestModel.Create(_root);
        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);
        model.CursorPosition.Y = 70;
        model.ScrollPosition.Y = 64;

        // Refresh: the batches arrive first, then the complete listing.
        model.ReplaceEntriesAndRestoreFocus(_folder.Take(BatchSize).ToList(), isComplete: false);
        Assert.AreEqual(70, model.CursorPosition.Y, "a batch must not move the cursor into the batch");
        Assert.AreEqual(64, model.ScrollPosition.Y, "a batch must not move the view into the batch");

        model.ReplaceEntriesAndRestoreFocus(_folder.Take(BatchSize).ToList(), isComplete: false);
        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);

        Assert.AreEqual("f070.txt", model.GetFocusedEntry()?.DisplayName, "the cursor stays on its entry");
        Assert.AreEqual(70, model.CursorPosition.Y);
        Assert.AreEqual(64, model.ScrollPosition.Y, "the scroll position the wheel left is not reverted");
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ARefreshOfAFolderListedAtOnceKeepsTheScrollPosition()
    {
        var model = MarkableTestModel.Create(_root);
        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);
        model.CursorPosition.Y = 70;
        model.ScrollPosition.Y = 64;

        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);

        Assert.AreEqual(70, model.CursorPosition.Y);
        Assert.AreEqual(64, model.ScrollPosition.Y);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void AKeyMovedDuringABatchIsKeptAfterTheCompleteListingLands()
    {
        var model = MarkableTestModel.Create(_root);
        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);
        model.CursorPosition.Y = 70;
        model.ScrollPosition.Y = 64;

        model.ReplaceEntriesAndRestoreFocus(_folder.Take(BatchSize).ToList(), isComplete: false);

        // The user moves to row 20 while the rest of the folder is still being read.
        model.CursorPosition.Y = 20;
        model.ScrollPosition.Y = 15;
        model.ReplaceEntriesAndRestoreFocus(_folder, isComplete: true);

        Assert.AreEqual(20, model.CursorPosition.Y, "the move made during the listing wins over the row it was on");
        Assert.AreEqual(15, model.ScrollPosition.Y);
    }
}
