using iConsole.Controls.Charts;
using iConsole.Data;
using iConsole.Helper;
using iTerminal.Application.Services.DiskUsage;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A row of the disk usage list: an entry of the folder shown, drawn with a bar of its share of that folder.</summary>
public sealed record DiskRow(DiskUsageNode Node, string Text)
{
    public override string ToString() => Text;

    /// <summary>The same entry, whatever its text: the list keeps its cursor on it.</summary>
    public bool Equals(DiskRow? other) => other is not null && ReferenceEquals(other.Node, Node);

    public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Node);
}

/// <summary>
/// Where the space went under a folder: the walk (<see cref="IDiskUsageService"/>) runs on a background task, and the model reads its
/// counters on the dialog's idle passes until the tree is complete. Then every level lists largest first, each row a bar of its share,
/// its size and percentage; Enter goes into a folder, Backspace comes out (back on the folder it came from), S sorts by name, R measures
/// again. Moving around the tree reads nothing from the disk.
/// </summary>
public sealed class DiskUsageModel(IDiskUsageService service, string path) : ObservableModel
{
    private const int BarWidth = 16;
    private readonly Dictionary<DiskUsageNode, DiskUsageNode> _cameFrom = [];
    private DiskUsageScan? _scan;
    private DiskUsageNode? _shown;
    private IReadOnlyList<DiskRow> _rows = [];
    private DiskRow? _current;
    private string _status = string.Empty;
    private bool _byName;

    /// <summary>The width of the rows; set by the dialog.</summary>
    public int Width { get; set; } = 70;

    public IReadOnlyList<DiskRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public DiskRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    /// <summary>The folder shown, its size and counts; or how far the walk is.</summary>
    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    /// <summary>The folder shown, or the one being measured.</summary>
    public string Heading => _shown?.Path ?? path;

    public bool IsComplete => _scan?.IsComplete == true && _shown is not null;

    public static string Footer => "Enter into  Bksp out  S sort by name/size  R measure again  Esc close";

    /// <summary>Starts the walk; the dialog cancels it when it closes.</summary>
    public void Start()
    {
        _scan?.Cancel();
        _scan = service.Start(path);
        _shown = null;
        _cameFrom.Clear();
        Rows = [];
        Tick();
    }

    public void Cancel() => _scan?.Cancel();

    /// <summary>On every idle pass: the walk's counters while it runs, the tree's top level once it is done.</summary>
    public void Tick()
    {
        if (_scan is not { } scan || _shown is not null)
        {
            return;
        }
        if (scan.Root is { } root)
        {
            Show(root, null);
            return;
        }
        Status = scan.Completion.IsCompleted
            ? (scan.WasCancelled ? "Cancelled." : $"Could not measure {path}.")
            : $"Measuring: {scan.FilesScanned:N0} files, {scan.BytesScanned.ToFileSize()} so far";
    }

    /// <summary>Enter: into the folder under the cursor.</summary>
    public void Enter()
    {
        if (_current is { Node: { IsFolder: true, IsOther: false } node } && _shown is not null)
        {
            _cameFrom[_shown] = node;
            Show(node, null);
        }
    }

    /// <summary>Backspace: out to the folder above, the cursor on the folder this was.</summary>
    public void Leave()
    {
        if (_shown?.Parent is { } parent)
        {
            Show(parent, _shown);
        }
    }

    /// <summary>S: by name, or back to largest first.</summary>
    public void ToggleSort()
    {
        _byName = !_byName;
        if (_shown is not null)
        {
            Show(_shown, _current?.Node);
        }
    }

    private void Show(DiskUsageNode folder, DiskUsageNode? cursor)
    {
        _shown = folder;
        IEnumerable<DiskUsageNode> children = folder.Children;
        if (_byName)
        {
            children = children.OrderBy(node => node.IsOther).ThenByDescending(node => node.IsFolder).ThenBy(node => node.Name, StringComparer.OrdinalIgnoreCase);
        }
        var nameWidth = Math.Max(16, Width - BarWidth - 18);
        Rows = [.. children.Select(node => new DiskRow(node, Row(node, folder.Size, nameWidth)))];
        Current = _rows.FirstOrDefault(row => ReferenceEquals(row.Node, cursor)) ?? _rows.FirstOrDefault();
        var root = _scan?.Root;
        Status = $"{folder.Size.ToFileSize()} in {folder.FileCount:N0} files, {folder.FolderCount:N0} folders"
            + (root is null || folder == root ? string.Empty : $"   {Percent(folder.Size, root.Size).Trim()} of {root.Name}")
            + (_byName ? "   by name" : string.Empty);
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(IsComplete));
    }

    private static string Row(DiskUsageNode node, long whole, int nameWidth)
    {
        var name = node.IsFolder && !node.IsOther ? node.Name + "/" : node.Name;
        if (node.Inaccessible)
        {
            name += " (not all readable)";
        }
        name = name.Length > nameWidth ? name[..(nameWidth - 1)] + "…" : name.PadRight(nameWidth);
        var bar = BarChart.BuildBar(whole <= 0 ? 0 : (double)node.Size / whole, BarWidth).Replace(' ', '░');
        return $"{name} {bar} {node.Size.ToFileSize(),10} {Percent(node.Size, whole)}";
    }

    private static string Percent(long part, long whole) => whole <= 0 ? "  0%" : $"{Math.Min(100d, 100d * part / whole),3:0}%";
}
