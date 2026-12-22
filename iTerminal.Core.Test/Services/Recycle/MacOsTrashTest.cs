using iTerminal.Application.Services.Recycle;

namespace iTerminal.Core.Test.Services.Recycle;

/// <summary>
/// The macOS Trash in folders under the temp directory: the home Trash is a folder of the test's own, so nothing here touches the
/// Trash of the machine it runs on. The mounted-volume mapping is checked on the path alone.
/// </summary>
[TestClass]
public class MacOsTrashTest
{
    private string _root = null!;

    private string HomeTrash => Path.Combine(_root, "home", ".Trash");

    private string Work => Path.Combine(_root, "work");

    [TestInitialize]
    public void CreateSandbox()
    {
        _root = Directory.CreateTempSubdirectory("iTerminal.MacTrash.").FullName;
        Directory.CreateDirectory(Work);
    }

    [TestCleanup]
    public void DeleteSandbox()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private MacOsTrash Trash() => new(HomeTrash, 501);

    private string Make(string relative, string content = "x")
    {
        var path = Path.Combine(Work, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFile_MovesIntoTheTrashUnderItsOwnName()
    {
        var file = Make("report.pdf", "report");

        Assert.IsTrue(Trash().TryMoveToTrash(file));

        Assert.IsFalse(File.Exists(file));
        Assert.AreEqual("report", File.ReadAllText(Path.Combine(HomeTrash, "report.pdf")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFolder_MovesWithEverythingInIt()
    {
        var folder = Path.GetDirectoryName(Make("project/readme.txt"))!;

        Assert.IsTrue(Trash().TryMoveToTrash(folder));

        Assert.IsFalse(Directory.Exists(folder));
        Assert.AreEqual("x", File.ReadAllText(Path.Combine(HomeTrash, "project", "readme.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANameTakenInTheTrash_GetsANumberBeforeTheExtension_AsFinderGivesIt()
    {
        Directory.CreateDirectory(HomeTrash);
        File.WriteAllText(Path.Combine(HomeTrash, "report.pdf"), "first");
        var file = Make("report.pdf", "second");

        Assert.IsTrue(Trash().TryMoveToTrash(file));

        Assert.AreEqual("first", File.ReadAllText(Path.Combine(HomeTrash, "report.pdf")));
        Assert.AreEqual("second", File.ReadAllText(Path.Combine(HomeTrash, "report 2.pdf")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANameThatStartsWithADot_GetsTheNumberAfterTheWholeName()
    {
        Directory.CreateDirectory(HomeTrash);
        File.WriteAllText(Path.Combine(HomeTrash, ".profile"), "first");
        var file = Make(".profile", "second");

        Assert.IsTrue(Trash().TryMoveToTrash(file));

        Assert.AreEqual("second", File.ReadAllText(Path.Combine(HomeTrash, ".profile 2")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFileAlreadyInTheTrash_IsNotMovedAgain()
    {
        Directory.CreateDirectory(HomeTrash);
        var inside = Path.Combine(HomeTrash, "old.txt");
        File.WriteAllText(inside, "old");

        Assert.IsFalse(Trash().TryMoveToTrash(inside));

        Assert.IsTrue(File.Exists(inside));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void VolumeRootOf_NamesTheDiskUnderVolumesAndNothingElse()
    {
        Assert.AreEqual("/Volumes/Backup", MacOsTrash.VolumeRootOf("/Volumes/Backup/photos/a.jpg"));
        Assert.AreEqual("/Volumes/Backup", MacOsTrash.VolumeRootOf("/Volumes/Backup"));
        Assert.IsNull(MacOsTrash.VolumeRootOf("/Users/someone/file.txt"));
        Assert.IsNull(MacOsTrash.VolumeRootOf("/Volumes/"));
        Assert.IsNull(MacOsTrash.VolumeRootOf("/Volumesx/a"));
    }
}
