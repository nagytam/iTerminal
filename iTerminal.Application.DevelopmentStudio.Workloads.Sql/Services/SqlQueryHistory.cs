using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Sql.Services;

/// <summary>The batches the studio ran, newest first, up to <see cref="Capacity"/>. It is shared by the query windows of a session.</summary>
public sealed class SqlQueryHistory
{
    public const int Capacity = 200;

    private readonly Lock _gate = new();
    private readonly LinkedList<SqlHistoryEntry> _entries = new();

    public void Add(SqlHistoryEntry entry)
    {
        lock (_gate)
        {
            _entries.AddFirst(entry);
            while (_entries.Count > Capacity)
            {
                _entries.RemoveLast();
            }
        }
    }

    /// <summary>A copy of the entries, newest first.</summary>
    public IReadOnlyList<SqlHistoryEntry> Entries()
    {
        lock (_gate)
        {
            return _entries.ToList();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
        }
    }
}
