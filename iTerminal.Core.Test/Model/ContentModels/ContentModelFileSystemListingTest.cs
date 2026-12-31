using iTerminal.Presentation.Tasks;
using iTerminal.Presentation.Commands;
using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Model.ContentModels;
using iTerminal.Presentation.Model.ContentModels;
using iTerminal.Application.Services;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Commands;
using iTerminal.Core.Model.ContentModels;
using iTerminal.Core.Services;
using iTerminal.Core.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using iTerminal.Core.Test.Helper;

namespace iTerminal.Core.Test.Model.ContentModels;

/// <summary>
/// A folder listing through a real TaskManager and FilePanelRefreshTask on a temporary folder. Run alone, because it polls
/// with hard timeouts.
/// </summary>
[TestClass]
[DoNotParallelize]
public class ContentModelFileSystemListingTest
{
    [TestMethod]
    [Timeout(5000)]
    public void SetUrl_WhenFolderIsNotRoot_AddsParentEntryImmediately()
    {
        var folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folderPath);
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(folderPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);

            model.SetUrl(new Url(folderPath));

            var names = model.Entries.AsSnapshot().Select(e => e.Url.DisplayName).ToList();
            CollectionAssert.Contains(names, "..");
            Assert.AreEqual("..", names[0]);
        }
        finally
        {
            if (Directory.Exists(folderPath))
            {
                Directory.Delete(folderPath, recursive: true);
            }
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task LoadEntries_WhenFolderIsNotRoot_ContainsParentEntry()
    {
        var folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folderPath);
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(folderPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);
            model.SetUrl(new Url(folderPath));

            await WaitForEntriesAsync(model, entries => entries.Count > 0 || !Directory.EnumerateFileSystemEntries(folderPath).Any());

            var refreshTask = new FilePanelRefreshTask(model, memoryCacheService, Mock.Of<Serilog.ILogger>());
            await refreshTask.ExecuteAsync();

            var names = model.Entries.AsSnapshot().Select(e => e.Url.DisplayName).ToList();
            CollectionAssert.Contains(names, "..");
        }
        finally
        {
            if (Directory.Exists(folderPath)) Directory.Delete(folderPath, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task LoadEntries_WhenFolderIsRoot_DoesNotContainParentEntry()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var memoryCacheService = new MemoryCacheService();

        var model = CreateFileSystemModel(root, memoryCacheService);
        model.ViewSize = new iConsole.Data.Size(80, 20);
        model.SetUrl(new Url(root));

        await WaitForEntriesAsync(model, entries => entries.Count > 0);

        var refreshTask = new FilePanelRefreshTask(model, memoryCacheService, Mock.Of<Serilog.ILogger>());
        await refreshTask.ExecuteAsync();

        var names = model.Entries.AsSnapshot().Select(e => e.Url.DisplayName).ToList();
        CollectionAssert.DoesNotContain(names, "..");
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task LoadEntries_WhenFolderIsNotRoot_ParentEntryIsFirst()
    {
        var folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folderPath);
        File.WriteAllText(Path.Combine(folderPath, "aaa.txt"), "content");
        Directory.CreateDirectory(Path.Combine(folderPath, "aaa_folder"));
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(folderPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);
            model.SetUrl(new Url(folderPath));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == "aaa.txt"));

            var refreshTask = new FilePanelRefreshTask(model, memoryCacheService, Mock.Of<Serilog.ILogger>());
            await refreshTask.ExecuteAsync();

            var entries = model.Entries.AsSnapshot();
                    Assert.AreEqual("..", entries[0].Url.DisplayName);
                            }
                            finally
                            {
                                if (Directory.Exists(folderPath)) Directory.Delete(folderPath, recursive: true);
                            }
                        }

    [TestMethod]
    [Timeout(5000)]
    public async Task Refresh_WhenPreviousTaskIsCancelled_StartsNewTask()
    {
        var folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folderPath);
        File.WriteAllText(Path.Combine(folderPath, "file.txt"), "content");
        var memoryCacheService = new MemoryCacheService();
        var taskManager = new TaskManager();

        try
        {
            var model = CreateFileSystemModel(folderPath, memoryCacheService, taskManager);
            model.ViewSize = new iConsole.Data.Size(80, 20);

            // First SetUrl queues a task — immediately cancel it to simulate the startup
            // double-SetUrl sequence (restoring the panel, then reading it).
            model.SetUrl(new Url(folderPath));
            foreach (var task in taskManager.Tasks.AsSnapshot().OfType<FilePanelRefreshTask>().ToList())
            {
                task.CancellationTokenSource.Cancel();
            }

            // Second SetUrl with the same URL must not be blocked by the cancelled task.
            model.SetUrl(new Url(folderPath));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == "file.txt"));

            var names = model.Entries.AsSnapshot().Select(e => e.Url.DisplayName).ToList();
            CollectionAssert.Contains(names, "file.txt");
            CollectionAssert.Contains(names, "..");
        }
        finally
        {
            if (Directory.Exists(folderPath)) Directory.Delete(folderPath, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task Enter_OnSubfolder_NavigatesToChildFolder()
    {
        var parentPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var childPath  = Path.Combine(parentPath, "child");
        Directory.CreateDirectory(childPath);
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(parentPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);
            model.SetUrl(new Url(parentPath));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == "child"));

            var childIndex = model.FilteredEntries
                .Select((entry, i) => (entry, i))
                .Single(x => x.entry.Url.DisplayName == "child")
                .i;
            model.CursorPosition.Y = (uint)childIndex;
            model.Update();

            Url? navigatedUrl = null;
            var contentModelService = new Mock<IContentModelService>(MockBehavior.Loose);
            contentModelService
                .Setup(s => s.SetUrlAsync("TestPanel", It.IsAny<Url>()))
                .Callback<string, Url>((_, url) => navigatedUrl = url)
                .Returns(Task.CompletedTask);

            var command = new NavigateToFolderCommand(model, contentModelService.Object);
            var keyEvent = new KeyEvent('\r', ConsoleKey.Enter, shift: false, alt: false, control: false);
            var handled  = await command.HandleKeyEventAsync(keyEvent);

            Assert.IsTrue(handled, "NavigateToFolderCommand should handle the Enter key.");
            Assert.IsNotNull(navigatedUrl, "Enter on a subfolder should invoke SetUrlAsync.");
            Assert.IsTrue(
                navigatedUrl!.FullUrl.Contains("child"),
                $"Navigated URL should target 'child'; got '{navigatedUrl.FullUrl}'.");
        }
        finally
        {
            if (Directory.Exists(parentPath)) Directory.Delete(parentPath, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task Prefetch_AfterNavigation_WarmsCacheForParentFolder()
    {
        var rootPath  = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var childPath = Path.Combine(rootPath, "child");
        Directory.CreateDirectory(childPath);
        File.WriteAllText(Path.Combine(rootPath, "sibling.txt"), "s");
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(childPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);
            model.SetUrl(new Url(childPath));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == ".."));

            // The prefetch key mirrors what FilePanelRefreshTask builds: "FilePanelRefreshTask" + url.FullUrl.
            var parentUrl = new Url(childPath).ParentUrl;
            var cacheKey  = "FilePanelRefreshTask" + parentUrl.FullUrl;

            await WaitForCacheAsync(memoryCacheService, cacheKey);

            var cached = memoryCacheService.Get(cacheKey) as List<IEntry>;
            Assert.IsNotNull(cached, "Parent folder should be in memory cache after prefetch.");
            Assert.IsTrue(cached!.Any(e => e.Url.DisplayName == "sibling.txt"),
                "Cached parent listing should contain 'sibling.txt'.");
        }
        finally
        {
            if (Directory.Exists(rootPath)) Directory.Delete(rootPath, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task Prefetch_AfterNavigation_WarmsCacheForSubfolders()
    {
        var rootPath   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var subPath    = Path.Combine(rootPath, "sub");
        Directory.CreateDirectory(subPath);
        File.WriteAllText(Path.Combine(subPath, "content.txt"), "x");
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(rootPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);
            model.SetUrl(new Url(rootPath));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == "sub"));

            // SchedulePrefetch uses new Url(DirectoryInfo) which appends DirectorySeparatorChar.
            var subDirUrl = new Url(new DirectoryInfo(subPath));
            var cacheKey  = "FilePanelRefreshTask" + subDirUrl.FullUrl;

            await WaitForCacheAsync(memoryCacheService, cacheKey);

            var cached = memoryCacheService.Get(cacheKey) as List<IEntry>;
            Assert.IsNotNull(cached, "Subfolder should be in memory cache after prefetch.");
            Assert.IsTrue(cached!.Any(e => e.Url.DisplayName == "content.txt"),
                "Cached subfolder listing should contain 'content.txt'.");
        }
        finally
        {
            if (Directory.Exists(rootPath)) Directory.Delete(rootPath, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task RapidNavigation_AlwaysDeliversFinalFolderEntries()
    {
        var root    = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var folderA = Path.Combine(root, "A");
        var folderB = Path.Combine(root, "B");
        var folderC = Path.Combine(root, "C");
        Directory.CreateDirectory(folderA);
        Directory.CreateDirectory(folderB);
        Directory.CreateDirectory(folderC);
        File.WriteAllText(Path.Combine(folderA, "file_a.txt"), "a");
        File.WriteAllText(Path.Combine(folderB, "file_b.txt"), "b");
        File.WriteAllText(Path.Combine(folderC, "file_c.txt"), "c");
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(root, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);

            // Navigate rapidly without waiting: A → B → C.
            // Intermediate tasks are cancelled; only C's task should update the model.
            model.SetUrl(new Url(folderA));
            model.SetUrl(new Url(folderB));
            model.SetUrl(new Url(folderC));

            await WaitForEntriesAsync(model, entries => entries.Any(e => e.Url.DisplayName == "file_c.txt"));

            var names = model.Entries.AsSnapshot().Select(e => e.Url.DisplayName).ToList();
            CollectionAssert.Contains(names, "file_c.txt");
            // Stale entries from cancelled intermediate navigations must not appear.
            CollectionAssert.DoesNotContain(names, "file_a.txt");
            CollectionAssert.DoesNotContain(names, "file_b.txt");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(5000)]
    public void SetUrl_IsNonBlocking_BackgroundTaskEnqueuedNotInlined()
    {
        var folderPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folderPath);
        for (var i = 0; i < 50; i++)
            File.WriteAllText(Path.Combine(folderPath, $"f{i:D3}.txt"), string.Empty);
        var memoryCacheService = new MemoryCacheService();

        try
        {
            var model = CreateFileSystemModel(folderPath, memoryCacheService);
            model.ViewSize = new iConsole.Data.Size(80, 20);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            model.SetUrl(new Url(folderPath));
            sw.Stop();

            Assert.IsTrue(sw.Elapsed < TimeSpan.FromMilliseconds(500),
                $"SetUrl took {sw.Elapsed.TotalMilliseconds:F1}ms — directory listing should run " +
                "in a background task, not block the caller.");
        }
        finally
        {
            if (Directory.Exists(folderPath)) Directory.Delete(folderPath, recursive: true);
        }
    }

    private static async Task WaitForEntriesAsync(ContentModelFileSystem model, Func<IList<iConsole.Interfaces.IEntry>, bool> predicate)
    {
        for (var i = 0; i < 50; i++)
        {
            var entries = model.Entries.AsSnapshot();
            if (predicate(entries))
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Timed out waiting for file panel entries to refresh.");
    }

    private static async Task WaitForCacheAsync(MemoryCacheService memoryCacheService, string key, int timeoutMs = 3000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            if (memoryCacheService.Get(key) is not null) return;
            await Task.Delay(50);
        }
        Assert.Fail($"Cache key '{key}' was not populated within {timeoutMs}ms.");
    }

    private static ContentModelFileSystem CreateFileSystemModel(string folderPath, IMemoryCacheService memoryCacheService, TaskManager? taskManager = null)
    {
        var settingsService = new Mock<ISettingsService>(MockBehavior.Loose);
        settingsService.Setup(s => s.Get(SettingsService.FOLDER_HISTORY)).Returns((string?)null);
        var frequentExecutionGuardService = new Mock<IFrequentExecutionGuardService>();
        frequentExecutionGuardService
            .Setup(g => g.Execute(It.IsAny<Action>()))
            .Callback<Action>(action => action());
        var fileSystemService = new Mock<IFileSystemService>();
        fileSystemService
            .Setup(s => s.ExistsFolder(It.IsAny<Url>()))
            .Returns<Url>(url => Directory.Exists(url.Path));

        return new ContentModelFileSystem(
            name: "TestPanel",
            taskManager: taskManager ?? new TaskManager(),
            settingsService: settingsService.Object,
            folderHistoryService: new FolderHistoryService(settingsService.Object),
            fileSystemService: fileSystemService.Object,
            frequentExecutionGuardService: frequentExecutionGuardService.Object,
            memoryCacheService: memoryCacheService,
            logger: Mock.Of<Serilog.ILogger>());
    }
}
