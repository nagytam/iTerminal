using iTerminal.Domain.Model.ContentModels;
using iConsole.Data;
using iConsole.Display;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Tasks;
using System.Diagnostics;

namespace iTerminal.Presentation.Model.ContentModels;

public sealed class ContentModelFileSystem(
    string name,
    TaskManager taskManager,
    ISettingsService settingsService,
    FolderHistoryService folderHistoryService,
    IFileSystemService fileSystemService,
    IFrequentExecutionGuardService frequentExecutionGuardService,
    IMemoryCacheService memoryCacheService,
    Serilog.ILogger logger,
    iTerminal.Application.Services.Cache.IFolderContentsCache? folderContentsCache = null,
    IStopwatchFactory? stopwatchFactory = null
    )
    : ContentModelBase(name, frequentExecutionGuardService), IContentModel, IDisposable, iTerminal.Application.Services.Shell.IShellLaunchSource
{
    /// <summary>Ctrl+O: the user's shell, in the folder this panel shows.</summary>
    public iTerminal.Application.Services.Shell.ShellLaunch? GetShellLaunch(string? configuredShell) =>
        Url is null ? null : iTerminal.Application.Services.Shell.ShellLaunch.Local(Url.Path, configuredShell);

    public override bool IsReadOnly => false;

    public override void ReadUrl()
    {
        var key = Name;
        var url = _settingsService.Get(key) ?? Directory.GetCurrentDirectory();
        SetUrl(url);
    }

    public override string GetHeader(int width)
    {
        var path = Url?.Path ?? string.Empty;
        if (string.IsNullOrEmpty(path) || width <= 0)
        {
            return string.Empty;
        }
        if (path.Length <= width)
        {
            return path;
        }
        // Keep the drive prefix (e.g. "C:\") on the left and the deepest visible
        // folder components on the right with "..." in the middle.
        var dirSep = System.IO.Path.DirectorySeparatorChar;
        var firstSep = path.IndexOf(dirSep);
        var prefixLength = firstSep >= 0 ? firstSep + 1 : 0;   // e.g. "C:\" = 3 chars
        var prefix = path[..prefixLength];
        const int ellipsisLength = 3;
        var maxTailLength = width - prefixLength - ellipsisLength;
        if (maxTailLength <= 0)
        {
            // Not enough room for drive + "..." — fall back to a pure left-trim.
            var available = Math.Max(0, width - ellipsisLength);
            return available == 0 ? "..." : "..." + path[^available..];
        }
        // Ideal cut point (may bisect a folder name).
        var idealTailStart = path.Length - maxTailLength;
        // Try to snap forward to the next separator so the tail begins on a clean
        // folder boundary — but only if the resulting tail still fits within budget.
        var snapForward = path.IndexOf(dirSep, idealTailStart);
        if (snapForward > idealTailStart
            && snapForward < path.Length
            && (path.Length - snapForward) <= maxTailLength)
        {
            return prefix + "..." + path[snapForward..];
        }
        // If no forward snap fits cleanly, use the ideal character-level cut
        // (the last folder component is simply too long; show what fits).
        return prefix + "..." + path[idealTailStart..];
    }

    public override string GetFooter() => EntryCountFooter();

    private FileSystemWatcher? FolderWatcher { get; set; }

    private TaskManager _taskManager { get; set; } = taskManager;
    private FolderHistoryService _folderHistoryService { get; set; } = folderHistoryService;
    private ISettingsService _settingsService { get; set; } = settingsService;
    private readonly object _refreshDebounceLock = new();
    private CancellationTokenSource? _refreshDebounceCancellationTokenSource;
    // Guards against a race where a previous SchedulePrefetch Task.Run adds tasks after
    // the new navigation's cancellation sweep has already run.
    private CancellationTokenSource? _prefetchScheduleCts;
    private static readonly TimeSpan FileWatcherRefreshDelay = TimeSpan.FromMilliseconds(150);
    private readonly iTerminal.Application.Services.Cache.IFolderContentsCache? _folderContentsCache = folderContentsCache;
    private readonly IStopwatchFactory? _stopwatchFactory = stopwatchFactory;

    /// <summary>
    /// The most recently enqueued visible-panel <see cref="FilePanelRefreshTask"/>. When a
    /// <see cref="IStopwatchFactory"/> was injected, its <see cref="FilePanelRefreshTask.PhaseDurations"/>
    /// reports the actual internal cost of the last refresh (cache lookup / enumeration / UI
    /// update), independent of any scheduling delay incurred while the task waited in the
    /// <see cref="TaskManager"/> queue. Tests use this to assert performance budgets without
    /// being sensitive to contention from other tests running in parallel.
    /// </summary>
    public FilePanelRefreshTask? LastRefreshTask { get; private set; }

    /// <summary>
    /// The folder to show when the one asked for is gone (a removed drive, a deleted folder): its nearest parent that
    /// still exists, so the panel stays where the user was. The working directory only when nothing above it does.
    /// </summary>
    private Url NearestExistingFolder(Url url)
    {
        var folder = Path.GetDirectoryName(url.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        while (!string.IsNullOrEmpty(folder))
        {
            var candidate = new Url(folder);
            if (fileSystemService.ExistsFolder(candidate))
            {
                return candidate;
            }

            folder = Path.GetDirectoryName(folder);
        }

        return new Url(Directory.GetCurrentDirectory());
    }

    public override void SetUrl(Url url)
    {
        if (!fileSystemService.ExistsFolder(url))
        {
            url = NearestExistingFolder(url);
        }
        _settingsService.Set(Name, url.FullUrl);
        _folderHistoryService.Add(url);
        // Cancel any in-flight prefetch scheduling for the previous folder before
        // the task sweep below, so stale tasks cannot be added afterwards.
        var oldPrefetchCts = Interlocked.Exchange(ref _prefetchScheduleCts, new CancellationTokenSource());
        oldPrefetchCts?.Cancel();
        oldPrefetchCts?.Dispose();
        foreach (var task in _taskManager.GetTasks<Tasks.FilePanelRefreshTask>(t => t.ContentModelName == Name))
        {
            task?.CancellationTokenSource.Cancel();
        }
        Entries.Clear();
        Filter = null;
        Url = url;
        ResetNavigation();
        if (url.Path != Path.GetPathRoot(url.Path))
        {
            Entries.Add(new FileSystemEntry("..", url.ParentPath));
        }

        #region

        if (FolderWatcher is not null)
        {
            FolderWatcher.Path = url.Path;
        }
        else
        {
            FolderWatcher = new FileSystemWatcher(url.Path)
            {
                NotifyFilter = NotifyFilters.Attributes
                               | NotifyFilters.CreationTime
                               | NotifyFilters.DirectoryName
                               | NotifyFilters.FileName
                               | NotifyFilters.LastWrite
                               | NotifyFilters.Size
            };

            FolderWatcher.Changed += OnChanged;
            FolderWatcher.Created += OnCreated;
            FolderWatcher.Deleted += OnDeleted;
            FolderWatcher.Renamed += OnRenamed;
            FolderWatcher.Error += OnError;
        }
        #endregion

        Refresh();

        FolderWatcher.EnableRaisingEvents = true;
    }

    public void Dispose()
    {
        var prefetchCts = Interlocked.Exchange(ref _prefetchScheduleCts, null);
        prefetchCts?.Cancel();
        prefetchCts?.Dispose();

        lock (_refreshDebounceLock)
        {
            _refreshDebounceCancellationTokenSource?.Cancel();
            _refreshDebounceCancellationTokenSource?.Dispose();
            _refreshDebounceCancellationTokenSource = null;
        }

        foreach (var task in _taskManager.GetTasks<FilePanelRefreshTask>(t => t.ContentModelName == Name))
        {
            task?.CancellationTokenSource.Cancel();
        }

        if (FolderWatcher is not null)
        {
            FolderWatcher.EnableRaisingEvents = false;
            FolderWatcher.Changed -= OnChanged;
            FolderWatcher.Created -= OnCreated;
            FolderWatcher.Deleted -= OnDeleted;
            FolderWatcher.Renamed -= OnRenamed;
            FolderWatcher.Error -= OnError;
            FolderWatcher.Dispose();
            FolderWatcher = null;
        }
    }

    public override void Refresh(bool forceRefresh = false)
    {
        if (forceRefresh)
        {
            // Only this panel's own listings: with both panels on the same folder (Ctrl+Shift+D), a file-watcher refresh of one
            // used to cancel the other's running listing, which then stayed empty because nothing started it again.
            foreach (var task in _taskManager.GetTasks<FilePanelRefreshTask>(t => t.ContentModelName == Name && t.Url.FullUrl == Url.FullUrl))
            {
                task?.CancellationTokenSource.Cancel();
            }
        }
        var hasTask = _taskManager.GetTasks<FilePanelRefreshTask>(t => t.ContentModelName == Name && t.Url.FullUrl == Url.FullUrl && !t.CancellationTokenSource.IsCancellationRequested).Any();
        if (!hasTask)
        {
            logger.Information("Refresh task is started for {Url}", Url.RedactedUrl);
            // Add refresh task for the current folder (updates UI). This is the high-priority,
            // visible work and is enqueued synchronously so navigation reflects immediately.
            var refreshTask = new FilePanelRefreshTask(this, memoryCacheService, logger, _folderContentsCache, _stopwatchFactory);
            LastRefreshTask = refreshTask;
            _taskManager.Add(refreshTask);

            // Schedule the background-only prefetch of neighbouring folders off the calling
            // (input) thread: enumerating child directories can be slow for large folders and
            // must never block key handling. These are lower-priority background cache tasks.
            // Capture the token at scheduling time; if the user navigates away before
            // SchedulePrefetch starts, the token is already cancelled and it returns immediately.
            var prefetchUrl = Url;
            var prefetchToken = _prefetchScheduleCts?.Token ?? CancellationToken.None;
            Task.Run(() => SchedulePrefetch(prefetchUrl, prefetchToken), CancellationToken.None);
        }
        else
        {
            logger.Information("Refresh task is running already for {Url}", Url.RedactedUrl);
        }
    }

    /// <summary>
    /// Enqueues background-only cache tasks for the parent folder and all immediate child folders
    /// so that switching to them later can be instant (served from the memory/DB cache).
    /// Runs off the input thread; best-effort only. Respects <paramref name="cancellationToken"/>
    /// so that navigating away before this method starts (or midway through) stops all work
    /// immediately without leaving stale tasks in the queue.
    /// </summary>
    private void SchedulePrefetch(Url folderUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            if (cancellationToken.IsCancellationRequested) return;

            // One snapshot of what is queued, instead of one per folder: a folder with thousands of
            // children otherwise took the task list's lock thousands of times, and many panels doing
            // that at once starved each other.
            HashSet<string> queued = PendingRefreshUrls();

            // Parent folder
            if (folderUrl.Path != Path.GetPathRoot(folderUrl.Path))
            {
                var parent = folderUrl.ParentUrl;
                if (!cancellationToken.IsCancellationRequested && queued.Add(parent.FullUrl))
                {
                    _taskManager.Add(new FilePanelRefreshTask(parent, Name, memoryCacheService, logger, _folderContentsCache));
                }
            }

            // Child folders: only the first few. Warming a cache for a folder that holds thousands of
            // subfolders queues thousands of listings nobody asked for.
            var dir = new DirectoryInfo(folderUrl.Path);
            int scheduled = 0;
            foreach (var sub in dir.EnumerateDirectories())
            {
                if (cancellationToken.IsCancellationRequested || scheduled >= MaxPrefetchedChildren) break;
                if (sub is null) continue;
                try
                {
                    var childUrl = new Url(sub);
                    if (queued.Add(childUrl.FullUrl))
                    {
                        _taskManager.Add(new FilePanelRefreshTask(childUrl, Name, memoryCacheService, logger, _folderContentsCache));
                        scheduled++;
                    }
                }
                catch
                {
                    // Ignore individual child failures; best-effort caching only
                }
            }
        }
        catch
        {
            // Best-effort only; swallow any errors to avoid affecting UI refresh
        }
    }

    /// <summary>The most child folders one refresh warms the cache for.</summary>
    internal const int MaxPrefetchedChildren = 64;

    private HashSet<string> PendingRefreshUrls() =>
        _taskManager.GetTasks<FilePanelRefreshTask>(t => !t.CancellationTokenSource.IsCancellationRequested)
            .OfType<FilePanelRefreshTask>()
            .Select(t => t.Url.FullUrl)
            .ToHashSet();

    private void OnError(object sender, ErrorEventArgs e)
    {
        if (sender is FileSystemWatcher)
        {
            RequestRefreshFromWatcher();
        }
    }

    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        if (sender is FileSystemWatcher)
        {
            RequestRefreshFromWatcher();
        }
    }

    private void OnDeleted(object sender, FileSystemEventArgs e)
    {
        if (sender is FileSystemWatcher)
        {
            RequestRefreshFromWatcher();
        }
    }

    private void OnCreated(object sender, FileSystemEventArgs e)
    {
        if (sender is FileSystemWatcher)
        {
            RequestRefreshFromWatcher();
        }
    }

    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        if (sender is FileSystemWatcher)
        {
            RequestRefreshFromWatcher();
        }
    }

    private void RequestRefreshFromWatcher()
    {
        CancellationTokenSource cancellationTokenSource;
        lock (_refreshDebounceLock)
        {
            _refreshDebounceCancellationTokenSource?.Cancel();
            _refreshDebounceCancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource = _refreshDebounceCancellationTokenSource;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(FileWatcherRefreshDelay, cancellationTokenSource.Token);

                // In the background nobody sees the listing: it is refreshed once, when focus comes back.
                await iConsole.Services.TerminalFocus.Current.WaitForFocusAsync(cancellationTokenSource.Token);
                if (!cancellationTokenSource.Token.IsCancellationRequested)
                {
                    // Forced: a listing already under way may have read the folder before this change
                    // landed, and a plain refresh is skipped while one is running, losing the change.
                    Refresh(forceRefresh: true);
                }
            }
            catch (TaskCanceledException)
            {
                // Intentionally empty: there is nothing to do for this case.
            }
            finally
            {
                lock (_refreshDebounceLock)
                {
                    if (ReferenceEquals(_refreshDebounceCancellationTokenSource, cancellationTokenSource))
                    {
                        _refreshDebounceCancellationTokenSource = null;
                    }
                }

                cancellationTokenSource.Dispose();
            }
        }, CancellationToken.None);
    }

    public override void Delete(Url url, bool recursive, bool moveToRecycleBin)
    {
        Debug.Assert(!recursive || (url.PathType == PathType.Folder));
        switch (url.PathType)
        {
            case PathType.File:
                {
                    fileSystemService.DeleteFile(url, moveToRecycleBin);
                    break;
                }
            case PathType.Folder:
                {
                    fileSystemService.DeleteFolder(url, recursive, moveToRecycleBin);
                    break;
                }
            default:
                {
                    throw new NotImplementedException();
                }
        }
    }

    public override async Task MoveAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        await fileSystemService.MoveAsync(sourceUrl, targetUrl, overwrite, CancellationToken.None);
    }

    public override async Task CopyAsync(Url sourceUrl, Url targetUrl, bool overwrite)
    {
        await fileSystemService.CopyAsync(sourceUrl, targetUrl, overwrite, CancellationToken.None);
    }

    public override bool ExistsFile(Url url)
    {
        return File.Exists(url.Path);
    }

    public override bool ExistsFolder(Url url)
    {
        return Directory.Exists(url.Path);
    }

    public override async Task<IMemoryFile?> ReadFileAsync(Url url)
    {
        return await fileSystemService.ReadFileAsync(url, CancellationToken.None);
    }

    public override async Task WriteFileAsync(Url url, MemoryStream inputStream)
    {
        await fileSystemService.WriteFileAsync(url, inputStream, CancellationToken.None);
    }

    public override async Task CreateFolderAsync(Url url)
    {
        await fileSystemService.CreateFolderAsync(url, CancellationToken.None);
    }

    public override Task RunTerminalCommandAsync(ITerminalModel terminalModel)
    {
        terminalModel.Command.EnvironmentVariables = iTerminal.Application.Services.Shell.CommandEnvironment.Describe();

        Process process = new();
        process.StartInfo.WorkingDirectory = terminalModel.Command.WorkingDirectoryUrl.Path;
        // ProgramFile.CommandFor already writes the whole command line, interpreter included (for a .ps1,
        // "powershell … -File name.ps1"), so cmd runs it as typed; wrapping it again broke the script.
        if (OperatingSystem.IsWindows())
        {
            #pragma warning disable S4036 // The tool is resolved from PATH on purpose: it is the program the user installed.
            process.StartInfo.FileName = "cmd.exe";
            #pragma warning restore S4036
            process.StartInfo.Arguments = "/C " + terminalModel.Command.Command;
        }
        else if (OperatingSystem.IsLinux()
                 && terminalModel.Command.Command.EndsWith(".ps1",
                     StringComparison.CurrentCultureIgnoreCase))
        {
            #pragma warning disable S4036 // The tool is resolved from PATH on purpose: it is the program the user installed.
            process.StartInfo.FileName = "powershell";
            #pragma warning restore S4036
            process.StartInfo.Arguments = "-f " + terminalModel.Command.Command;
        }
        else if (OperatingSystem.IsLinux()
                 && terminalModel.Command.Command.EndsWith(".sh",
                     StringComparison.InvariantCultureIgnoreCase))
        {
            #pragma warning disable S4036 // The tool is resolved from PATH on purpose: it is the program the user installed.
            process.StartInfo.FileName = "bash";
            #pragma warning restore S4036
            process.StartInfo.Arguments = "-c ./" + terminalModel.Command.Command;
        }
        else if (OperatingSystem.IsLinux())
        {
            process.StartInfo.FileName = terminalModel.Command.Command;
            process.StartInfo.Arguments = string.Empty;
        }

        process.StartInfo.UseShellExecute = false;
        process.StartInfo.RedirectStandardInput = true;
        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.Start();
        if (OperatingSystem.IsWindows())
        {
            terminalModel.Command.StartTime = process.StartTime;
        }

        process.WaitForExit();
        terminalModel.Command.ExitTime = process.ExitTime;
        terminalModel.Command.ExitCode = process.ExitCode;
        terminalModel.Command.Output = process.StandardOutput.ReadToEnd();
        terminalModel.Command.Error = process.StandardError.ReadToEnd();
        terminalModel.Command.Host = Environment.MachineName;
        terminalModel.Command.Username = Environment.UserName;

        return Task.CompletedTask;
    }
}
