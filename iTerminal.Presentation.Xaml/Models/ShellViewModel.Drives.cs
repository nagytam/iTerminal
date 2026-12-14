using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services.Archives;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Opens a drive the panels do not list themselves (an archive, the memory drive, a phone, a remote share) as the application's own
/// content model for a panel, so every drive the application has is one the XAML panels can show.
/// </summary>
public interface IDriveHost
{
    /// <summary>The content model showing <paramref name="url"/> for the panel named <paramref name="panel"/>; null when no drive serves it.</summary>
    IContentModel? Open(string panel, Url url);
}

/// <summary>The drives of the application's <see cref="IContentModelService"/>, which makes a content model per URL scheme.</summary>
public sealed class ContentModelDriveHost(IContentModelService contentModels) : IDriveHost
{
    public IContentModel? Open(string panel, Url url) => contentModels.AddContentModel(panel, url);
}

/// <summary>
/// A panel on a drive. <see cref="OpenUrl"/> shows a URL: a local one as a folder, any other through the drive's content model, whose
/// entries become the panel's rows as they arrive (a drive reads on its own task). Enter goes into a folder or an archive, ".." and
/// Backspace go up, and above the drive's top the panel returns to the local folder it came from. Copy and move take files between a drive
/// and a local folder through the drive's file system; the commands that only know local folders say so on a drive.
/// </summary>
public sealed partial class ShellViewModel
{
    private IDriveHost? _drives;
    private IContentModel? _leftDrive;
    private IContentModel? _rightDrive;
    private string? _leftReturn;
    private string? _rightReturn;
    private (string Folder, Url Parent)? _leftParent;
    private (string Folder, Url Parent)? _rightParent;
    private string? _driveMessage;

    /// <summary>Where the drives come from; without it, the panels show local folders only.</summary>
    public void UseDrives(IDriveHost? drives) => _drives = drives;

    /// <summary>Asks, file by file, what to do with an item already at a copy's or move's target. Without it an existing item is skipped.</summary>
    public void UseConflicts(iConsole.Services.IConflictPromptService? conflicts) => _conflicts = conflicts;

    /// <summary>Whether the panel shows a drive rather than a local folder.</summary>
    public bool IsOnDrive(PanelSide side) => DriveOf(side) is not null;

    /// <summary>The drive the panel shows, or null for a local folder.</summary>
    public IContentModel? DriveOf(PanelSide side) => side == PanelSide.Left ? _leftDrive : _rightDrive;

    /// <summary>The local folder a command runs in: the panel's folder, or on a drive the folder the panel came from.</summary>
    public string LocalFolderOf(PanelSide side) =>
        DriveOf(side) is null ? FolderOf(side) : (side == PanelSide.Left ? _leftReturn : _rightReturn) ?? Directory.GetCurrentDirectory();

    /// <summary>Whether the file is an archive Enter opens as a folder.</summary>
    public static bool IsBrowsableArchive(string name) => ArchiveBrowsing.LooksBrowsable(name);

    /// <summary>Shows <paramref name="url"/> in the panel: a local folder as before, anything else on its drive.</summary>
    public bool OpenUrl(PanelSide side, Url url)
    {
        _driveMessage = null;
        if (url.ContainerType == ContainerType.FileSystem)
        {
            LeaveDrive(side);
            // A folder URL ends in a separator; the panel names the folder without it.
            NavigateTo(side, Path.TrimEndingDirectorySeparator(url.FullName.Length > 0 ? url.FullName : url.Path));
            return true;
        }
        if (_drives is null)
        {
            Status = "Drives are not available here.";
            return false;
        }
        var current = DriveOf(side);
        IContentModel? drive;
        if (current is not null && current.Url.ContainerType == url.ContainerType)
        {
            drive = current;
            drive.SetUrl(url);
        }
        else
        {
            try
            {
                drive = _drives.Open(PanelName(side), url);
            }
            catch (Exception exception) when (exception is NotSupportedException or InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                Status = $"{url.FullUrl} cannot be opened: {exception.Message}";
                return false;
            }
            if (drive is null)
            {
                Status = $"No drive serves {url.FullUrl}.";
                return false;
            }
            if (current is null)
            {
                SetReturn(side, FolderOf(side));
            }
            Watch(side, current, drive);
        }
        SetDrive(side, drive);
        ShowDrive(side);
        return true;
    }

