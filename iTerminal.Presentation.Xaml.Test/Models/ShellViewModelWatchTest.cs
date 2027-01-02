using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Presentation.Xaml.Test.Models;

[TestClass]
public class ShellViewModelWatchTest
{
    /// <summary>Lists a real folder, as the application's lister does, without the sort and hidden-file rules.</summary>
    private sealed class FolderLister : IDirectoryLister
    {
        public IReadOnlyList<DirectoryChild> List(string folder, int max) =>
            Directory.EnumerateFileSystemEntries(folder).Take(max)
                .Select(path => new DirectoryChild(Path.GetFileName(path), Directory.Exists(path)))
                .ToList();
    }

    private static string CreateFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "itw-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    [TestMethod]
    public void ALocalPanelListsTheFileAnotherProgramAddsOnTheNextIdlePass()
    {
        var folder = CreateFolder();
        try
        {
            File.WriteAllText(Path.Combine(folder, "first.txt"), "1");
            var view = new ShellViewModel(new FolderLister(), new Mock<IFileSystemService>().Object, folder, folder, useRecycleBin: false);
            Assert.IsTrue(view.LeftEntries.Any(entry => entry.Name == "first.txt"));
            Assert.IsFalse(view.LeftEntries.Any(entry => entry.Name == "second.txt"));

            File.WriteAllText(Path.Combine(folder, "second.txt"), "2");

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!view.LeftEntries.Any(entry => entry.Name == "second.txt") && DateTime.UtcNow < deadline)
            {
                view.TakeLocalChanges();
                Thread.Sleep(50);
            }
            Assert.IsTrue(view.LeftEntries.Any(entry => entry.Name == "second.txt"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void WithNoChangeTheIdlePassReadsNothing()
    {
        var folder = CreateFolder();
        try
        {
            var view = new ShellViewModel(new FolderLister(), new Mock<IFileSystemService>().Object, folder, folder, useRecycleBin: false);

            Assert.IsFalse(view.TakeLocalChanges());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
