namespace iTerminal.Application.DevelopmentStudio.Workloads.Services;

/// <summary>
/// Runs one step for each item on worker tasks, several at a time. Each item names the keys it uses (the project paths of a
/// solution); two items with a key in common never run together, so two solutions that share a project build it one after the
/// other. Items start in their given order, as far as the limit and the keys allow.
/// </summary>
public static class ConflictFreeScheduler
{
    /// <summary>
    /// Runs <paramref name="work"/> for every item, with at most <paramref name="maxDegree"/> at once. Returns when all have ended.
    /// When one fails, the others are still waited for before the failure is rethrown, so none of them outlives the call.
    /// </summary>
    public static async Task RunAsync<T>(IReadOnlyList<T> items, Func<T, IReadOnlyCollection<string>> keysOf, int maxDegree, Func<T, Task> work, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(keysOf);
        ArgumentNullException.ThrowIfNull(work);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDegree, 1);

        var pending = new List<T>(items);
        var running = new List<(Task Task, IReadOnlyCollection<string> Keys)>();
        var busy = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            while (pending.Count > 0 || running.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                for (int index = 0; index < pending.Count && running.Count < maxDegree;)
                {
                    IReadOnlyCollection<string> keys = keysOf(pending[index]);
                    if (keys.Any(busy.Contains))
                    {
                        index++;
                        continue;
                    }

                    foreach (string key in keys) busy.Add(key);
                    running.Add((work(pending[index]), keys));
                    pending.RemoveAt(index);
                }

                if (running.Count == 0) break;

                await Task.WhenAny(running.Select(entry => entry.Task));
                for (int index = running.Count - 1; index >= 0; index--)
                {
                    if (!running[index].Task.IsCompleted) continue;

                    var (task, keys) = running[index];
                    running.RemoveAt(index);
                    foreach (string key in keys) busy.Remove(key);
                    await task;
                }
            }
        }
        catch
        {
            // Let the work still running end before the failure leaves the call.
            foreach (var (task, _) in running)
            {
                try { await task; } catch (Exception) { /* the first failure is the one rethrown */ }
            }

            throw;
        }
    }
}