    /// <summary>Enter on a drive's row: a folder (or "..") is entered, a file is left alone.</summary>
    private bool OpenOnDrive(PanelSide side, FileEntry entry)
    {
        if (DriveOf(side) is null)
        {
            return false;
        }
        if (entry.Name == "..")
        {
            GoUpOnDrive(side);
        }
        else if (!ActivateOnDrive(side, entry) && entry.IsFolder && entry.Url is { } url)
        {
            OpenUrl(side, url);
        }
        return true;
    }

    /// <summary>Backspace on a drive: its ".." row, or, at the drive's top, the local folder the panel came from.</summary>
    private bool GoUpOnDrive(PanelSide side)
    {
        var drive = DriveOf(side);
        if (drive is null)
        {
            return false;
        }
        // The ".." row, or, while the drive lists the folder again (after a copy), the parent its last listing had.
        var remembered = side == PanelSide.Left ? _leftParent : _rightParent;
        var parent = EntriesOf(side).FirstOrDefault(row => row.Name == "..")?.Url
            ?? (remembered is { } known && known.Folder == drive.Url.FullUrl ? known.Parent : null);
        // A ".." out to a local folder is where the application last returned to; this panel goes back to where it came from instead.
        if (parent is not null && parent.FullUrl != drive.Url.FullUrl && parent.ContainerType != ContainerType.FileSystem)
        {
            OpenUrl(side, parent);
            return true;
        }
        var back = side == PanelSide.Left ? _leftReturn : _rightReturn;
        LeaveDrive(side);
        NavigateTo(side, back ?? FolderOf(side));
        return true;
    }

    private void LeaveDrive(PanelSide side)
    {
        var drive = DriveOf(side);
        if (drive is null)
        {
            return;
        }
        Watch(side, drive, null);
        SetDrive(side, null);
        if (side == PanelSide.Left)
        {
            _leftFolder = _leftReturn ?? _leftFolder;
        }
        else
        {
            _rightFolder = _rightReturn ?? _rightFolder;
        }
    }

    private void Watch(PanelSide side, IContentModel? old, IContentModel? drive)
    {
        if (old is not null)
        {
            old.Entries.CollectionChanged -= side == PanelSide.Left ? OnLeftDriveChanged : OnRightDriveChanged;
        }
        if (drive is not null)
        {
            drive.Entries.CollectionChanged += side == PanelSide.Left ? OnLeftDriveChanged : OnRightDriveChanged;
        }
    }

    private void OnLeftDriveChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => ShowDrive(PanelSide.Left);

    private void OnRightDriveChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => ShowDrive(PanelSide.Right);

    /// <summary>The drive's entries as the panel's rows; called again whenever the drive's list changes, from whichever thread it changed on.</summary>
    private void ShowDrive(PanelSide side)
    {
        var drive = DriveOf(side);
        if (drive is null)
        {
            return;
        }
        // A drive's parent row is told by its display name: its name may be the drive's own (an archive's escaped path).
        IReadOnlyList<FileEntry> rows = [.. drive.Entries.AsSnapshot().Select(entry => iTerminal.Domain.Model.ParentEntry.IsParentEntry(entry)
            ? new FileEntry("..", true, Url: entry.Url)
            : new FileEntry(entry.Name, entry.Url.PathType == PathType.Folder,
            Url: entry.Url, SizeText: entry.FileSize.Trim().Length == 0 ? null : entry.FileSize.Trim()))];
        if (rows.FirstOrDefault(row => row.Name == "..")?.Url is { } up)
        {
            if (side == PanelSide.Left)
            {
                _leftParent = (drive.Url.FullUrl, up);
            }
            else
            {
                _rightParent = (drive.Url.FullUrl, up);
            }
        }
        var order = OrderOf(side);
        rows = order.Key == SortKey.Name && !order.Descending ? rows : order.Apply(rows);
        if (side == PanelSide.Left)
        {
            _leftFolder = drive.Url.FullUrl;
            _leftEntries = rows;
            OnPropertyChanged(nameof(LeftTitle));
            OnPropertyChanged(nameof(LeftEntries));
        }
        else
        {
            _rightFolder = drive.Url.FullUrl;
            _rightEntries = rows;
            OnPropertyChanged(nameof(RightTitle));
            OnPropertyChanged(nameof(RightEntries));
        }
        // The drive lists itself again after a copy; what the copy said stays until the panel moves.
        UpdateStatus(_driveMessage);
    }

    private void SetDrive(PanelSide side, IContentModel? drive)
    {
        if (side == PanelSide.Left)
        {
            _leftDrive = drive;
        }
        else
        {
            _rightDrive = drive;
        }
    }

