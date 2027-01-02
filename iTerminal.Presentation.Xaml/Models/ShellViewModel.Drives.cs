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

    /// <summary>The questions a transfer asks when the target is short of room: pause, or go on anyway.</summary>
    public void UsePrompts(iConsole.Services.IErrorPromptService? prompts) => _prompts = prompts;

    /// <summary>Whether the panel shows a drive rather than a local folder.</summary>
    public bool IsOnDrive(PanelSide side) => DriveOf(side) is not null;

    /// <summary>The drive the panel shows, or null for a local folder.</summary>
    public IContentModel? DriveOf(PanelSide side) => side == PanelSide.Left ? _leftDrive : _rightDrive;

    /// <summary>The local folder a command runs in: the panel's folder, or on a drive the folder the panel came from.</summary>
    public string LocalFolderOf(PanelSide side) =>
        DriveOf(side) is null ? FolderOf(side) : (side == PanelSide.Left ? _leftReturn : _rightReturn) ?? Directory.GetCurrentDirectory();

    /// <summary>
    /// Connects a remote panel's drive again and lists it. A plain refresh lists again over a session that dropped, which a protocol that
    /// does not reconnect on its own cannot do; this opens the URL afresh (a dead session is replaced, a live one is kept) and then lists
    /// it. It runs on a background task, so the key that asked for it returns at once; the rows arrive through the drive's entries, as
    /// they do for any drive. A local panel or a drive that is not remote is only listed again.
    /// </summary>
    public void ReconnectDrive(PanelSide side)
    {
        if (DriveOf(side) is not { } drive)
        {
            Reload(string.Empty);
            return;
        }
        if (drive is not iTerminal.Presentation.Model.ContentModels.ContentModelRemoteDrive)
        {
            drive.Refresh(true);
            return;
        }
        var url = drive.Url;
        Status = $"Reconnecting to {url.Host}.";
        _ = Task.Run(() =>
        {
            drive.SetUrl(url);
            drive.Refresh(true);
        });
    }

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
        // The drive lists itself; the folder the panel left is no longer watched.
        UnwatchLocal(side);
        // A drive's parent row is told by its display name: its name may be the drive's own (an archive's escaped path).
        IReadOnlyList<FileEntry> rows = [.. drive.Entries.AsSnapshot().Select(entry => iTerminal.Domain.Model.ParentEntry.IsParentEntry(entry)
            ? new FileEntry("..", true, Url: entry.Url)
            : new FileEntry(
            // A folder that is a local path (a search hit) has no name of its own in its URL: the last part of the path.
            entry.Name.Length > 0 ? entry.Name : Path.GetFileName(Path.TrimEndingDirectorySeparator(entry.Url.FullName)), entry.Url.PathType == PathType.Folder,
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
        if (drive is iTerminal.Presentation.Model.ContentModels.ContentModelSearchResults)
        {
            // A hit's display name is its path below the searched folder; what comes before the name is shown with it.
            Dictionary<string, string> paths = drive.Entries.AsSnapshot().Where(entry => entry.Url is not null)
                .GroupBy(entry => entry.Url.FullUrl).ToDictionary(group => group.Key, group => group.First().DisplayName);
            rows = [.. rows.Select(row => row.Name != ".." && row.Url is { } hit && paths.TryGetValue(hit.FullUrl, out var path)
                    && path.Length > row.Name.Length && path.EndsWith(row.Name, StringComparison.Ordinal)
                ? row with { Folder = path[..^row.Name.Length] }
                : row)];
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
        TransferProgressModel? progress = null, bool verify = false, iConsole.Tasks.PauseGate? gate = null)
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
        var failed = true;
        try
        {
            foreach (var entry in rows)
            {
                token.ThrowIfCancellationRequested();
                if (gate is not null)
                {
                    await gate.WaitWhilePausedAsync(token);
                }
                progress?.StartRow(entry.Name);
                if (entry.IsFolder)
                {
                    // A folder on a drive is walked through its IFolderListingFileSystem; a drive that cannot list is skipped as before.
                    if (source is not null && source is not IFolderListingFileSystem)
                    {
                        skipped.Add(entry.Name + " (a folder)");
                        progress?.RowDone(1, entry.Size);
                        continue;
                    }
                    var sourceFolder = entry.Url ?? new Url(Path.Combine(FolderOf(side), entry.Name));
                    var before = skipped.Count;
                    var targetLocal = Path.Combine(targetFolder, entry.Name);
                    Url? targetFolderUrl = target is null ? null : new Url(iTerminal.Application.Helper.UrlPath.Child(target.Url.FullUrl, entry.Name, isFolder: true));
                    if (target is null)
                    {
                        Directory.CreateDirectory(targetLocal);
                    }
                    else if (!target.ExistsFolder(targetFolderUrl!))
                    {
                        await target.CreateFolderAsync(targetFolderUrl!);
                    }
                    // A local folder is measured for the room it needs; a folder on a drive is not measured, so it is not checked up front.
                    var folderBytes = source is null ? Measure(Path.Combine(FolderOf(side), entry.Name)).Bytes : 0L;
                    await EnsureRoomAsync(FilesOf(source), sourceFolder, FilesOf(target), target is null ? new Url(targetLocal) : targetFolderUrl!, folderBytes, move, token);
                    done += await CopyFolderAcrossAsync(source, target, Path.Combine(FolderOf(side), entry.Name), sourceFolder, targetLocal,
                        targetFolderUrl, overwrite, resolver, verify, gate, skipped, token);
                    if (move && skipped.Count == before)
                    {
                        if (source is null)
                        {
                            Directory.Delete(Path.Combine(FolderOf(side), entry.Name), recursive: true);
                        }
                        else
                        {
                            source.DeleteFolder(sourceFolder, recursive: true, moveToRecycleBin: false);
                        }
                    }
                    progress?.RowDone(1, entry.Size);
                    continue;
                }
                var sourceLocal = Path.Combine(FolderOf(side), entry.Name);
                var sourceUrl = source is null ? new Url(sourceLocal) : entry.Url ?? new Url(sourceLocal);
                if (source is not null && !await source.ExistsFileAsync(sourceUrl, token))
                {
                    skipped.Add(entry.Name + " (could not be read)");
                    progress?.RowDone(1, entry.Size);
                    continue;
                }
                Url targetFile;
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
                    targetFile = new Url(path);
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
                    targetFile = targetUrl;
                }
                await EnsureRoomAsync(FilesOf(source), sourceUrl, FilesOf(target), targetFile, entry.Size, move, token);
                // The bytes move as they are read, so the bar follows the file; the row closes with what the stream did not report.
                var counter = new TransferByteCounter(progress);
                await DriveStreamCopy.CopyFileAsync(source, sourceUrl, target, targetFile, counter, token, gate);
                if (verify)
                {
                    // Before a move deletes the source: a mismatch throws, and the source is kept.
                    await VerifyDriveCopyAsync(FilesOf(source), sourceUrl, FilesOf(target), targetFile, token);
                }
                if (move)
                {
                    if (source is null)
                    {
                        File.Delete(sourceLocal);
                    }
                    else
                    {
                        source.DeleteFile(sourceUrl, moveToRecycleBin: false);
                    }
                }
                done++;
                progress?.RowDone(1, Math.Max(0, entry.Size - counter.Reported));
            }
            failed = false;
        }
        catch (OperationCanceledException exception) when (exception.InnerException is not TimeoutException)
        {
            // Cancel, at a conflict or from the window: the files already done stay done.
            cancelled = true;
            failed = false;
        }
        finally
        {
            // A failure goes on to be shown; the panels and the status line first say how far the run came.
            _driveMessage = $"{(move ? "Moved" : "Copied")} {done} file{(done == 1 ? string.Empty : "s")}"
                + (skipped.Count == 0 ? "." : $"; not {string.Join(", ", skipped)}.")
                + (cancelled ? " Cancelled." : string.Empty)
                + (failed ? " Stopped by an error." : string.Empty);
            source?.Refresh(forceRefresh: true);
            target?.Refresh(forceRefresh: true);
            Reload(_driveMessage);
        }
    }

    /// <summary>One child of a folder being copied across drives: its name, its address and whether it is a folder.</summary>
    private sealed record DriveChild(string Name, Url Url, bool IsFolder);

    /// <summary>The file system a side's rows are read from or written to: the drive, or the local file service when the side is a local folder.</summary>
    private iConsole.Interfaces.IFileSystem FilesOf(IContentModel? drive) => drive ?? (iConsole.Interfaces.IFileSystem)_files;

    /// <summary>Compares a copy made across drives with its source by size and SHA-256; a mismatch throws and the copy stays.</summary>
    private static Task VerifyDriveCopyAsync(iConsole.Interfaces.IFileSystem source, Url sourceUrl, iConsole.Interfaces.IFileSystem target, Url targetUrl, CancellationToken token) =>
        new iTerminal.Application.Services.Checksums.TransferVerifier(new iTerminal.Application.Services.Checksums.ChecksumService())
            .VerifyAsync(source, target, sourceUrl, targetUrl, null, token);

    /// <summary>
    /// Copies the files and folders of a folder across drives. A drive's folder is listed
    /// through <see cref="IFolderListingFileSystem"/>; a local folder is read from disk. A file already at the target is asked
    /// about (or skipped when the run does not ask), and a folder already there is merged into.
    /// </summary>
    private async Task<int> CopyFolderAcrossAsync(IContentModel? source, IContentModel? target, string sourceLocal, Url sourceFolder,
        string targetLocal, Url? targetFolder, bool overwrite, FileConflictResolver? resolver, bool verify, iConsole.Tasks.PauseGate? gate,
        List<string> skipped, CancellationToken token)
    {
        var copied = 0;
        foreach (var child in ChildrenOf(source, sourceLocal, sourceFolder))
        {
            token.ThrowIfCancellationRequested();
            if (gate is not null)
            {
                await gate.WaitWhilePausedAsync(token);
            }
            var childLocal = Path.Combine(sourceLocal, child.Name);
            var childTargetLocal = Path.Combine(targetLocal, child.Name);
            Url? childTargetUrl = target is null || targetFolder is null ? null : new Url(iTerminal.Application.Helper.UrlPath.Child(targetFolder.FullUrl, child.Name, isFolder: child.IsFolder));
            if (child.IsFolder)
            {
                if (target is null)
                {
                    Directory.CreateDirectory(childTargetLocal);
                }
                else if (childTargetUrl is not null && !target.ExistsFolder(childTargetUrl))
                {
                    await target.CreateFolderAsync(childTargetUrl);
                }
                copied += await CopyFolderAcrossAsync(source, target, childLocal, child.Url, childTargetLocal, childTargetUrl, overwrite, resolver, verify, gate, skipped, token);
                continue;
            }
            var childUrl = source is null ? new Url(childLocal) : child.Url;
            if (source is not null && !await source.ExistsFileAsync(childUrl, token))
            {
                skipped.Add(child.Name + " (could not be read)");
                continue;
            }
            if (target is null)
            {
                var path = childTargetLocal;
                if (File.Exists(path) && !overwrite)
                {
                    var decision = resolver is null ? null
                        : await resolver.DecideAsync(childUrl, new Url(path), (url, _) => Task.FromResult(File.Exists(url.FullName)), token);
                    if (decision is null || decision.Skip)
                    {
                        skipped.Add(child.Name + " (exists)");
                        continue;
                    }
                    path = decision.Target.FullName;
                }
                await DriveStreamCopy.CopyFileAsync(source, childUrl, null, new Url(path), progress: null, token, gate);
                if (verify)
                {
                    await VerifyDriveCopyAsync(FilesOf(source), childUrl, _files, new Url(path), token);
                }
            }
            else if (childTargetUrl is not null)
            {
                var targetUrl = childTargetUrl;
                if (target.ExistsFile(targetUrl) && !overwrite)
                {
                    var decision = resolver is null ? null
                        : await resolver.DecideAsync(childUrl, targetUrl, (url, _) => Task.FromResult(target.ExistsFile(url)), token);
                    if (decision is null || decision.Skip)
                    {
                        skipped.Add(child.Name + " (exists)");
                        continue;
                    }
                    targetUrl = decision.Target;
                }
                await DriveStreamCopy.CopyFileAsync(source, childUrl, target, targetUrl, progress: null, token, gate);
                if (verify)
                {
                    await VerifyDriveCopyAsync(FilesOf(source), childUrl, target, targetUrl, token);
                }
            }
            copied++;
        }
        return copied;
    }

    /// <summary>The children of a folder: read from disk for a local folder, or listed by the drive's <see cref="IFolderListingFileSystem"/>.</summary>
    private static IReadOnlyList<DriveChild> ChildrenOf(IContentModel? source, string sourceLocal, Url sourceFolder)
    {
        if (source is null)
        {
            return Directory.EnumerateFileSystemEntries(sourceLocal)
                .Select(path => new DriveChild(Path.GetFileName(path), new Url(path), Directory.Exists(path)))
                .ToList();
        }
        if (source is not IFolderListingFileSystem listing)
        {
            return [];
        }
        return listing.ListChildren(sourceFolder)
            .Select(child => new DriveChild(child.FullUrl.TrimEnd('/').Split('/').Last(), child, source.ExistsFolder(child)))
            .ToList();
    }
}
