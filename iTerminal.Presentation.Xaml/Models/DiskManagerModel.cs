using iConsole.Localization;
using iConsole.Data;
using iTerminal.Application.Services.Drives;
using iConsole.Helper;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A volume the disk manager lists.</summary>
/// <param name="Root">Where it is mounted: <c>E:\</c> on Windows, <c>/media/usb</c> elsewhere.</param>
/// <param name="Kind">Fixed, Removable, Network, CD-ROM, …</param>
/// <param name="IsVolume">A disk or a drive letter: a cloud or memory drive is listed too, but ejecting, formatting and imaging do not apply to it.</param>
public sealed record DiskEntry(string Root, string Label, string FileSystem, string Kind, long? TotalBytes, long? FreeBytes, bool IsRemovable, bool IsVolume = true);

/// <summary>The volumes the disk manager lists.</summary>
public interface IDiskList
{
    IReadOnlyList<DiskEntry> Read();
}

/// <summary>The drives the application's drive job found: its volumes, and the cloud and memory drives.</summary>
public sealed class DriveInfoDiskList(iTerminal.Presentation.Model.DriveInfoModel drives) : IDiskList
{
    public IReadOnlyList<DiskEntry> Read() =>
        [.. drives.Drives.ToList().Where(IsListed).Select(drive => drive.DriveInfo is { } info
            ? new DiskEntry(info.Name, drive.VolumeLabel, drive.FileSystem, info.DriveType.ToString(), drive.TotalBytes, drive.FreeBytes,
                info.DriveType == DriveType.Removable)
            : new DiskEntry(drive.Name, string.Empty, string.Empty, drive.IsCloud ? "Cloud" : "Memory", null, null, false, IsVolume: false))];

    private static bool IsListed(iTerminal.Domain.Data.Drive drive) =>
        drive.DriveInfo is not null || drive.IsCloud || drive.Url?.ContainerType == ContainerType.MemoryDrive;
}

/// <summary>A row of the disk manager's table: the drive, and the text the table draws for it at the width the table had when it was built.</summary>
public sealed record VolumeRow(DiskEntry Disk, string Text)
{
    public override string ToString() => Text;

    public bool Equals(VolumeRow? other) => other is not null && other.Disk.Root == Disk.Root;

    public override int GetHashCode() => Disk.Root.GetHashCode(StringComparison.Ordinal);
}

/// <summary>The table's columns, in the order they are drawn.</summary>
public enum DiskColumn { Drive, Label, Type, FileSystem, Total, Free, Used }

/// <summary>The columns that fit a table, and how they are laid out.</summary>
public static class DiskColumns
{
    /// <summary>Cells of the usage bar, and the percentage after it in a field of three and a sign.</summary>
    public const int UsageBarCells = 10;
    public const int UsedWidth = UsageBarCells + 5;
    public const int TotalWidth = 9;
    public const int FreeWidth = 9;
    public const int LabelWidth = 14;
    public const int TypeWidth = 10;
    public const int FileSystemWidth = 11;

    /// <summary>The narrowest the drive column may get before an optional column is left out.</summary>
    public const int MinDriveWidth = 14;

    private static readonly DiskColumn[] OptionalColumns = [DiskColumn.Label, DiskColumn.Type, DiskColumn.FileSystem];

    /// <summary>The columns that fit a table of this width: the drive, total, free and used always, and the others while the drive keeps its minimum.</summary>
    public static List<DiskColumn> For(int tableWidth)
    {
        int usable = tableWidth - 1;
        var chosen = new List<DiskColumn> { DiskColumn.Drive, DiskColumn.Total, DiskColumn.Free, DiskColumn.Used };
        foreach (var optional in OptionalColumns)
        {
            chosen.Add(optional);
            if (DriveWidthFor(chosen, usable) < MinDriveWidth)
            {
                chosen.Remove(optional);
            }
        }

        return [.. chosen.OrderBy(column => column)];
    }

    /// <summary>The drive column's width for the columns that are shown in a usable width.</summary>
    public static int DriveWidthFor(IReadOnlyList<DiskColumn> columns, int usable) =>
        usable - columns.Sum(FixedWidthOf) - (columns.Count - 1);

    public static int FixedWidthOf(DiskColumn column) => column switch
    {
        DiskColumn.Label => LabelWidth,
        DiskColumn.Type => TypeWidth,
        DiskColumn.FileSystem => FileSystemWidth,
        DiskColumn.Total => TotalWidth,
        DiskColumn.Free => FreeWidth,
        DiskColumn.Used => UsedWidth,
        _ => 0,
    };

