using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What one file panel shows: its rows, the row under the cursor, and the info line about that row.</summary>
public sealed class PanelModel : INotifyPropertyChanged
{
    private IReadOnlyList<FileEntry> _entries = [];
    private FileEntry? _current;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The rows, bound to the list's ItemsSource. New rows put the cursor on the first one; see <see cref="Relist"/>.</summary>
    public IReadOnlyList<FileEntry> Entries
    {
        get => _entries;
        set
        {
            _entries = _isLong ? [.. (value ?? []).Select(entry => entry with { IsLong = true })] : value ?? [];
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// The same folder listed again, after an operation: the cursor stays on the row of the same name, or else on the row at the same
    /// place (the row deleted is gone), so the re-listing does not throw it back to the top.
    /// </summary>
    public void Relist(IReadOnlyList<FileEntry> entries)
    {
        var previous = _current;
        var place = previous is null ? -1 : IndexOf(previous);
        Entries = entries;
        if (previous is not null && _entries.Count > 0)
        {
            Current = _entries.FirstOrDefault(row => row.Name == previous.Name) ?? _entries[Math.Clamp(place, 0, _entries.Count - 1)];
        }
    }

    /// <summary>The row under the cursor, bound two ways to the list's CurrentItem.</summary>
    public FileEntry? Current
    {
        get => _current;
        set
        {
            if (Equals(_current, value))
            {
                return;
            }
            _current = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Info));
        }
    }

    /// <summary>The bottom line of the panel: how many rows are marked and their size, else about the row under the cursor.</summary>
    public string Info
    {
        get
        {
            var marked = MarkedRows();
            if (marked.Count > 0)
            {
                var bytes = marked.Where(row => !row.IsFolder).Sum(row => row.Size);
                return $"{marked.Count} marked  {bytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} B";
            }
            return _current?.Info ?? "Empty folder";
        }
    }

    /// <summary>The marked rows, in the panel's order.</summary>
    public IReadOnlyList<FileEntry> MarkedRows() => [.. _entries.Where(row => row.IsMarked)];

    /// <summary>Insert: marks the row under the cursor, or unmarks it, and moves to the next row. The ".." row is never marked.</summary>
    public void ToggleMark()
    {
        if (_current is not { } row)
        {
            return;
        }
        var index = IndexOf(row);
        if (row.Name != "..")
        {
            Replace(entry => ReferenceEquals(entry, row) ? entry with { IsMarked = !entry.IsMarked } : entry, index);
        }
        if (index + 1 < _entries.Count)
        {
            Current = _entries[index + 1];
        }
    }

    /// <summary>Puts <paramref name="size"/> in the size column of the row of that name, keeping the marks and the cursor.</summary>
    public void SetSizeText(string name, string size) =>
        Replace(entry => entry.Name == name ? entry with { SizeText = size } : entry, _current is null ? -1 : IndexOf(_current));

    private bool _isLong;

    /// <summary>Whether the rows show their size and time beside the name.</summary>
    public bool IsLong
    {
        get => _isLong;
        set
        {
            _isLong = value;
            Replace(entry => entry with { IsLong = value }, _current is null ? -1 : IndexOf(_current));
        }
    }

    /// <summary>Num*: every row marked becomes unmarked, and the other way round (folders too, ".." never).</summary>
    public void InvertMarks() =>
        Replace(entry => entry.Name == ".." ? entry : entry with { IsMarked = !entry.IsMarked }, _current is null ? -1 : IndexOf(_current));

    /// <summary>Marks, or unmarks, the rows that <paramref name="matches"/> takes; returns how many changed.</summary>
    public int SetMarks(Func<FileEntry, bool> matches, bool mark)
    {
        var changed = _entries.Count(entry => entry.Name != ".." && entry.IsMarked != mark && matches(entry));
        if (changed > 0)
        {
            Replace(entry => entry.Name != ".." && entry.IsMarked != mark && matches(entry) ? entry with { IsMarked = mark } : entry,
                _current is null ? -1 : IndexOf(_current));
        }
        return changed;
    }

    private int IndexOf(FileEntry row)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (ReferenceEquals(_entries[i], row))
            {
                return i;
            }
        }
        return Math.Max(0, _entries.ToList().IndexOf(row));
    }

    /// <summary>Swaps the rows for their changed copies and keeps the cursor on the same place.</summary>
    private void Replace(Func<FileEntry, FileEntry> change, int cursor)
    {
        // Not through Entries: the marks change, not the listing, and the cursor is placed here.
        _entries = [.. _entries.Select(change)];
        OnPropertyChanged(nameof(Entries));
        Current = cursor >= 0 && cursor < _entries.Count ? _entries[cursor] : _entries.FirstOrDefault();
        OnPropertyChanged(nameof(Info));
    }

    private void OnPropertyChanged([CallerMemberName] string name = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
