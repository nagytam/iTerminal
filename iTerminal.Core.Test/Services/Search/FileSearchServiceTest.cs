
using iTerminal.Application.Services.Search;

namespace iTerminal.Core.Test.Services.Search;

/// <summary>The search holder the dialog and the search:// panel share.</summary>
[TestClass]
public class FileSearchServiceTest
{
    private string _root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        _root = Path.Combine(Path.GetTempPath(), "searchsvc_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        for (var i = 0; i < 5; i++)
        {
            File.WriteAllText(Path.Combine(_root, $"file{i}.txt"), "x");
        }
    }

    [TestCleanup]
    public void DeleteTree()
    {
        try
        {
            Directory.Delete(_root, true);
        }
        catch
        {
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASearchCollectsItsHitsAndSaysHowItWent()
    {
        var service = new FileSearchService();
        var changes = 0;
        service.ResultsChanged += (_, _) => Interlocked.Increment(ref changes);

        await service.StartAsync(new FileSearchQuery(_root, "*.txt"));

        Assert.AreEqual(5, service.Hits.Count);
        Assert.IsFalse(service.IsRunning);
        Assert.AreEqual("Found 5 in 5 files, 1 folder.", service.StatusMessage);
        Assert.IsTrue(changes >= 2, "once at the start and once at the end, at least");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ANewSearchReplacesTheOldResults()
    {
        var service = new FileSearchService();
        await service.StartAsync(new FileSearchQuery(_root, "*.txt"));

        await service.StartAsync(new FileSearchQuery(_root, "file3*"));

        Assert.AreEqual("file3.txt", Path.GetFileName(service.Hits.Single().Path));
        Assert.AreEqual("file3*", service.Query!.NamePatterns);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ARegularExpressionMatchesTheName()
    {
        var service = new FileSearchService();

        await service.StartAsync(new FileSearchQuery(_root, "^FILE[12]\\.txt$", NameIsRegex: true));

        CollectionAssert.AreEqual(new[] { "file1.txt", "file2.txt" }, service.Hits.Select(h => Path.GetFileName(h.Path)).ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ABlankRegularExpressionMatchesEveryName()
    {
        var service = new FileSearchService();

        Assert.IsTrue(SearchCriteria.TryBuild(new SavedSearch("", NameIsRegex: true, Folder: _root), out var query, out var error), error);
        await service.StartAsync(query!);

        Assert.AreEqual(5, service.Hits.Count);
    }

    [TestMethod]
    [DataRow("(", "", "regular expression is not valid")]
    [DataRow("a", "much", "Older days are numbers")]
    public void CriteriaThatCannotMakeASearchSayWhy(string name, string days, string expected)
    {
        Assert.IsFalse(SearchCriteria.TryBuild(new SavedSearch("x", name, NameIsRegex: true, Folder: _root, OlderDays: days), out _, out var error));

        StringAssert.Contains(error, expected);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AKeptRunStaysWhenAnotherSearchStarts()
    {
        var service = new FileSearchService();
        await service.StartAsync(new FileSearchQuery(_root, "file1*"));
        var first = service.Latest!.Id;
        service.Keep(first);

        await service.StartAsync(new FileSearchQuery(_root, "file2*"));
        var unkept = service.Latest!.Id;
        await service.StartAsync(new FileSearchQuery(_root, "file3*"));

        Assert.AreEqual("file1.txt", Path.GetFileName(service.Find(first)!.Hits.Single().Path));
        Assert.IsNull(service.Find(unkept), "a run nobody kept is dropped by the next");
        Assert.AreEqual(first, service.Kept.Single().Id);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(false, "Found 5 in 5 files, 1 folder.")]
    [DataRow(true, "Search stopped.")]
    public async Task AKeptRunGoesOnUntilEverySearchIsStopped(bool stopAll, string expected)
    {
        var service = new FileSearchService();
        FileSearchRun? first = null;
        // The start is announced before the walk begins, so the second search is surely there while the first still runs.
        service.ResultsChanged += (_, _) =>
        {
            if (first is null)
            {
                first = service.Latest!;
                service.Keep(first.Id);
                _ = service.StartAsync(new FileSearchQuery(_root, "file3*"));
                if (stopAll)
                {
                    service.CancelAll();
                }
            }
        };

        await service.StartAsync(new FileSearchQuery(_root, "*.txt"));

        Assert.AreEqual(expected, first!.StatusMessage);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedSearchIsReportedNotThrown()
    {
        var service = new FileSearchService();

        await service.StartAsync(new FileSearchQuery(Path.Combine(_root, "missing"), "*"));

        StringAssert.StartsWith(service.StatusMessage, "Search failed");
        Assert.IsFalse(service.IsRunning);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void NothingFoundIsSaidPlainly()
    {
        Assert.AreEqual("Nothing found in 12 files, 3 folders.", FileSearchService.Describe(new FileSearchProgress(3, 12, 0, string.Empty)));
    }
}
