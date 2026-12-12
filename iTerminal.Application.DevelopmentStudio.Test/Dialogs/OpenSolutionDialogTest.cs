using iConsole.Controls;
using iTerminal.Application.DevelopmentStudio.Dialogs;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Application.DevelopmentStudio.Test.Dialogs;

[TestClass]
public class OpenSolutionDialogTest
{
    /// <summary>One folder, <c>/src</c>, with a project folder, a solution and a text file: the picker lists only the first two kinds of entry.</summary>
    private sealed class MemoryPickerSource : IFilePickerSource
    {
        public string DefaultFolder => "/src";

        public Task<IReadOnlyList<FilePickerEntry>> ListAsync(string folder, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FilePickerEntry>>([new FilePickerEntry("App", true), new FilePickerEntry("Notes.txt", false, 10), new FilePickerEntry("App.slnx", false, 10)]);

        public string? ParentOf(string folder) => "/";

        public string Combine(string folder, string name) => folder.TrimEnd('/') + "/" + name;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePickerListsTheFoldersAndTheSolutionsButNotOtherFiles()
    {
        var dialog = new OpenSolutionDialog(new MemoryPickerSource(), "/src", TestTheme());
        var root = await ShowAsync(dialog);

        await WaitUntilAsync(() => Render(root).Contains("App.slnx"), "the folder to be listed");

        var screen = Render(root);
        AssertScreenContains(screen, "App");
        AssertScreenDoesNotContain(screen, "Notes.txt", "a file the solution filter leaves out is not listed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnASolutionChoosesItsPathAndClosesTheDialog()
    {
        var dialog = new OpenSolutionDialog(new MemoryPickerSource(), "/src", TestTheme());
        var root = await ShowAsync(dialog);
        await WaitUntilAsync(() => Render(root).Contains("App.slnx"), "the folder to be listed");

        // The rows are "..", the folder App and then the solution: two Down presses reach the solution.
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        Assert.AreEqual("/src/App.slnx", dialog.Chosen);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscClosesTheDialogWithoutChoosingASolution()
    {
        var dialog = new OpenSolutionDialog(new MemoryPickerSource(), "/src", TestTheme());
        var root = await ShowAsync(dialog);
        await WaitUntilAsync(() => Render(root).Contains("App.slnx"), "the folder to be listed");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsNull(dialog.Chosen);
    }
}