    private void SetReturn(PanelSide side, string folder)
    {
        if (side == PanelSide.Left)
        {
            _leftReturn = folder;
        }
        else
        {
            _rightReturn = folder;
        }
    }

    private static string PanelName(PanelSide side) => side == PanelSide.Left ? "XamlLeftPanel" : "XamlRightPanel";

    /// <summary>
    /// Copy or move between a drive and a local folder (or two drives): each file is read through its side's file system and written through
    /// the other's. Folders are not taken off a drive yet, and say so.
    /// </summary>
    private async Task TransferWithDrivesAsync(PanelSide side, IReadOnlyList<FileEntry> entries, string targetFolder, bool overwrite, bool move,
        TransferProgressModel? progress = null)
    {
        var source = DriveOf(side);
        var target = DriveOf(side == PanelSide.Left ? PanelSide.Right : PanelSide.Left);
        var token = progress?.Token ?? CancellationToken.None;
        var rows = entries.Where(IsOperable).ToList();
        var files = rows.Where(row => !row.IsFolder).ToList();
        progress?.SetTotals(files.Count, files.Sum(row => row.Size));
        // One run asks about each file already at the target, as a local copy does.
        var resolver = overwrite || _conflicts is null ? null : new FileConflictResolver(FileConflictMode.Ask, _conflicts);
        var done = 0;
        var skipped = new List<string>();
        var cancelled = false;
        try
        {
            foreach (var entry in rows)
            {
                token.ThrowIfCancellationRequested();
                progress?.StartRow(entry.Name);
                if (entry.IsFolder)
                {
                    skipped.Add(entry.Name + " (a folder)");
                    continue;
                }
                var sourceUrl = entry.Url ?? new Url(Path.Combine(FolderOf(side), entry.Name));
                var bytes = source is null
                    ? await File.ReadAllBytesAsync(Path.Combine(FolderOf(side), entry.Name), token)
                    : (await source.ReadFileAsync(sourceUrl))?.Content;
                if (bytes is null)
                {
                    skipped.Add(entry.Name + " (could not be read)");
                    progress?.RowDone(1, entry.Size);
                    continue;
                }
                if (target is null)
                {
                    var path = Path.Combine(targetFolder, entry.Name);
                    if (File.Exists(path) && !overwrite)
                    {
                        var decision = resolver is null ? null
                            : await resolver.DecideAsync(sourceUrl, new Url(path), (url, _) => Task.FromResult(File.Exists(url.FullName)), token);
                        if (decision is null || decision.Skip)
                        {
                            skipped.Add(entry.Name + " (exists)");
                            progress?.RowDone(1, entry.Size);
                            continue;
                        }
                        path = decision.Target.FullName;
                    }
                    await File.WriteAllBytesAsync(path, bytes, token);
                }
                else
                {
                    var targetUrl = new Url(iTerminal.Application.Helper.UrlPath.Child(target.Url.FullUrl, entry.Name, isFolder: false));
                    if (target.ExistsFile(targetUrl) && !overwrite)
                    {
                        var decision = resolver is null ? null
                            : await resolver.DecideAsync(sourceUrl, targetUrl, (url, _) => Task.FromResult(target.ExistsFile(url)), token);
                        if (decision is null || decision.Skip)
                        {
                            skipped.Add(entry.Name + " (exists)");
                            progress?.RowDone(1, entry.Size);
                            continue;
                        }
                        targetUrl = decision.Target;
                    }
                    await target.WriteFileAsync(targetUrl, new MemoryStream(bytes), token);
                }
                if (move)
                {
                    if (source is null)
                    {
                        File.Delete(Path.Combine(FolderOf(side), entry.Name));
                    }
                    else
                    {
                        source.DeleteFile(sourceUrl, moveToRecycleBin: false);
                    }
                }
                done++;
                progress?.RowDone(1, entry.Size);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancel, at a conflict or from the window: the files already done stay done.
            cancelled = true;
        }
        _driveMessage = $"{(move ? "Moved" : "Copied")} {done} file{(done == 1 ? string.Empty : "s")}"
            + (skipped.Count == 0 ? "." : $"; not {string.Join(", ", skipped)}.")
            + (cancelled ? " Cancelled." : string.Empty);
        source?.Refresh(forceRefresh: true);
        target?.Refresh(forceRefresh: true);
        Reload(_driveMessage);
    }
}
