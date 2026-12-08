using iConsole.Data;
using iConsole.Model;

namespace iTerminal.Presentation.Model;

/// <summary>
/// Completes an SMB share name from the shares a host lists. <paramref name="listShares"/> supplies them and may block
/// (a login to the host is a network call): <c>AutoCompletion</c> runs every update on a background task, so the
/// listing never runs on the UI thread. Null from the listing means there is nothing to offer yet.
///
/// <para>Shares are not remembered from what is typed (<see cref="InsertCompletion"/> does nothing): a share is what the
/// host lists, not what the user once typed. The loader owns its own cache, because it is the part that decides when a
/// login is worth another attempt.</para>
/// </summary>
public sealed class ShareCompletionModel(Func<IReadOnlyList<string>?> listShares) : IBlockingCompletionModel
{
    private long _sequence;
    private IReadOnlyList<string> _shares = [];

    public ConcurrentObservableCollection<string> MatchingValues { get; } = [];

    public Task? UpdateTask { get; set; }

    /// <summary>The shares listed by the last update.</summary>
    public IEnumerable<string> Completions => _shares;

    public void InsertCompletion(string value)
    {
    }

    public void UpdateMatchingValues(string value)
    {
        value ??= string.Empty;
        long sequence = Interlocked.Increment(ref _sequence);

        IReadOnlyList<string> shares = listShares() ?? [];
        _shares = shares;

        // A newer update has started while this one was listing: its own matches are the ones to show.
        if (sequence != Volatile.Read(ref _sequence))
        {
            return;
        }

        // Shares that start with the text first, as the box greys the first match after the cursor and only a prefix can extend it.
        List<string> matches = shares
            .Where(share => share.Contains(value, StringComparison.OrdinalIgnoreCase))
            .OrderBy(share => share.StartsWith(value, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ToList();
        MatchingValues.ReplaceAll(matches);
    }
}
