using iConsole.Data;
using iTerminal.Application.Services.Drives;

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

/// <summary>The drives the application's drive job found: its volumes, and the cloud and memory drives, as the original lists them.</summary>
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

/// <summary>A row of the disk manager's table.</summary>
public sealed record VolumeRow(DiskEntry Disk)
{
    public override string ToString()
    {
        var used = Disk is { TotalBytes: > 0 and var total, FreeBytes: { } free }
            ? Bar((double)(total - free) / total)
            : "-";
        return $"{Fit(Disk.Root, 20),-20} {Fit(Disk.Label, 12),-12} {Fit(Disk.Kind, 9),-9} {Fit(Disk.FileSystem, 12),-12} {Size(Disk.TotalBytes),9} {Size(Disk.FreeBytes),9}  {used}";
    }

    public bool Equals(VolumeRow? other) => other is not null && other.Disk.Root == Disk.Root;

    public override int GetHashCode() => Disk.Root.GetHashCode(StringComparison.Ordinal);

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
        return $"{size:0.#} {units[unit]}";
    }

    private static string Bar(double fraction)
    {
        var filled = (int)Math.Round(Math.Clamp(fraction, 0, 1) * 5);
        return new string('█', filled) + new string('░', 5 - filled) + $" {fraction * 100:0}%";
    }

    /// <summary>The text, or its start and an ellipsis when it is wider than the column.</summary>
    private static string Fit(string text, int width) => text.Length > width ? text[..(width - 1)] + "…" : text;
}

/// <summary>
/// Alt+F9: the volumes as a table (drive, label, type, file system, total, free, used), and what can be done to the one under the cursor
/// (<see cref="IDriveActionsService"/>): Enter opens it in the panel, E ejects it after a y (one a panel shows is said to be in use), F
/// formats it in a dialog of its own that wants the drive letter typed back, refused for the system drive and any drive in use, M mounts
/// or unmounts a disk image, R reads the list again. An action runs on a background task and the status line says so until it ends.
/// </summary>
public sealed class DiskManagerModel(IDiskList disks, IDriveActionsService actions, Func<IEnumerable<string>> panelFolders) : ObservableModel
{
    private IReadOnlyList<VolumeRow> _rows = [];
    private VolumeRow? _current;
    private string _status = string.Empty;
    private Task<DriveActionResult>? _work;
    private string? _pendingEject;

    public static string Header => $"{"Drive",-20} {"Label",-12} {"Type",-9} {"File system",-12} {"Total",9} {"Free",9}  Used";

    public static string Footer => "Enter open  E eject  F format  M disk image  R read again  / filter  Esc close";

    private IReadOnlyList<VolumeRow> _all = [];
    private string _filter = string.Empty;

    /// <summary>What the list is filtered by: a part of a drive, label, type or file system, any case.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value))
            {
                Rows = Filtered();
                Current = _rows.FirstOrDefault();
                Status = _rows.Count == 0 && _all.Count > 0 ? "No drive matches the filter." : Summary;
            }
        }
    }

    /// <summary>The count under the list, as the original's: how many drives are shown of how many.</summary>
    public string Summary => _all.Count == 0 ? "No drives were found yet." : $"{_rows.Count} of {_all.Count} drives, all types";

    /// <summary>The selected drive's first detail line, as the original's.</summary>
    public string DetailLine => Current is { } row ? $" Drive       {row.Disk.Root}" : string.Empty;

    /// <summary>The selected drive's second detail line: what kind of drive it is.</summary>
    public string TypeLine => Current is { } row ? " Type        " + Describe(row.Disk) : string.Empty;

    private static string Describe(DiskEntry disk) => disk.IsVolume ? disk.Kind : disk.Kind == "Cloud"
        ? "Cloud drive (its files are on the service, read through its account)"
        : "Memory drive (lives in this program and is saved to its database)";

    private IReadOnlyList<VolumeRow> Filtered()
    {
        var text = _filter.Trim();
        return [.. _all.Where(row => text.Length == 0 || new[] { row.Disk.Root, row.Disk.Label, row.Disk.Kind, row.Disk.FileSystem }
            .Any(field => field.Contains(text, StringComparison.OrdinalIgnoreCase)))];
    }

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
                OnPropertyChanged(nameof(DetailLine));
                OnPropertyChanged(nameof(TypeLine));
            }
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingEject is not null;

    public void Read()
    {
        var at = _current;
        _all = [.. disks.Read().Select(disk => new VolumeRow(disk))];
        Rows = Filtered();
        Current = (at is null ? null : _rows.FirstOrDefault(row => row.Equals(at))) ?? _rows.FirstOrDefault();
        OnPropertyChanged(nameof(DetailLine));
        OnPropertyChanged(nameof(TypeLine));
        if (_work is null && _pendingEject is null)
        {
            Status = Summary;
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
        panelFolders().Any(folder => folder.StartsWith(root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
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

    public string Heading => $"Format {disk.Root}  ({disk.Kind}, {VolumeRow.Size(disk.TotalBytes)})";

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
