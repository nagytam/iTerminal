using iTerminal.Application.Services;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Core.Services;

namespace iTerminal.Core.Services.Test;

[TestClass]
public class FileConflictPolicyTest
{
    private string _tempDir = null!;
    private static readonly Func<Url, CancellationToken, Task<bool>> Yes = (_, _) => Task.FromResult(true);
    private static readonly Func<Url, CancellationToken, Task<bool>> No = (_, _) => Task.FromResult(false);

    [TestInitialize]
    public async Task Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "conflict-policy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private (Url Source, Url Target) Pair(string sourceText, string targetText, DateTime? sourceTime = null, DateTime? targetTime = null)
    {
        // Each pair gets its own folder: Url caches a file's size and date for a few seconds by path.
        var folder = Path.Combine(_tempDir, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var source = Path.Combine(folder, "src.txt");
        var target = Path.Combine(folder, "dst.txt");
        File.WriteAllText(source, sourceText);
        File.WriteAllText(target, targetText);
        if (sourceTime is { } s)
        {
            File.SetLastWriteTime(source, s);
        }
        if (targetTime is { } t)
        {
            File.SetLastWriteTime(target, t);
        }
        return (new Url(source), new Url(target));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Overwrite_Replaces_Skip_Keeps_Rename_WritesNewName()
    {
        var (source, target) = Pair("new", "old");

        var overwrite = await FileConflictPolicy.DecideAsync(FileConflictChoice.Overwrite, source, target, Yes, CancellationToken.None);
        Assert.IsFalse(overwrite!.Skip);
        Assert.IsTrue(overwrite.Replace);

        var skip = await FileConflictPolicy.DecideAsync(FileConflictChoice.Skip, source, target, Yes, CancellationToken.None);
        Assert.IsTrue(skip!.Skip);
        Assert.IsFalse(skip.Replace);

        var rename = await FileConflictPolicy.DecideAsync(FileConflictChoice.Rename, source, target, No, CancellationToken.None);
        Assert.IsFalse(rename!.Skip);
        Assert.IsFalse(rename.Replace);
        StringAssert.EndsWith(rename.Target.FullUrl, "dst (2).txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Rename_PicksTheLowestFreeNumber()
    {
        var (_, target) = Pair("a", "b");
        var taken = new HashSet<string>(StringComparer.Ordinal) { target.FullUrl[..^4] + " (2).txt", target.FullUrl[..^4] + " (3).txt" };

        var renamed = await FileConflictPolicy.RenamedTargetAsync(target, (u, _) => Task.FromResult(taken.Contains(u.FullUrl)), CancellationToken.None);

        StringAssert.EndsWith(renamed.FullUrl, "dst (4).txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeepNewer_SourceNewer_Overwrites()
    {
        var (source, target) = Pair("new", "old", DateTime.Now.AddDays(-1).Date.AddHours(10), DateTime.Now.AddDays(-2).Date.AddHours(10));

        var decision = await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepNewer, source, target, Yes, CancellationToken.None);

        Assert.IsFalse(decision!.Skip);
        Assert.IsTrue(decision.Replace);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeepNewer_TargetNewer_Skips()
    {
        var (source, target) = Pair("new", "old", DateTime.Now.AddDays(-2).Date.AddHours(10), DateTime.Now.AddDays(-1).Date.AddHours(10));

        var decision = await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepNewer, source, target, Yes, CancellationToken.None);

        Assert.IsTrue(decision!.Skip);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeepNewer_EqualDates_AsksAgain()
    {
        var same = DateTime.Now.AddDays(-1).Date.AddHours(10);
        var (source, target) = Pair("new", "old", same, same);

        Assert.IsNull(await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepNewer, source, target, Yes, CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeepLarger_EqualSizes_AsksAgain()
    {
        var (source, target) = Pair("same", "same");

        Assert.IsNull(await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepLarger, source, target, Yes, CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeepLarger_LargerSourceOverwrites_SmallerSourceSkips()
    {
        var (source, target) = Pair("much longer text", "short");
        Assert.IsFalse((await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepLarger, source, target, Yes, CancellationToken.None))!.Skip);

        var (smallSource, smallTarget) = Pair("x", "much longer text");
        Assert.IsTrue((await FileConflictPolicy.DecideAsync(FileConflictChoice.KeepLarger, smallSource, smallTarget, Yes, CancellationToken.None))!.Skip);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Metadata_IsUnknown_ForNonLocalPaths()
    {
        Assert.IsNull(FileConflictPolicy.ModifiedOf(new Url("memdrive://copy/a.txt")));
        Assert.IsNull(FileConflictPolicy.SizeOf(new Url("memdrive://copy/a.txt")));
    }
}
