using iTerminal.Application.DevelopmentStudio.Workloads.Testing;

namespace iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Test;

[TestClass]
public class DotNetRestoreFreshnessTest : WorkloadTestBase
{
    private static readonly DateTime Early = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Middle = Early.AddMinutes(5);
    private static readonly DateTime Late = Early.AddMinutes(10);

    /// <summary>Writes a file and sets its write time, so the order of the files is exact.</summary>
    private static string WriteAt(string path, DateTime time)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "<Project />");
        File.SetLastWriteTimeUtc(path, time);
        return path;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AProjectWithoutRestoreOutputIsNotCurrent()
    {
        string root = CreateFolder("freshness");
        string project = WriteAt(Path.Combine(root, "App", "App.csproj"), Early);

        Assert.IsFalse(DotNetRestoreFreshness.IsCurrent(null, [project]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void RestoreOutputNewerThanEveryInputIsCurrent()
    {
        string root = CreateFolder("freshness");
        string project = WriteAt(Path.Combine(root, "App", "App.csproj"), Early);
        WriteAt(Path.Combine(root, "Directory.Build.props"), Early);
        WriteAt(Path.Combine(root, "App", "obj", "project.assets.json"), Late);

        Assert.IsTrue(DotNetRestoreFreshness.IsCurrent(null, [project]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ASharedPropsFileNewerThanTheOutputIsNotCurrent()
    {
        string root = CreateFolder("freshness");
        string project = WriteAt(Path.Combine(root, "App", "App.csproj"), Early);
        WriteAt(Path.Combine(root, "App", "obj", "project.assets.json"), Middle);
        WriteAt(Path.Combine(root, "Directory.Packages.props"), Late);

        Assert.IsFalse(DotNetRestoreFreshness.IsCurrent(null, [project]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ASolutionNewerThanTheOutputOfItsProjectsIsNotCurrent()
    {
        string root = CreateFolder("freshness");
        string project = WriteAt(Path.Combine(root, "App", "App.csproj"), Early);
        WriteAt(Path.Combine(root, "App", "obj", "project.assets.json"), Middle);
        string solution = WriteAt(Path.Combine(root, "App.slnx"), Late);

        Assert.IsFalse(DotNetRestoreFreshness.IsCurrent(solution, [project]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NoProjectsIsNeverCurrent()
    {
        Assert.IsFalse(DotNetRestoreFreshness.IsCurrent(null, []));
    }
}