    /// <summary>Whether a column's figures are right-aligned: the sizes and the usage.</summary>
    public static bool IsRightAligned(DiskColumn column) => column is DiskColumn.Total or DiskColumn.Free or DiskColumn.Used;

    public static string Title(DiskColumn column) => column switch
    {
        DiskColumn.Drive => "Drive",
        DiskColumn.Label => "Label",
        DiskColumn.Type => "Type",
        DiskColumn.FileSystem => "File system",
        DiskColumn.Total => "Total",
        DiskColumn.Free => "Free",
        _ => "Used",
    };

    /// <summary>The cells of a row or of the header, in the order of the columns, at the drive column's width.</summary>
    public static string Line(IReadOnlyList<DiskColumn> columns, int driveWidth, Func<DiskColumn, string> cell)
    {
        var parts = columns.Select(column =>
        {
            var width = column == DiskColumn.Drive ? driveWidth : FixedWidthOf(column);
            var text = Fit(cell(column), width);
            return IsRightAligned(column) ? text.PadLeft(width) : text.PadRight(width);
        });
        return string.Join(' ', parts);
    }

    /// <summary>The text, or its start and an ellipsis when it is wider than the column.</summary>
    private static string Fit(string text, int width) => text.Length > width ? text[..(width - 1)] + "…" : text;

    /// <summary>A size: bytes, or one decimal in the largest unit that fits.</summary>
    public static string Size(long? bytes)
    {
        if (bytes is not { } value)
        {
            return "-";
        }
        string[] units = ["B", "KB", "MB", "GB", "TB", "PB"];
        double size = value;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return unit == 0 ? $"{value} B" : $"{size:0.#} {units[unit]}";
    }

    /// <summary>A usage bar of <see cref="UsageBarCells"/> cells and the percentage it stands for.</summary>
    public static string UsageBar(double used) =>
        iConsole.Controls.Charts.Gauge.BuildBar(used, UsageBarCells) + $" {used * 100,3:0}%";
}

/// <summary>
/// Alt+F9: the volumes as a table (drive, label, type, file system, total, free, used), and what can be done to the one under the cursor
/// (<see cref="IDriveActionsService"/>): Enter opens it in the panel, E ejects it after a y (one a panel shows is said to be in use), F
/// formats it in a dialog of its own that wants the drive letter typed back, refused for the system drive and any drive in use, M mounts
/// or unmounts a disk image, R reads the list again. "/" filters it, T shows one kind of drive, and Ctrl+Left and Ctrl+Right, with Ctrl+Down,
/// choose and reverse the sort. An action runs on a background task and the status line says so until it ends.
/// </summary>
public sealed class DiskManagerModel(IDiskList disks, IDriveActionsService actions, Func<IEnumerable<string>> panelFolders) : ObservableModel
{
    /// <summary>The kinds the T key cycles through; the first shows every drive.</summary>
    public enum KindFilter { All, Fixed, Removable, Network, Optical }

    /// <summary>The table's width when the dialog has not measured it yet: the dialog's default frame, less its border and scroll bar.</summary>
    private const int DefaultTableWidth = 108;

    private IReadOnlyList<DiskEntry> _all = [];
    private IReadOnlyList<VolumeRow> _rows = [];
    private VolumeRow? _current;
    private string _status = string.Empty;
    private Task<DriveActionResult>? _work;
    private string? _pendingEject;
    private string _filter = string.Empty;
    private KindFilter _kind = KindFilter.All;
    private DiskColumn? _sortColumn;
    private bool _sortDescending;
    private int _tableWidth = DefaultTableWidth;
    private bool _loaded;
    private IReadOnlyList<DiskColumn> _columns = DiskColumns.For(DefaultTableWidth);

    /// <summary>The drive column's width at the table's current width.</summary>
    private int DriveWidth => Math.Max(4, DiskColumns.DriveWidthFor(_columns, _tableWidth - 1));

    /// <summary>The header over the table, aligned with the rows at the current width.</summary>
    public string Header => DiskColumns.Line(_columns, DriveWidth, column => DiskColumns.Title(column));

    /// <summary>The bottom line of the dialog's frame; the key bar shows the others.</summary>
    public static string Footer => "Enter:open  E:eject  F:format  M:disk image  R:refresh  /:filter  Esc:close";

