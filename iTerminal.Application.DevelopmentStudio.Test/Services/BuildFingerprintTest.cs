using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class BuildFingerprintTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "BuildFingerprintTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_folder, "src"));
        File.WriteAllText(Path.Combine(_folder, "src", "Program.cs"), "class Program { }");
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnUnchangedFolderHasTheSameFingerprint()
    {
        Assert.AreEqual(Compute(), Compute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ASourceChangeChangesTheFingerprint()
    {
        string before = Compute();
        File.WriteAllText(Path.Combine(_folder, "src", "Program.cs"), "class Program { static void Main() { } }");
        Assert.AreNotEqual(before, Compute(), "an edited source file is a change");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANewOrDeletedSourceChangesTheFingerprint()
    {
        string before = Compute();
        File.WriteAllText(Path.Combine(_folder, "src", "Other.cs"), "class Other { }");
        string added = Compute();
        File.Delete(Path.Combine(_folder, "src", "Other.cs"));

        Assert.AreNotEqual(before, added, "a new file is a change");
        Assert.AreEqual(before, Compute(), "the file back gone is the same folder again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheOutputFoldersAreNotPartOfTheFingerprint()
    {
        string before = Compute();
        Directory.CreateDirectory(Path.Combine(_folder, "obj"));
        File.WriteAllText(Path.Combine(_folder, "obj", "generated.cs"), "class Generated { }");
        Directory.CreateDirectory(Path.Combine(_folder, "bin", "Debug"));
        File.WriteAllText(Path.Combine(_folder, "bin", "Debug", "App.dll"), "x");

        Assert.AreEqual(before, Compute(), "the build writes bin and obj, so their files do not make a build stale");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheCommandAndTheExtraFilesArePartOfTheFingerprint()
    {
        string debug = BuildFingerprint.Compute([_folder], [], "dotnet build -c Debug");
        Assert.AreNotEqual(debug, BuildFingerprint.Compute([_folder], [], "dotnet build -c Release"), "a different configuration is a different build");

        string absent = BuildFingerprint.Compute([_folder], [Path.Combine(_folder, "obj", "project.assets.json")], "dotnet build");
        File.WriteAllText(Path.Combine(_folder, "restored.json"), "{}");
        string present = BuildFingerprint.Compute([_folder], [Path.Combine(_folder, "restored.json")], "dotnet build");
        Assert.AreNotEqual(absent, present, "a restore output that appears changes the fingerprint");
    }

    private string Compute() => BuildFingerprint.Compute([_folder], [], "dotnet build");
}
