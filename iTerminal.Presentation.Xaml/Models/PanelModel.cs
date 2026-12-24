using System.ComponentModel;
using iConsole.Helper;
using iConsole.Localization;
using iTerminal.Application.Services.Security;
using iTerminal.Security;
using System.Runtime.CompilerServices;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What one file panel shows: its rows, the row under the cursor, and the info line about that row.</summary>
public sealed class PanelModel : INotifyPropertyChanged
{
    private IReadOnlyList<FileEntry> _entries = [];
    private FileEntry? _current;
    private readonly object _lookGate = new();
    private CancellationTokenSource? _look;
    private string? _countedFolder;
    private long? _countedFiles;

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
            // On a drive two rows can share a name (search hits in different folders), so the address counts first.
            Current = _entries.FirstOrDefault(row => row.Name == previous.Name && row.Url?.FullUrl == previous.Url?.FullUrl)
                ?? _entries.FirstOrDefault(row => row.Name == previous.Name) ?? _entries[Math.Clamp(place, 0, _entries.Count - 1)];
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
            FollowCursor();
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
            { IsFolder: true } row => (UiText.Get("Info.Folder", "Folder:") + " " + Fitted(row, UiText.Get("Info.Folder", "Folder:"), FolderCountText(row), width), FolderCountText(row)),
            { } row when DisguiseWarning(row) is { } warning => (warning, string.Empty),
            { } row => (UiText.Get("Info.File", "File:") + " " + FileDisguise.Mask(Fitted(row, UiText.Get("Info.File", "File:"), SizeOf(row), width)),
                SizeOf(row)),
        };
        var left = width - (detail.Length == 0 ? 0 : detail.Length + 2);
        if (left < 1)
        {
            return detail.Length > width ? detail[..Math.Max(0, width)] : detail;
        }
        name = name.Length > left ? name[..(left - 1)] + "}" : name;
        return detail.Length == 0 ? name.PadRight(width) : name.PadRight(left) + "  " + detail;
    }

    private static string SizeOf(FileEntry row) => UiText.Get("Info.FileSize", "File size:") + " " + (row.SizeText ?? row.Size.ToFileSize().Trim());

    /// <summary>The row's folder and name in what the info line has left beside its prefix and its detail.</summary>
    private static string Fitted(FileEntry row, string prefix, string detail, int width) =>
        row.Label(width - prefix.Length - 1 - (detail.Length == 0 ? 0 : detail.Length + 2));

    /// <summary>A folder's file count (recursive), or "Files: …" until it is counted.</summary>
    private string FolderCountText(FileEntry row)
    {
        lock (_lookGate)
        {
            return _countedFolder == FolderPath(row) && _countedFiles is { } files
                ? string.Format(UiText.Get("Info.Files", "Files: {0}"), files.ToString("N0"))
                : UiText.Get("Info.FilesPending", "Files:") + " …";
        }
    }

    /// <summary>
    /// The warning that says what is off about a local file, when its name or its first bytes are not what they claim; null when nothing is.
    /// The first bytes are read on the cursor's look (<see cref="FollowCursor"/>), and the warning appears once they are.
    /// </summary>
    private string? DisguiseWarning(FileEntry row)
    {
        if (!IsLocal || row.IsFolder)
        {
            return null;
        }
        var path = FolderPath(row);
        FileDisguiseCache.TryGet(path, out FileKind kind);
        var findings = FileDisguiseCache.Findings(path, row.Name);
        return findings == DisguiseFindings.None ? null : FileDisguiseMessage.Summary(row.Name, findings, kind);
    }

    private bool IsLocal => !Folder.Contains("://", StringComparison.Ordinal);

    private string FolderPath(FileEntry row) => Path.Combine(Folder, row.Name);

    /// <summary>
    /// The row under the cursor, looked at on a background task once the cursor stops on it: a folder's files are counted, and a local
    /// file's first bytes are checked. A move of the cursor cancels the look still running. The info line reads the results when it draws.
    /// </summary>
    private void FollowCursor()
    {
        _look?.Cancel();
        _look = null;
        if (_current is not { } row || row.Name == ".." || !IsLocal || Folder.Length == 0)
        {
            return;
        }
        var look = _look = new CancellationTokenSource();
        var path = FolderPath(row);
        if (row.IsFolder)
        {
            _ = Task.Run(() => CountFiles(path, row.Name, look.Token), CancellationToken.None);
        }
        else
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await FileDisguiseChecker.DetectAsync(path, look.Token);
                }
                catch (OperationCanceledException)
                {
                    // The cursor moved on.
                }
            }, CancellationToken.None);
        }
    }

    /// <summary>Counts the files under a folder, stopping when the look is cancelled. A folder that cannot be read in full is not counted.</summary>
    private void CountFiles(string path, string name, CancellationToken token)
    {
        long files = 0;
        try
        {
            foreach (var _ in Directory.EnumerateFiles(path, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
            {
                token.ThrowIfCancellationRequested();
                files++;
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (IOException)
        {
            return;
        }
        lock (_lookGate)
        {
            _countedFolder = path;
            _countedFiles = files;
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
    }

    private void OnPropertyChanged([CallerMemberName] string name = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
