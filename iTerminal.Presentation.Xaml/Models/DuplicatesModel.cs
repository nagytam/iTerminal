using iConsole.Data;
using iTerminal.Application.Services.Duplicates;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the duplicate list: a group's heading, or one of its copies.</summary>
public sealed record DuplicateRow(DuplicateGroup Group, DuplicateFile? File, string Text)
{
    public override string ToString() => Text;

    /// <summary>The same heading or copy, whatever its text: the list keeps its cursor on it when the marks change.</summary>
    public bool Equals(DuplicateRow? other) => other is not null && other.File?.Path == File?.Path && (File is not null || other.Group.Files[0].Path == Group.Files[0].Path);

    public override int GetHashCode() => (File?.Path ?? Group.Files[0].Path).GetHashCode(StringComparison.Ordinal);
}

/// <summary>
/// Ctrl+Shift+F6: files with identical content under a folder, grouped, largest waste first. Space marks a copy, A marks every copy but the
/// oldest in each group (N: but the newest), U clears the marks, Delete removes the marked files after a y/n, and G takes the panel to the
/// folder of the file under the cursor. One copy of a group is always kept: marking the last unmarked copy is refused, and the bulk marks
/// leave one standing. The scan (<see cref="IDuplicateFinderService"/>) runs in the background; closing the dialog cancels it.
/// </summary>
public sealed class DuplicatesModel(IDuplicateFinderService service, string folder) : ObservableModel
{
    private readonly HashSet<string> _marked = new(StringComparer.Ordinal);
    private DuplicateScan? _scan;
    private IReadOnlyList<DuplicateGroup> _groups = [];
    private IReadOnlyList<DuplicateRow> _rows = [];
    private DuplicateRow? _current;
    private string _status = string.Empty;
    private bool _asking;
    private bool _loaded;

    public string Heading => $"Duplicates under {folder}";

    public IReadOnlyList<DuplicateRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public DuplicateRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsComplete => _loaded;

    public bool IsAsking => _asking;

    public IReadOnlyCollection<string> Marked => _marked;

    public static string Footer => "Space mark  A all but oldest  N all but newest  U clear  Del delete  G go to  R rescan  Esc close";

    public void Start()
    {
        _scan?.Cancel();
        _marked.Clear();
        _groups = [];
        _loaded = false;
        Rows = [];
        _scan = service.Start(folder);
        Status = "Listing…";
    }

    public void Cancel() => _scan?.Cancel();

    /// <summary>On the idle passes: the stage the scan is in, then the groups.</summary>
    public void Tick()
    {
        if (_scan is null || _loaded)
        {
            return;
        }
        if (!_scan.IsComplete)
        {
            Status = _scan.Phase switch
            {
                DuplicateScanPhase.Listing => $"Listing… {_scan.FilesScanned:N0} files",
                DuplicateScanPhase.Sampling => "Comparing the beginnings of files of the same size…",
                _ => $"Reading the candidates… {Percent(_scan.BytesHashed, _scan.BytesToHash)}%",
            };
            return;
        }
        _loaded = true;
        if (_scan.Groups.Count == 0)
        {
            Status = _scan.WasCancelled ? "Stopped." : "No duplicates: every file is unique.";
            return;
        }
        _groups = _scan.Groups;
        Layout();
    }

    /// <summary>Space: marks or unmarks the copy under the cursor; the last unmarked copy of a group cannot be marked.</summary>
    public void Toggle()
    {
        if (_current?.File is not { } file)
        {
            return;
        }
        if (!_marked.Remove(file.Path))
        {
            if (_current.Group.Files.Count(copy => !_marked.Contains(copy.Path)) <= 1)
            {
                Status = "One copy is always kept: that is the last unmarked one.";
                return;
            }
            _marked.Add(file.Path);
        }
        Layout();
        MoveDown();
    }

    /// <summary>A and N: every copy but the oldest (or the newest) of every group.</summary>
    public void MarkAllButOne(bool keepOldest)
    {
        _marked.Clear();
        foreach (var group in _groups)
        {
            var kept = keepOldest ? group.Files.MinBy(copy => copy.Modified) : group.Files.MaxBy(copy => copy.Modified);
            foreach (var copy in group.Files.Where(copy => copy != kept))
            {
                _marked.Add(copy.Path);
            }
        }
        Layout();
    }

    public void ClearMarks()
    {
        _marked.Clear();
        Layout();
    }

    /// <summary>Delete: asks first, in the status line.</summary>
    public void AskDelete()
    {
        if (_marked.Count == 0)
        {
            Status = "Nothing is marked: Space marks a copy, A every copy but the oldest.";
            return;
        }
        _asking = true;
        Status = $"Delete {_marked.Count} marked files? (y/n)";
    }

    /// <summary>The answer: the paths to delete when it was yes, or null.</summary>
    public IReadOnlyList<string>? Answer(bool yes)
    {
        _asking = false;
        if (!yes)
        {
            Layout();
            return null;
        }
        return [.. _marked];
    }

    /// <summary>After the deletion: the groups without what went; a group with one copy left disappears.</summary>
    public void Removed(IReadOnlySet<string> paths)
    {
        _marked.ExceptWith(paths);
        _groups = [.. _groups.Select(group => group.Without(paths)).OfType<DuplicateGroup>()];
        Layout();
        Status = $"Deleted {paths.Count} files. " + Status;
    }

    private void Layout()
    {
        var rows = new List<DuplicateRow>();
        foreach (var group in _groups)
        {
            rows.Add(new DuplicateRow(group, null, $"{group.Files.Count} copies of {Size(group.Size)}, {Size(group.Wasted)} wasted"));
            rows.AddRange(group.Files.Select(copy => new DuplicateRow(group, copy,
                $"  {(_marked.Contains(copy.Path) ? "*" : " ")} {Path.GetRelativePath(folder, copy.Path)}  {copy.Modified:yyyy-MM-dd HH:mm}")));
        }
        var at = _current;
        Rows = rows;
        Current = (at is null ? null : rows.FirstOrDefault(row => row.Equals(at))) ?? rows.FirstOrDefault(row => row.File is not null);
        var wasted = _groups.Sum(group => group.Wasted);
        Status = _groups.Count == 0
            ? "No duplicates left."
            : $"{_groups.Count} groups, {Size(wasted)} wasted. {_marked.Count} marked.";
    }

    private void MoveDown()
    {
        if (_current is null)
        {
            return;
        }
        var index = _rows.ToList().IndexOf(_current);
        var next = _rows.Skip(index + 1).FirstOrDefault(row => row.File is not null);
        if (next is not null)
        {
            Current = next;
        }
    }

    private static long Percent(long done, long total) => total <= 0 ? 0 : done * 100 / total;

    private static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0.#} MB",
        _ => $"{bytes / 1024.0 / 1024 / 1024:0.#} GB",
    };
}
