using System.ComponentModel;
using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Security;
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
        }
    }

    /// <summary>The bottom line of the frame: how many rows there are, and how many are marked with their size.</summary>
    public string Footer
    {
        get
        {
            var count = _entries.Count;
            var footer = " " + (count == 1 ? UiText.Get("Panel.EntryOne", "1 entry") : string.Format(UiText.Get("Panel.EntryMany", "{0} entries"), count)) + " ";
            var marked = MarkedRows();
            if (marked.Count > 0)
            {
                footer += string.Format(UiText.Get("Panel.Marked", "{0} marked"), marked.Count);
                var bytes = marked.Where(row => !row.IsFolder).Sum(row => row.Size);
                footer += bytes > 0 ? $", {bytes.ToFileSize().Trim()} " : " ";
            }
            return footer;
        }
    }

    /// <summary>The panel's folder, which the information line of the ".." row names.</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>The line below the frame about the row under the cursor, in <paramref name="width"/> columns: its name, and its size at the right.</summary>
    public string Info(int width)
    {
        var (name, detail) = _current switch
        {
            null => (string.Empty, string.Empty),
            { Name: ".." } => (Path.GetFileName(Path.GetDirectoryName(Folder.TrimEnd('/', '\\'))) is { Length: > 0 } parent
                ? string.Format(UiText.Get("Info.UpTo", "Up to: {0}"), parent)
                : UiText.Get("Info.UpParent", "Up to the parent folder"), string.Empty),
            { IsFolder: true } row => (UiText.Get("Info.Folder", "Folder:") + " " + row.Name, row.SizeText ?? string.Empty),
            { } row => (UiText.Get("Info.File", "File:") + " " + FileDisguise.Mask(row.Name),
                UiText.Get("Info.FileSize", "File size:") + " " + (row.SizeText ?? row.Size.ToFileSize().Trim())),
        };
        var left = width - (detail.Length == 0 ? 0 : detail.Length + 2);
        if (left < 1)
        {
            return detail.Length > width ? detail[..Math.Max(0, width)] : detail;
        }
        name = name.Length > left ? name[..(left - 1)] + "}" : name;
        return detail.Length == 0 ? name.PadRight(width) : name.PadRight(left) + "  " + detail;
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
    }

    private void OnPropertyChanged([CallerMemberName] string name = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