    /// <summary>What the list is filtered by: a part of a drive, label, type or file system, any case.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value))
            {
                Status = string.Empty;
                Rebuild();
            }
        }
    }

    /// <summary>The count under the list: how many drives are shown of how many, and of which kind.</summary>
    /// <remarks>With a filter typed, it names the text: a match may be on a column the table has no room to show.</remarks>
    public string Summary => _filter.Trim().Length > 0
        ? string.Format(UiText.Get("DiskManager.SummaryMatching", "{0} of {1} drives match \"{2}\", {3}"), _rows.Count, _all.Count, _filter.Trim(), KindText)
        : $"{_rows.Count} of {_all.Count} drives, {KindText}";

    /// <summary>The line under the list: the last action's result or question, else the count, or that work is going on.</summary>
    public string StatusLine => Status.Length > 0 ? Status : _work is not null ? UiText.Get("DiskManager.Working", "Working...") : Summary;

    /// <summary>The text of the list while it is empty.</summary>
    public string EmptyText => !_loaded ? UiText.Get("DiskManager.Reading", " Reading the drives…")
        : _filter.Trim().Length > 0 || _kind != KindFilter.All ? UiText.Get("DiskManager.NoMatch", " No drive matches the filter.")
        : UiText.Get("DiskManager.None", " No drives found.");

    /// <summary>The six lines of facts under the table for the drive under the cursor; the rest are empty.</summary>
    public IReadOnlyList<string> DetailLines
    {
        get
        {
            var lines = new string[DetailRowCount];
            Array.Fill(lines, string.Empty);
            if (_current is not { } row)
            {
                return lines;
            }

            var disk = row.Disk;
            if (!disk.IsVolume)
            {
                lines[0] = Detail("Drive", disk.Root);
                lines[1] = Detail("Type", disk.Kind == "Cloud"
                    ? "Cloud drive (lives on the provider's servers)"
                    : "Memory drive (lives in this program and is saved to its database)");
                return lines;
            }

            lines[0] = Detail("Drive", $"{disk.Root}   {(string.IsNullOrEmpty(disk.Label) ? "(no label)" : disk.Label)}");
            lines[1] = Detail("Type", $"{disk.Kind}   {disk.FileSystem}");
            if (disk.TotalBytes is { } total && disk.FreeBytes is { } free)
            {
                lines[2] = Detail("Space", $"{DiskColumns.Size(free)} free of {DiskColumns.Size(total)}");
                if (total > 0)
                {
                    lines[3] = Detail("Used", DiskColumns.UsageBar((double)(total - free) / total));
                }
            }
            return lines;
        }
    }

    /// <summary>How many lines of facts the details pane holds.</summary>
    public const int DetailRowCount = 6;

    public IReadOnlyList<VolumeRow> Rows
    {
        get => _rows;
        private set => Set(ref _rows, value);
    }

    public VolumeRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                OnPropertyChanged(nameof(DetailLines));
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingEject is not null;

    /// <summary>The table's width changed: its columns are laid out again at that width.</summary>
    public void Resize(int tableWidth)
    {
        if (tableWidth == _tableWidth)
        {
            return;
        }
        _tableWidth = tableWidth;
        _columns = DiskColumns.For(tableWidth);
        Rebuild();
        OnPropertyChanged(nameof(Header));
    }

    /// <summary>Sorts by a column; the same column again reverses the order.</summary>
    public void SortBy(DiskColumn column)
    {
        if (column == _sortColumn)
        {
            _sortDescending = !_sortDescending;
        }
        else
        {
            _sortColumn = column;
            _sortDescending = DiskColumns.IsRightAligned(column);
        }
        Rebuild();
    }

    /// <summary>Ctrl+Left and Ctrl+Right: the next or the previous visible column becomes the sort column.</summary>
    public void StepSort(int step)
    {
        int current = _sortColumn is { } sort ? _columns.ToList().IndexOf(sort) : -1;
        int next = current < 0 ? (step > 0 ? 0 : _columns.Count - 1) : (current + step + _columns.Count) % _columns.Count;
        SortBy(_columns[next]);
    }

    /// <summary>Ctrl+Down: the sort is reversed, on the drive column when none was chosen yet.</summary>
    public void ReverseSort() => SortBy(_sortColumn ?? DiskColumn.Drive);

    /// <summary>T: the next kind of drive, then all of them again.</summary>
    public void CycleKind()
    {
        _kind = (KindFilter)(((int)_kind + 1) % Enum.GetValues<KindFilter>().Length);
        Status = string.Empty;
        Rebuild();
    }

    private string KindText => _kind switch
    {
        KindFilter.Fixed => "Fixed",
        KindFilter.Removable => "Removable",
        KindFilter.Network => "Network",
        KindFilter.Optical => "CD-ROM",
        _ => "all types",
    };

    public void Read()
    {
        _all = [.. disks.Read()];
        _loaded = true;
        Rebuild();
        if (_work is null && _pendingEject is null)
        {
            Status = string.Empty;
        }
    }

    /// <summary>What an action done elsewhere (the format form, the disk image dialog) said; the list is read again.</summary>
    public void Report(string message)
    {
        Read();
        Status = message;
    }

    public void AskEject()
    {
        if (_current is { Disk.IsVolume: false })
        {
            Status = "Only a disk can be ejected.";
            return;
        }
        if (_current is not { } row || !Ready())
        {
            return;
        }
        _pendingEject = row.Disk.Root;
        Status = InUse(row.Disk.Root)
            ? $"{row.Disk.Root} is open in a panel. Eject it? (y/n)"
            : $"Eject {row.Disk.Root}? (y/n)";
    }

    public void Answer(bool yes)
    {
        var root = _pendingEject;
        _pendingEject = null;
        if (yes && root is not null)
        {
            Status = $"Ejecting {root}…";
            _work = Task.Run(() => actions.EjectAsync(root));
        }
        else
        {
            Status = "Not ejected.";
        }
    }

    /// <summary>F: the format form's model, or null with the reason in the status line.</summary>
    public FormatDriveModel? Format()
    {
        if (_current is { Disk.IsVolume: false })
        {
            Status = "Only a disk can be formatted.";
            return null;
        }
        if (_current is not { } row || !Ready())
        {
            return null;
        }
        if (!actions.CanFormat)
        {
            Status = "Drives are formatted on Windows.";
            return null;
        }
        if (actions.WhyCannotFormat(row.Disk.Root, panelFolders()) is { } reason)
        {
            Status = reason;
            return null;
        }
        return new FormatDriveModel(actions, row.Disk);
    }

    /// <summary>On the idle passes: an action's outcome, and the list read again after it.</summary>
    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        Read();
        Status = work.IsFaulted ? work.Exception?.GetBaseException().Message ?? "Failed." : work.Result.Message;
    }

    /// <summary>Esc takes an eject question away first, then the filter.</summary>
    public bool TakeBackOneLayer()
    {
        if (_pendingEject is not null)
        {
            _pendingEject = null;
            Status = string.Empty;
            return true;
        }
        if (_filter.Length > 0)
        {
            Filter = string.Empty;
            return true;
        }
        // The T kind filter counts as a filter too: Esc puts all the drives back before it closes anything.
        if (_kind != KindFilter.All)
        {
            _kind = KindFilter.All;
            Rebuild();
            return true;
        }
        return false;
    }

    /// <summary>Rebuilds the rows from the listing: the filter, the kind, the sort and the width; the cursor stays on its drive.</summary>
    private void Rebuild()
    {
        var at = _current;
        var text = _filter.Trim();
        var shown = _all.Where(disk => Matches(disk, text) && MatchesKind(disk));
        var ordered = Sorted(shown).ToList();
        var driveWidth = DriveWidth;
        Rows = [.. ordered.Select(disk => new VolumeRow(disk, DiskColumns.Line(_columns, driveWidth, column => Cell(disk, column))))];
        Current = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(StatusLine));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(Header));
    }

    private static string Cell(DiskEntry disk, DiskColumn column) => column switch
    {
        DiskColumn.Drive => disk.Root,
        DiskColumn.Label => disk.Label,
        DiskColumn.Type => disk.Kind,
        DiskColumn.FileSystem => disk.FileSystem,
        DiskColumn.Total => DiskColumns.Size(disk.TotalBytes),
        DiskColumn.Free => DiskColumns.Size(disk.FreeBytes),
        _ => disk.TotalBytes is > 0 and var total && disk.FreeBytes is { } free
            ? DiskColumns.UsageBar((double)(total - free) / total)
            : "-",
    };

    private static bool Matches(DiskEntry disk, string text) => text.Length == 0 || new[] { disk.Root, disk.Label, disk.Kind, disk.FileSystem }
        .Any(field => field.Contains(text, StringComparison.OrdinalIgnoreCase));

    private bool MatchesKind(DiskEntry disk) => _kind switch
    {
        KindFilter.All => true,
        KindFilter.Fixed => disk.Kind == "Fixed",
        KindFilter.Removable => disk.Kind == "Removable",
        KindFilter.Network => disk.Kind == "Network",
        _ => disk.Kind == "CDRom",
    };

    private IEnumerable<DiskEntry> Sorted(IEnumerable<DiskEntry> disks) => _sortColumn switch
    {
        null => disks,
        DiskColumn.Label => Order(disks, disk => disk.Label),
        DiskColumn.Type => Order(disks, disk => disk.Kind),
        DiskColumn.FileSystem => Order(disks, disk => disk.FileSystem),
        DiskColumn.Total => Order(disks, disk => disk.TotalBytes ?? -1),
        DiskColumn.Free => Order(disks, disk => disk.FreeBytes ?? -1),
        DiskColumn.Used => Order(disks, disk => disk.TotalBytes is > 0 and var total && disk.FreeBytes is { } free
            ? (double)(total - free) / total
            : -1),
        _ => Order(disks, disk => disk.Root),
    };

    private IEnumerable<DiskEntry> Order<TKey>(IEnumerable<DiskEntry> disks, Func<DiskEntry, TKey> key)
        where TKey : IComparable<TKey>
    {
        var byKey = _sortDescending ? disks.OrderByDescending(key) : disks.OrderBy(key);
        return byKey.ThenBy(disk => disk.Root, StringComparer.CurrentCultureIgnoreCase);
    }

    private static string Detail(string label, string value) => label.PadRight(12) + value;

    private bool Ready()
    {
        if (_work is null)
        {
            return true;
        }
        Status = "Still working on the last request.";
        return false;
    }

    private bool InUse(string root) =>
        panelFolders().Any(folder => folder.StartsWith(root, FileNameComparison.Comparison));
}

