using System.ComponentModel;
using System.Runtime.CompilerServices;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Transfers;
using iConsole.Data;
using iConsole.Helper;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The state of the main screen: the two folders and their rows, the status line, and the file operations between them. The
/// listings come from the application's <see cref="IDirectoryLister"/> and the changes from its <see cref="IFileSystemService"/>,
/// so the panels act on the same files the file manager does.
/// </summary>
public sealed partial class ShellViewModel : INotifyPropertyChanged
{
    private const int MaxEntries = 10_000;
    private readonly IDirectoryLister _lister;
    private readonly IFileSystemService _files;
    private readonly bool _useRecycleBin;
    private iConsole.Services.IConflictPromptService? _conflicts;
    private iConsole.Services.IErrorPromptService? _prompts;
    private iTerminal.Domain.Model.PanelViewOptions _options = new();
    private string _leftFolder;
    private string _rightFolder;
    private IReadOnlyList<FileEntry> _leftEntries = [];
    private IReadOnlyList<FileEntry> _rightEntries = [];
    private string _status = string.Empty;
    private PanelOrder _leftOrder = PanelOrder.Default;
    private PanelOrder _rightOrder = PanelOrder.Default;
    private PanelFilter? _leftFilter;
    private PanelFilter? _rightFilter;

    /// <param name="useRecycleBin">Deleted items go to the recycle bin. The end-to-end suite turns it off, so no test touches the user's bin.</param>
    public ShellViewModel(IDirectoryLister lister, IFileSystemService files, string leftFolder, string rightFolder, bool useRecycleBin = true)
    {
        _lister = lister;
        _files = files;
        _useRecycleBin = useRecycleBin;
        _leftFolder = Path.GetFullPath(leftFolder);
        _rightFolder = Path.GetFullPath(rightFolder);
        _leftEntries = Read(_leftFolder);
        _rightEntries = Read(_rightFolder);
        WatchLocal(PanelSide.Left, _leftFolder);
        WatchLocal(PanelSide.Right, _rightFolder);
        UpdateStatus();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string LeftTitle => ((_leftDrive as iTerminal.Presentation.Model.ContentModels.ITitledDrive)?.Title ?? _leftFolder) + (_leftFilter is { } filter ? $"  [{filter.Description}]" : string.Empty);

    public string RightTitle => ((_rightDrive as iTerminal.Presentation.Model.ContentModels.ITitledDrive)?.Title ?? _rightFolder) + (_rightFilter is { } filter ? $"  [{filter.Description}]" : string.Empty);

    public IReadOnlyList<FileEntry> LeftEntries => _leftEntries;

    public IReadOnlyList<FileEntry> RightEntries => _rightEntries;

    public string Status
    {
        get => _status;
        internal set => Set(ref _status, value);
    }

    /// <summary>The folder a panel shows.</summary>
    public string FolderOf(PanelSide side) => side == PanelSide.Left ? _leftFolder : _rightFolder;

    /// <summary>The folder a panel's operations go to: the other panel's folder.</summary>
    public string TargetOf(PanelSide side) => FolderOf(side == PanelSide.Left ? PanelSide.Right : PanelSide.Left);

    /// <summary>Opens the row: a folder is entered, ".." goes up, a file is left alone.</summary>
    public void Open(PanelSide side, FileEntry entry)
    {
        if (OpenOnDrive(side, entry))
        {
            return;
        }
        if (!entry.IsFolder && _drives is not null && IsBrowsableArchive(entry.Name))
        {
            OpenUrl(side, iTerminal.Application.Services.Archives.ArchiveDriveUrl.Build(Path.Combine(FolderOf(side), entry.Name)));
            return;
        }
        if (entry.Name == "..")
        {
            GoUp(side);
        }
        else if (entry.IsFolder)
        {
            Navigate(side, Path.Combine(FolderOf(side), entry.Name));
        }
    }

    /// <summary>Shows the parent of the panel's folder. A root folder has none.</summary>
    public void GoUp(PanelSide side)
    {
        if (GoUpOnDrive(side))
        {
            return;
        }
        var parent = Directory.GetParent(FolderOf(side));
        if (parent is not null)
        {
            Navigate(side, parent.FullName);
        }
    }

    /// <summary>The order a panel's rows are in.</summary>
    public PanelOrder OrderOf(PanelSide side) => side == PanelSide.Left ? _leftOrder : _rightOrder;

    /// <summary>Orders a panel's rows again, by the order chosen in the Sort dialog.</summary>
    public void SetOrder(PanelSide side, PanelOrder order)
    {
        if (side == PanelSide.Left)
        {
            _leftOrder = order;
            _leftEntries = order.Apply(_leftEntries);
            OnPropertyChanged(nameof(LeftEntries));
        }
        else
        {
            _rightOrder = order;
            _rightEntries = order.Apply(_rightEntries);
            OnPropertyChanged(nameof(RightEntries));
        }
        UpdateStatus($"Sorted by {PanelOrder.NameOf(order.Key).ToLowerInvariant()}{(order.Descending ? ", descending" : string.Empty)}.");
    }

    /// <summary>Whether a delete can go to the recycle bin here; the end-to-end suite's policy says no.</summary>
    public bool CanRecycle => _useRecycleBin;

    /// <summary>Copies the row to the other panel's folder. The name is kept; an existing item is not overwritten.</summary>
    public Task CopyAsync(PanelSide side, FileEntry entry) => CopyAsync(side, [entry], TargetOf(side), overwrite: false);

    /// <summary>Copies the row into <paramref name="targetFolder"/>, keeping its name; an existing item is replaced only when asked.</summary>
    public Task CopyAsync(PanelSide side, FileEntry entry, string targetFolder, bool overwrite) => CopyAsync(side, [entry], targetFolder, overwrite);

    /// <summary>Copies the rows into <paramref name="targetFolder"/>; one that exists there is skipped unless overwriting.</summary>
    public Task CopyAsync(PanelSide side, IReadOnlyList<FileEntry> entries, string targetFolder, bool overwrite) =>
        TransferAsync(side, entries, targetFolder, overwrite, move: false);

    /// <summary>Moves the row to the other panel's folder. Like copy, an existing item is not overwritten.</summary>
    public Task MoveAsync(PanelSide side, FileEntry entry) => MoveAsync(side, [entry], TargetOf(side), overwrite: false);

    /// <summary>Moves the row into <paramref name="targetFolder"/>, keeping its name; an existing item is replaced only when asked.</summary>
    public Task MoveAsync(PanelSide side, FileEntry entry, string targetFolder, bool overwrite) => MoveAsync(side, [entry], targetFolder, overwrite);

    /// <summary>Moves the rows into <paramref name="targetFolder"/>; one that exists there is skipped unless overwriting.</summary>
    public Task MoveAsync(PanelSide side, IReadOnlyList<FileEntry> entries, string targetFolder, bool overwrite) =>
        TransferAsync(side, entries, targetFolder, overwrite, move: true);

    /// <summary>
    /// Copies or moves the rows into <paramref name="targetFolder"/>, one row under <paramref name="newName"/> when given. Verified,
    /// every file's copy is compared with its source by SHA-256, and a move removes the source only when they all match.
    /// </summary>
    public async Task TransferAsync(PanelSide side, IReadOnlyList<FileEntry> entries, string targetFolder, bool overwrite, bool move,
        string? newName = null, bool verify = false, TransferProgressModel? progress = null, iConsole.Tasks.PauseGate? gate = null,
        TransferCopyOptions? copy = null)
    {
        var copyOptions = copy ?? TransferCopyOptions.Plain;
        var done = move ? "Moved" : "Copied";
        if (IsOnDrive(PanelSide.Left) || IsOnDrive(PanelSide.Right))
        {
            await TransferWithDrivesAsync(side, entries, targetFolder, overwrite, move, progress, verify, gate);
            return;
        }
        var rows = entries.Where(IsOperable).ToList();
        var moved = new List<FileEntry>();
        var skipped = 0;
        var cancelled = false;
        // The window's totals come from measuring the rows first; without a window nothing is measured.
        var sizes = rows.Select(entry => progress is null ? (Files: 0L, Bytes: 0L) : Measure(Path.Combine(FolderOf(side), entry.Name))).ToList();
        progress?.SetTotals(sizes.Sum(size => size.Files), sizes.Sum(size => size.Bytes));
        var token = progress?.Token ?? CancellationToken.None;
        // One run asks about each item already at the target; its "apply to all" answer lasts for this run only.
        var resolver = overwrite || _conflicts is null ? null : new FileConflictResolver(FileConflictMode.Ask, _conflicts);
        try
        {
            for (var index = 0; index < rows.Count; index++)
            {
                var entry = rows[index];
                var (files, bytes) = sizes[index];
                token.ThrowIfCancellationRequested();
                // A paused transfer waits here, between rows; the file being copied finishes first.
                if (gate is not null)
                {
                    await gate.WaitWhilePausedAsync(token);
                }
                var source = Path.Combine(FolderOf(side), entry.Name);
                var target = newName is not null && rows.Count == 1 ? Path.Combine(targetFolder, newName) : Path.Combine(targetFolder, entry.Name);
                var replace = overwrite;
                progress?.StartRow(entry.Name);
                // A copy stopped part way, which resume continues, is not a conflict: the copy finishes it rather than asking.
                var resuming = !move && copyOptions.Resume && File.Exists(source) && Exists(target) && ResumableFileCopy.IsPartialOf(source, target);
                if (Exists(target) && !overwrite && !resuming)
                {
                    if (resolver is null)
                    {
                        Status = $"{entry.Name} already exists in the other panel.";
                        skipped++;
                        progress?.RowDone(files, bytes);
                        continue;
                    }
                    var decision = await resolver.DecideAsync(new iConsole.Data.Url(source), new iConsole.Data.Url(target),
                        (url, _) => Task.FromResult(Exists(url.FullName)), token);
                    if (decision.Skip)
                    {
                        skipped++;
                        progress?.RowDone(files, bytes);
                        continue;
                    }
                    target = decision.Target.FullName;
                    replace = decision.Replace;
                }
                await EnsureRoomAsync(_files, new iConsole.Data.Url(source), _files, new iConsole.Data.Url(target), bytes, move, token);
                await PlaceAsync(source, target, replace, move, verify, token, copyOptions);
                moved.Add(entry);
                progress?.RowDone(files, bytes);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancel at a conflict ends the run; the rows already done stay done.
            cancelled = true;
        }
        var notes = (skipped > 0 ? $" {skipped} already there, skipped." : string.Empty) + (cancelled ? " Cancelled." : string.Empty);
        if (moved.Count > 0)
        {
            Reload($"{done} {Describe(moved)}." + notes);
        }
        else if (cancelled || skipped > 0)
        {
            UpdateStatus(notes.Trim());
        }
    }

    /// <summary>
    /// Copies or moves one local row. Verified, the copy is compared with its source before a move deletes the source; a mismatch throws and
    /// keeps the source, and the copy stays where it is.
    /// </summary>
    private async Task PlaceAsync(string source, string target, bool replace, bool move, bool verify, CancellationToken token,
        TransferCopyOptions? copy = null)
    {
        // A file copy with resume or a rate limit is streamed in chunks; a move is a rename on one volume, and a folder is copied as before.
        var streamed = !move && copy is { IsPlain: false } && File.Exists(source);
        if (!verify && !streamed)
        {
            await (move ? _files.MoveAsync(source, target, replace, token) : _files.CopyAsync(source, target, replace, token));
            return;
        }
        if (streamed)
        {
            await ResumableFileCopy.CopyAsync(source, target, copy!, token);
        }
        else
        {
            await _files.CopyAsync(source, target, replace, token);
        }
        if (verify)
        {
            await VerifyCopyAsync(source, target);
        }
        if (move)
        {
            if (Directory.Exists(source))
            {
                Directory.Delete(source, recursive: true);
            }
            else
            {
                File.Delete(source);
            }
        }
    }

    /// <summary>
    /// Before a write, asks when the target's volume has less free space than <paramref name="bytes"/>: the transfer guard offers to pause
    /// until room is made, or to go on anyway. Nothing is asked when the volume cannot say how much is free, or when a move is a rename on
    /// one volume.
    /// </summary>
    private Task EnsureRoomAsync(iConsole.Interfaces.IFileSystem sourceFiles, iConsole.Data.Url source, iConsole.Interfaces.IFileSystem targetFiles,
        iConsole.Data.Url target, long bytes, bool deletesSource, CancellationToken token)
    {
        var guard = iTerminal.Presentation.Tasks.TransferSpaceGuard.For(sourceFiles, source, targetFiles, target, deletesSource, _prompts);
        return guard is null ? Task.CompletedTask : guard.EnsureAsync(() => bytes, token);
    }

    /// <summary>How many files a row holds and how many bytes they take, for the progress window. A folder counts its files; a file that cannot be read is left out.</summary>
    public static (long Files, long Bytes) Measure(string path)
    {
        if (Directory.Exists(path))
        {
            long files = 0;
            long bytes = 0;
            foreach (var file in Directory.EnumerateFiles(path, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
            {
                files++;
                bytes += SizeOf(file);
            }
            return (files, bytes);
        }
        return File.Exists(path) ? (1, SizeOf(path)) : (0, 0);
    }

    private static long SizeOf(string file)
    {
        try
        {
            return new FileInfo(file).Length;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    /// <summary>Compares every file of the source with its copy; the first that differs is named.</summary>
    private static async Task VerifyCopyAsync(string source, string target)
    {
        var pairs = Directory.Exists(source)
            ? Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).Select(file => (From: file, To: Path.Combine(target, Path.GetRelativePath(source, file))))
            : [(From: source, To: target)];
        foreach (var (from, to) in pairs.ToList())
        {
            static Task<string> Hash(string path) => iTerminal.Application.Services.Checksums.ChecksumService.ComputeOneAsync(
                new iConsole.Data.Url(path), null, iTerminal.Application.Services.Checksums.ChecksumAlgorithm.Sha256);
            if (!File.Exists(to) || await Hash(from) != await Hash(to))
            {
                throw new IOException($"Verification failed: {to} is not the same as {from}.");
            }
        }
    }

    /// <summary>One row by its name, several by their number.</summary>
    public static string Describe(IReadOnlyList<FileEntry> entries) => entries.Count == 1 ? entries[0].Name : $"{entries.Count} items";

    /// <summary>Creates a folder in the panel's folder.</summary>
    public async Task MakeFolderAsync(PanelSide side, string name)
    {
        var path = Path.Combine(FolderOf(side), name);
        if (Exists(path))
        {
            Status = $"{name} already exists.";
            return;
        }
        await _files.CreateFolderAsync(path);
        Reload($"Created {name}.");
    }

    /// <summary>Creates an empty file in the panel's folder, and puts the cursor on it.</summary>
    public async Task MakeFileAsync(PanelSide side, string name)
    {
        var path = Path.Combine(FolderOf(side), name);
        if (Exists(path))
        {
            Status = $"{name} already exists.";
            return;
        }
        await _files.WriteFileAsync(path, new MemoryStream());
        Reload($"Created {name}.");
    }

    /// <summary>Deletes the row: a folder with everything in it. The recycle bin takes it when the view model has one.</summary>
    public Task DeleteAsync(PanelSide side, FileEntry entry) => DeleteAsync(side, [entry], _useRecycleBin);

    /// <summary>Deletes the row, to the recycle bin when asked and the policy has one, or for good.</summary>
    public Task DeleteAsync(PanelSide side, FileEntry entry, bool moveToRecycleBin) => DeleteAsync(side, [entry], moveToRecycleBin);

    /// <summary>Deletes the rows, to the recycle bin when asked and the policy has one, or for good.</summary>
    public async Task DeleteAsync(PanelSide side, IReadOnlyList<FileEntry> entries, bool moveToRecycleBin)
    {
        var rows = entries.Where(IsOperable).ToList();
        if (rows.Count == 0)
        {
            return;
        }
        var recycle = moveToRecycleBin && _useRecycleBin;
        foreach (var entry in rows)
        {
            var path = Path.Combine(FolderOf(side), entry.Name);
            if (entry.IsFolder)
            {
                await _files.DeleteFolderAsync(path, recursive: true, moveToRecycleBin: recycle, CancellationToken.None);
            }
            else
            {
                await _files.DeleteFileAsync(path, recycle, CancellationToken.None);
            }
        }
        Reload($"Deleted {Describe(rows)}.");
    }

    /// <summary>Renames the row in its folder; an existing item is replaced only when asked.</summary>
    public async Task RenameAsync(PanelSide side, FileEntry entry, string newName, bool overwrite)
    {
        if (!IsOperable(entry))
        {
            return;
        }
        var folder = FolderOf(side);
        await _files.MoveAsync(Path.Combine(folder, entry.Name), Path.Combine(folder, newName), overwrite);
        _renamed = (folder, entry.Name, newName);
        Reload($"Renamed {entry.Name} to {newName}.");
    }

    /// <summary>The row is a file or folder of the panel, not the ".." row.</summary>
    public static bool IsOperable(FileEntry entry) => entry.Name != "..";

    private bool Exists(string path) => Directory.Exists(path) || File.Exists(path);

    /// <summary>Shows <paramref name="folder"/> in the panel; a folder that is gone leaves the panel as it is.</summary>
    public void NavigateTo(PanelSide side, string folder)
    {
        if (IsOnDrive(side) && Directory.Exists(folder))
        {
            LeaveDrive(side);
        }
        if (Directory.Exists(folder))
        {
            Navigate(side, Path.GetFullPath(folder));
        }
    }

    private void Navigate(PanelSide side, string folder)
    {
        if (IsOnDrive(side) && folder == FolderOf(side))
        {
            ShowDrive(side);
            return;
        }
        if (side == PanelSide.Left)
        {
            _leftFolder = folder;
            _leftEntries = Read(folder, _leftOrder, _leftFilter);
            OnPropertyChanged(nameof(LeftTitle));
            OnPropertyChanged(nameof(LeftEntries));
        }
        else
        {
            _rightFolder = folder;
            _rightEntries = Read(folder, _rightOrder, _rightFilter);
            OnPropertyChanged(nameof(RightTitle));
            OnPropertyChanged(nameof(RightEntries));
        }
        WatchLocal(side, folder);
        UpdateStatus();
    }

    /// <summary>Reads both folders again, after a change either of them may show, and says what happened.</summary>
    /// <summary>Makes a link at <paramref name="linkPath"/> to <paramref name="targetPath"/>, and lists both panels again.</summary>
    public async Task CreateLinkAsync(iTerminal.Application.Services.Links.ILinkService links, string linkPath, string targetPath,
        iTerminal.Application.Services.Links.LinkKind kind, bool relative)
    {
        try
        {
            await links.CreateAsync(kind, linkPath, targetPath, relative);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            // Reported the way a failed copy is.
            throw new IOException(exception.Message, exception);
        }
        Reload($"Linked {Path.GetFileName(linkPath)} to {targetPath}.");
    }

    /// <summary>Gives the rows a colour and tags, and says so in the status line.</summary>
    public async Task LabelAsync(iTerminal.Application.Services.Labels.IFileLabelService labels, PanelSide side, IReadOnlyList<FileEntry> rows,
        Func<iTerminal.Application.Services.Labels.FileLabel, iTerminal.Application.Services.Labels.FileLabel> change)
    {
        await labels.UpdateAsync([.. rows.Select(row => Path.Combine(FolderOf(side), row.Name))], change);
        Status = $"Labelled {Describe(rows)}.";
    }

    /// <summary>The names in the panel's folder, for the multi-rename planner: every entry but the parent row.</summary>
    public IReadOnlyList<string> NamesIn(PanelSide side) => [.. EntriesOf(side).Where(row => row.Name != "..").Select(row => row.Name)];

    /// <summary>Carries out the renames the multi-rename planner passed, in batch order; a failure stops the batch and is reported.</summary>
    public async Task MultiRenameAsync(PanelSide side, IReadOnlyList<iTerminal.Application.Rename.RenameRow> renames)
    {
        var folder = FolderOf(side);
        var done = 0;
        try
        {
            foreach (var row in renames)
            {
                await _files.MoveAsync(Path.Combine(folder, row.OldName), Path.Combine(folder, row.NewName), false);
                done++;
            }
        }
        finally
        {
            Reload($"Renamed {done} of {renames.Count}.");
        }
    }

    private IReadOnlyList<FileEntry> EntriesOf(PanelSide side) => side == PanelSide.Left ? _leftEntries : _rightEntries;

    /// <summary>Both panels listed again, after something outside the panels (a user menu entry, a shell) may have changed them.</summary>
    public void Relist(string message) => Reload(message);

    /// <summary>The file system the panels list, for the folder comparison.</summary>
    public iConsole.Interfaces.IFileSystem Files => _files;

    /// <summary>Carries out a synchronisation plan between the two panels' folders, and lists both again.</summary>
    public async Task SynchronizeAsync(iTerminal.Presentation.Services.Compare.SyncPlan plan)
    {
        var task = new iTerminal.Presentation.Tasks.FolderSyncTask(plan, _leftFolder, _files, _rightFolder, _files);
        try
        {
            await task.RunAsync();
        }
        finally
        {
            Reload(task.Error is { Length: > 0 } error ? $"Synchronising failed: {error}" : $"Synchronised: {plan.Summary()}");
        }
    }

    /// <summary>Packs the rows into the archive, folders with everything in them, and lists both panels again.</summary>
    public async Task CompressAsync(iTerminal.Application.Services.Archives.IArchiveCompressionService service, PanelSide side, IReadOnlyList<FileEntry> rows,
        string archivePath, iTerminal.Application.Services.Archives.CompressionOptions options)
    {
        var folder = FolderOf(side);
        var items = new List<iTerminal.Application.Services.Archives.ArchiveItem>();
        foreach (var row in rows)
        {
            Collect(Path.Combine(folder, row.Name), row.Name, items, archivePath);
        }
        var result = await service.CompressAsync(archivePath, items, options, null, CancellationToken.None);
        Reload($"Packed {result.Added} into {Path.GetFileName(archivePath)}." + (result.Skipped > 0 ? $" {result.Skipped} already there, kept." : string.Empty));
    }

    /// <summary>Unpacks each archive into its folder, and lists both panels again.</summary>
    public async Task ExtractAsync(iTerminal.Application.Services.Archives.IArchiveExtractionService service, IReadOnlyList<(string Archive, string Folder)> plan, bool overwrite, string? password = null)
    {
        int extracted = 0, skipped = 0;
        foreach (var (archive, folder) in plan)
        {
            Directory.CreateDirectory(folder);
            var result = await service.ExtractAsync(archive, folder, new iTerminal.Application.Services.Archives.ExtractionOptions(string.IsNullOrEmpty(password) ? null : password, overwrite), null, CancellationToken.None);
            extracted += result.Extracted;
            skipped += result.Skipped;
        }
        Reload($"Unpacked {extracted} files." + (skipped > 0 ? $" {skipped} already there, kept." : string.Empty));
    }

    /// <summary>A file or folder, and everything in a folder, as archive entries; the archive itself is left out, and links are not followed.</summary>
    private static void Collect(string path, string entryName, List<iTerminal.Application.Services.Archives.ArchiveItem> items, string archivePath)
    {
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(archivePath), FileNameComparison.Comparison))
        {
            return;
        }
        if (Directory.Exists(path))
        {
            var folder = new DirectoryInfo(path);
            items.Add(new(entryName + "/", true, 0, folder.LastWriteTime, path));
            if (folder.LinkTarget is not null)
            {
                return;
            }
            foreach (var child in folder.EnumerateFileSystemInfos())
            {
                Collect(child.FullName, entryName + "/" + child.Name, items, archivePath);
            }
            return;
        }
        var file = new FileInfo(path);
        items.Add(new(entryName, false, file.Length, file.LastWriteTime, path));
    }

    /// <summary>Deletes files by path, to the recycle bin when the policy has one, and lists both panels again: the paths that went.</summary>
    public async Task<IReadOnlySet<string>> DeleteFilesAsync(IReadOnlyList<string> paths)
    {
        var gone = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            try
            {
                if (await _files.DeleteFileAsync(path, _useRecycleBin, CancellationToken.None))
                {
                    gone.Add(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Left in the list: it is still there.
            }
        }
        Reload($"Deleted {gone.Count} of {paths.Count} files.");
        return gone;
    }

    private void Reload(string message)
    {
        // A drive lists itself; its rows arrive through ShowDrive.
        if (_leftDrive is null)
        {
            _leftEntries = Read(_leftFolder, _leftOrder, _leftFilter);
        }
        if (_rightDrive is null)
        {
            _rightEntries = Read(_rightFolder, _rightOrder, _rightFilter);
        }
        OnPropertyChanged(nameof(LeftEntries));
        OnPropertyChanged(nameof(RightEntries));
        UpdateStatus(message);
    }

    /// <summary>The rows of a folder: a ".." first when there is a parent, then folders, then files, each in the panel's order.</summary>
    private IReadOnlyList<FileEntry> Read(string folder, PanelOrder order, PanelFilter? filter)
    {
        var rows = Read(folder);
        if (filter is not null)
        {
            // Folders and the parent row stay, so a filtered panel can still be walked.
            rows = [.. rows.Where(row => row.IsFolder || filter.Keep(Path.Combine(folder, row.Name)))];
        }
        return order.Key == SortKey.Name && !order.Descending ? rows : order.Apply(rows);
    }

    /// <summary>Hidden files, folders first, and natural number order: the Settings dialog's panel page. Setting it lists both panels again.</summary>
    public iTerminal.Domain.Model.PanelViewOptions Options
    {
        get => _options;
        set
        {
            if (_options == value)
            {
                return;
            }
            _options = value;
            Navigate(PanelSide.Left, _leftFolder);
            Navigate(PanelSide.Right, _rightFolder);
        }
    }

    /// <summary>The panel's filter, if any.</summary>
    public PanelFilter? FilterOf(PanelSide side) => side == PanelSide.Left ? _leftFilter : _rightFilter;

    /// <summary>Shows in the panel only the files <paramref name="filter"/> keeps (null shows all again); the title names the filter.</summary>
    public void SetFilter(PanelSide side, PanelFilter? filter)
    {
        if (side == PanelSide.Left)
        {
            _leftFilter = filter;
        }
        else
        {
            _rightFilter = filter;
        }
        Navigate(side, FolderOf(side));
        UpdateStatus(filter is null ? "Filter cleared." : $"Showing {filter.Description}.");
    }

    /// <summary>
    /// The rows of a folder: a ".." first when there is a parent, then folders, then files (unless <see cref="Options"/> mixes them), each
    /// by name; hidden entries only when the options show them.
    /// </summary>
    private IReadOnlyList<FileEntry> Read(string folder)
    {
        var rows = new List<FileEntry>();
        if (Directory.GetParent(folder) is not null)
        {
            rows.Add(new FileEntry("..", IsFolder: true, Modified: Directory.GetParent(folder)!.LastWriteTime));
        }
        var options = _options;
        Comparison<string> names = options.NaturalOrder
            ? iTerminal.Domain.Model.PanelSort.NaturalCompare
            : (x, y) => StringComparer.CurrentCultureIgnoreCase.Compare(x, y);
        rows.AddRange(_lister.List(folder, MaxEntries)
            .Where(child => options.ShowHidden || !child.IsHidden)
            .OrderBy(child => options.FoldersFirst && !child.IsFolder ? 1 : 0)
            .ThenBy(child => child.Name, Comparer<string>.Create(names))
            .Select(child => new FileEntry(child.Name, child.IsFolder, child.Size, child.Modified, Attributes: child.Attributes)));
        return rows;
    }

    private void UpdateStatus(string? message = null)
    {
        // The frames count the rows; the line is for what there is to say.
        Status = message ?? string.Empty;
    }

    private void Set(ref string field, string value, [CallerMemberName] string? name = null)
    {
        if (field == value)
        {
            return;
        }
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>A panel's filter: which files it keeps, by full path, and what the title says about it.</summary>
public sealed record PanelFilter(Func<string, bool> Keep, string Description);
