using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Test.Models;

[TestClass]
public class LocationModelCompleteTest
{
    private string _root = string.Empty;

    [TestInitialize]
    public void CreateFolders()
    {
        _root = Path.Combine(Path.GetTempPath(), "itl-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "Documents"));
        Directory.CreateDirectory(Path.Combine(_root, "Downloads"));
        Directory.CreateDirectory(Path.Combine(_root, "Pictures"));
        File.WriteAllText(Path.Combine(_root, "Dolphin.txt"), "not a folder");
    }

    [TestCleanup]
    public void RemoveFolders()
    {
        Directory.Delete(_root, recursive: true);
    }

    private string Sep => Path.DirectorySeparatorChar.ToString();

    [TestMethod]
    public void OneMatchingFolderCompletesWithItsSeparator()
    {
        var model = new LocationModel(_root) { Location = _root + Sep + "Pic" };

        Assert.IsTrue(model.Complete());

        Assert.AreEqual(_root + Sep + "Pictures" + Sep, model.Location);
        Assert.AreEqual(string.Empty, model.Matches);
    }

    [TestMethod]
    public void SeveralMatchesCompleteToTheirCommonStartAndListThem()
    {
        var model = new LocationModel(_root) { Location = _root + Sep + "Do" };

        Assert.IsTrue(model.Complete());

        Assert.AreEqual(_root + Sep + "Do", model.Location);
        Assert.AreEqual("Documents  Downloads", model.Matches);
    }

    [TestMethod]
    public void AFolderWithNoSeparatorTypedAfterItListsEveryFolderInIt()
    {
        var model = new LocationModel(_root) { Location = _root + Sep };

        Assert.IsTrue(model.Complete());

        Assert.AreEqual(_root + Sep, model.Location);
        Assert.AreEqual("Documents  Downloads  Pictures", model.Matches);
    }

    [TestMethod]
    public void FilesAreNotCompleted()
    {
        var model = new LocationModel(_root) { Location = _root + Sep + "Dol" };

        Assert.IsFalse(model.Complete());

        Assert.AreEqual(_root + Sep + "Dol", model.Location);
    }

    [TestMethod]
    public void NoMatchLeavesTheTextAndSaysSo()
    {
        var model = new LocationModel(_root) { Location = _root + Sep + "Zz" };

        Assert.IsFalse(model.Complete());

        Assert.AreEqual(_root + Sep + "Zz", model.Location);
        Assert.IsTrue(model.Error.Contains("Zz", StringComparison.Ordinal));
    }

    [TestMethod]
    public void AUrlIsNotCompleted()
    {
        var model = new LocationModel(_root) { Location = "memdrive://Do" };

        Assert.IsFalse(model.Complete());
        Assert.AreEqual("memdrive://Do", model.Location);
    }

    [TestMethod]
    public void AnEmptyBoxIsNotCompleted()
    {
        var model = new LocationModel(_root) { Location = string.Empty };

        Assert.IsFalse(model.Complete());
    }
}