/// <summary>
/// Formats a drive: the file system, the volume label, quick or full, and the drive letter typed back to confirm, without which nothing
/// happens. A drive with no letter is not formatted here. The format runs on a background task; a failure stays in the form.
/// </summary>
public sealed class FormatDriveModel(IDriveActionsService actions, DiskEntry disk) : ObservableModel
{
    private string _fileSystem = DriveActionsService.FileSystems.FirstOrDefault(fs => string.Equals(fs, disk.FileSystem, StringComparison.OrdinalIgnoreCase))
        ?? DriveActionsService.FileSystems[0];
    private string _label = disk.Label;
    private bool _quick = true;
    private string _confirmation = string.Empty;
    private string _message = "Everything on this drive will be erased.";
    private Task<DriveActionResult>? _work;

    public string Heading => $"Format {disk.Root}  ({disk.Kind}, {DiskColumns.Size(disk.TotalBytes)})";

    public static IReadOnlyList<string> FileSystems => DriveActionsService.FileSystems;

    public string FileSystem { get => _fileSystem; set { if (value is not null) { Set(ref _fileSystem, value); } } }

    public string VolumeLabel { get => _label; set => Set(ref _label, value ?? string.Empty); }

    public bool Quick { get => _quick; set => Set(ref _quick, value); }

