using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Test.Services;

[TestClass]
public class ConflictFreeSchedulerTest
{
    [Timeout(60_000)]
    [TestMethod]
    public async Task RunsEveryItemOnceAndNoMoreThanTheLimitAtOnce()
    {
        int running = 0;
        int most = 0;
        var ran = new List<int>();
        var items = Enumerable.Range(1, 6).ToList();
        await ConflictFreeScheduler.RunAsync(items, item => [$"project-{item}"], 2, async item =>
        {
            int now = Interlocked.Increment(ref running);
            InterlockedMax(ref most, now);
            await Task.Delay(20);
            lock (ran) ran.Add(item);
            Interlocked.Decrement(ref running);
        }, CancellationToken.None);

        CollectionAssert.AreEquivalent(items, ran, "every item ran once");
        Assert.AreEqual(2, most, "two items ran at once, and no more");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ItemsThatShareAKeyNeverRunTogether()
    {
        var active = new HashSet<string>();
        var overlaps = new List<string>();
        var items = new[] { ("A", new[] { "solution-1", "shared" }), ("B", new[] { "solution-2", "shared" }), ("C", new[] { "solution-3" }) };
        await ConflictFreeScheduler.RunAsync(items, item => item.Item2, 3, async item =>
        {
            lock (active)
            {
                if (item.Item2.Any(active.Contains)) overlaps.Add(item.Item1);
                foreach (string key in item.Item2) active.Add(key);
            }

            await Task.Delay(30);
            lock (active)
            {
                foreach (string key in item.Item2) active.Remove(key);
            }
        }, CancellationToken.None);

        CollectionAssert.AreEqual(Array.Empty<string>(), overlaps, "the two solutions that share a project were built one after the other");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailureIsRethrownOnlyAfterTheOthersHaveEnded()
    {
        int finished = 0;
        var items = new[] { 1, 2, 3 };
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => ConflictFreeScheduler.RunAsync(items, item => [$"p{item}"], 3, async item =>
        {
            await Task.Delay(item == 1 ? 5 : 50);
            if (item == 1) throw new InvalidOperationException("the first one failed");
            Interlocked.Increment(ref finished);
        }, CancellationToken.None));

        Assert.AreEqual(2, finished, "the running items were waited for before the failure left the call");
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        do
        {
            seen = Volatile.Read(ref target);
        }
        while (value > seen && Interlocked.CompareExchange(ref target, value, seen) != seen);
    }
}