    public string Confirmation { get => _confirmation; set => Set(ref _confirmation, value ?? string.Empty); }

    public string Message { get => _message; private set => Set(ref _message, value); }

    public static string Footer => "Enter format  Tab next  Esc cancel";

    /// <summary>What the format said once it worked; the form closes on it.</summary>
    public string? Done { get; private set; }

    public void Start()
    {
        if (_work is not null)
        {
            Message = "The drive is already being formatted.";
            return;
        }
        if (!DriveActionsService.TryLetter(disk.Root, out var letter))
        {
            Message = "Not a lettered drive.";
            return;
        }
        if (!string.Equals(_confirmation.Trim().TrimEnd(':', '\\', '/'), letter.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            Message = $"Type {letter} to confirm that {letter}: is to be erased.";
            return;
        }
        Message = $"Formatting {letter}: …";
        var options = new DriveFormatOptions(_fileSystem, _label.Trim(), _quick);
        _work = Task.Run(() => actions.FormatAsync(disk.Root, options));
    }

    public void Tick()
    {
        if (_work is not { IsCompleted: true } work)
        {
            return;
        }
        _work = null;
        var result = work.IsFaulted ? new DriveActionResult(false, work.Exception?.GetBaseException().Message ?? "Failed.") : work.Result;
        if (result.Success)
        {
            Done = result.Message;
        }
        else
        {
            Message = result.Message;
        }
    }
}
