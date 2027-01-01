using iTerminal.Presentation.Services;
using iConsole.Data;
using System.Text.Json.Nodes;
using iTerminal.Application.DevelopmentStudio.Test.Services.Dap;
using Microsoft.Extensions.DependencyInjection.Extensions;
using iConsole.Test.Core.Automation;
using Microsoft.Extensions.DependencyInjection;
using iTerminal.Application.Services;
using iTerminal.Composition;
using iTerminal.Presentation.Xaml.Screens;
using iTerminal.Presentation.Xaml.Services;

namespace iTerminal.Xaml.Test;

/// <summary>
/// The main screen on the virtual terminal, over a folder this suite creates: the panels list it, the arrow keys move the
/// cursor, Enter opens a folder, Backspace goes up, Tab changes the active panel, and F10 quits.
/// </summary>
[TestClass]
[DoNotParallelize]
public class MainScreenTest
{



    private const int PanelWidth = 40;
    private string _sandbox = string.Empty;
    private string _root = string.Empty;
    private iTerminal.Application.Services.StartupWarningService? _startupWarnings;
    private readonly FakeSystemUpdates _systemUpdates = new();
    private readonly FakeShare _share = new();
    private readonly FakeModels _models = new();
    private readonly FakeSwarm _swarm = new();
    private readonly FakePrinters _printers = new();
    private string _data = string.Empty;
    private ConsoleAppDriver _app = null!;
    // The application's clock: the screen saver starts after its idle time, and a test moves the clock on instead of waiting.
    private readonly IdleClock _idle = new();

    private sealed class FixedStartFolder(string path) : IStartFolder
    {
        public string Path { get; } = path;
    }

    private readonly FakeDatabaseLocation _location = new();
    private readonly FakePseudoTerminals _terminals = new();
    private readonly FakeElevation _elevation = new();
    private readonly FakeUpdates _updates = new();
    private readonly FakeDependencies _dependencies = new();

    public TestContext TestContext { get; set; } = null!;


    [TestInitialize]
    public async Task StartAsync()
    {
        // A short name: the panel title shows the whole path, and a long one would not fit a 40-column panel. The sandbox holds the
        // listed folder, the data folder beside it (the database files would otherwise show in the panels) and the sandbox's own bins.
        // Windows temp folders are long (C:\Users\...\AppData\Local\Temp), and so is macOS's (/var/folders/xx/.../T/): a short root keeps the
        // paths on the screen whole. /tmp is the short root on macOS (a link to /private/tmp, which the paths do not show).
        string parent = ShortTempRoot();
        _sandbox = System.IO.Path.Combine(parent, "ixt" + Guid.NewGuid().ToString("N")[..8]);
        _root = System.IO.Path.Combine(_sandbox, "f");
        _data = System.IO.Path.Combine(_sandbox, "data");
        Directory.CreateDirectory(System.IO.Path.Combine(_root, "docs", "deep"));
        File.WriteAllText(System.IO.Path.Combine(_root, "notes.txt"), "root file");
        // The viewer tests' files: a rich text document, whose text is shown and not its markup, and a source file, whose keywords are
        // coloured. They are listed only for their own tests, so the other tests' rows stay where they are.
        if (TestContext.TestName == nameof(F3_ADocument_ShowsItsText_NotItsBytes))
        {
            File.WriteAllText(System.IO.Path.Combine(_root, "zletter.rtf"), @"{\rtf1\ansi Hello from the RTF letter.}");
        }
        if (TestContext.TestName == nameof(F3_ASolutionFile_OpensTheDevelopmentStudio))
        {
            File.WriteAllText(System.IO.Path.Combine(_root, "zsolution.sln"), "Microsoft Visual Studio Solution File, Format Version 12.00\n");
        }
        if (TestContext.TestName == nameof(F3_ASourceFile_ColoursItsKeywords))
        {
            File.WriteAllText(System.IO.Path.Combine(_root, "zz.cs"), "// the cursor row is not coloured\npublic class Program\n");
        }
        if (TestContext.TestName == nameof(F4_AWorkbook_OpensTheOfficeEditor_AndCtrlSSavesAnEdit))
        {
            WriteWorkbook(System.IO.Path.Combine(_root, "zbook.xlsx"));
        }
        File.WriteAllText(System.IO.Path.Combine(_root, "docs", "inside.txt"), "docs file");
        // The binary the hex edit test types over: it must be listed at start-up, as a file the text editor does not take.
        if (TestContext.TestName == nameof(HexEdit_AByteTypedOver_IsSavedToTheFile))
        {
            File.WriteAllBytes(System.IO.Path.Combine(_root, "edit.bin"), [0x00, 0x11, 0x22, 0x33]);
        }
        // The overwrite question's two-item tests mark two rows that already have a twin in docs, so the listing must hold them at start-up.
        if (TestContext.TestName?.StartsWith("F5_Marked", StringComparison.Ordinal) == true)
        {
            File.WriteAllText(System.IO.Path.Combine(_root, "more.txt"), "more");
            File.WriteAllText(System.IO.Path.Combine(_root, "docs", "more.txt"), "old more");
            File.WriteAllText(System.IO.Path.Combine(_root, "docs", "notes.txt"), "old");
        }

        // The application's own composition, with its data folder in the test's temporary folder and no logger file.
        if (TestContext.TestName == nameof(KeyMap_RemapsACommand_AndTheOldKeyStopsOpeningIt))
        {
            // The user's own key map, written before start-up: the start reads it once.
            Directory.CreateDirectory(_data);
            File.WriteAllText(System.IO.Path.Combine(_data, iTerminal.Application.Services.KeyBindings.KeyMapFile.FileName), """
                {
                  "bindings": {
                    "DateTimeCommand": "Ctrl+Shift+X"
                  }
                }
                """);
        }
        // A folder of sixty files, for the paging test: the listing is read when the folder is entered.
        if (TestContext.TestName is nameof(FilePanel_UpDownAndPages_MoveTheCursorOneRowAndOnePage) or nameof(FilePanel_BriefListing_ArrowsAndPagesMoveTheCursor))
        {
            var bulk = System.IO.Path.Combine(_root, "bulk");
            Directory.CreateDirectory(bulk);
            for (var index = 0; index < 60; index++)
            {
                File.WriteAllText(System.IO.Path.Combine(bulk, $"f{index:00}.txt"), "file");
            }
        }
        _app = await ConsoleAppDriver.StartAsync<MainScreen>(
            configureServices: (services, configuration) =>
            {
                services.AddiTerminal(configuration);
                // The assistant's actions and the file paste on the XAML screen, as the host registers them.
                iTerminal.Presentation.Xaml.Application.XamlUiApplicationBuilderExtension.AddXamlUi(services);
                // As the host: the widgets' services, and the XAML widgets on them.
                iTerminal.Presentation.Widgets.Application.WidgetsApplicationBuilderExtension.AddWidgets(services, configuration);
                iTerminal.Presentation.Widgets.Xaml.Application.WidgetsXamlApplicationBuilderExtension.AddXamlWidgets(services);
                iTerminal.Presentation.Xaml.Application.XamlToolsApplicationBuilderExtension.AddXamlTools(services);
                iTerminal.Presentation.Xaml.Application.XamlDialogsApplicationBuilderExtension.AddXamlDialogs(services);
                iTerminal.Application.DevelopmentStudio.Application.DevelopmentStudioApplicationBuilderExtension.AddDevelopmentStudio(services);
                iTerminal.Application.DevelopmentStudio.Xaml.Application.DevelopmentStudioXamlApplicationBuilderExtension.AddXamlDevelopmentStudio(services);
                // The sandbox: nothing reaches the network, the machine's devices, its clipboard or its bins.
                iTerminal.Test.TerminalApp.AddSandbox(services, _sandbox);
                services.RemoveAll<iConsole.Services.ITimeProvider>();
                services.AddSingleton<iConsole.Services.ITimeProvider>(_idle);
        // No sound leaves the machine the tests run on: with no backend the player has no output.
        services.RemoveAll<iTerminal.Application.Media.Audio.IAudioOutputBackend>();
            services.RemoveAll<iTerminal.Application.Services.Music.IAudioInputDeviceService>();
            services.AddSingleton<iTerminal.Application.Services.Music.IAudioInputDeviceService, FakeMicrophones>();
        // The embedded terminal starts no process: the pseudo terminal is a stand-in.
        services.RemoveAll<iTerminal.Application.Services.Elevation.IElevationService>();
        services.AddSingleton<iTerminal.Application.Services.Elevation.IElevationService>(_elevation);
        services.RemoveAll<iConsole.Pty.IPseudoTerminalService>();
        services.AddSingleton<iConsole.Pty.IPseudoTerminalService>(_terminals);
        // No question goes to a real model: the bar stays hidden until a test says one is there.
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner, FakeProcessRunner>();
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.INuGetPackageService>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.INuGetPackageService, FakeNuGet>();
        services.RemoveAll<iTerminal.Application.Services.Sdk.ISdkManager>();
        services.AddSingleton<iTerminal.Application.Services.Sdk.ISdkManager, FakeSdks>();
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Xaml.Models.IDebugSessionStarter>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Xaml.Models.IDebugSessionStarter, FakeDebugStarter>();
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntime>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntime, FakeCopilot>();
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.IGitWorktreeService>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.IGitWorktreeService, FakeWorktrees>();
        // No test starts a real language server.
        services.RemoveAll<iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.ILanguageServerLauncher>();
        services.AddSingleton<iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.ILanguageServerLauncher>(
            _ => new iTerminal.Application.DevelopmentStudio.Workloads.Testing.FakeLanguageServer { Program = null });
        services.RemoveAll<iTerminal.Application.AI.IAiChatService>();
        services.AddSingleton<iTerminal.Application.AI.IAiChatService, FakeChat>();
                services.RemoveAll<iTerminal.Presentation.Widgets.Services.Travel.ITravelService>();
                services.AddSingleton<iTerminal.Presentation.Widgets.Services.Travel.ITravelService, FakeTravel>();
                // The feeds of the sun-and-moon, quake, Swiss warning and air-quality widgets report nothing: their alarms would read the network.
                services.RemoveAll<iTerminal.Presentation.Widgets.Services.Quakes.IEarthquakeProvider>();
                services.AddSingleton<iTerminal.Presentation.Widgets.Services.Quakes.IEarthquakeProvider, FakeEarthquakes>();
                services.RemoveAll<iTerminal.Presentation.Widgets.Services.Alerts.ISwissWarningProvider>();
                services.AddSingleton<iTerminal.Presentation.Widgets.Services.Alerts.ISwissWarningProvider, FakeSwissWarnings>();
                services.RemoveAll<iTerminal.Presentation.Widgets.Services.AirQuality.IAirQualityProvider>();
                services.AddSingleton<iTerminal.Presentation.Widgets.Services.AirQuality.IAirQualityProvider, FakeAirQuality>();
                // The memory drive mirrors itself to a folder: by default one under the system temp, shared with the real application.
                services.AddSingleton<Microsoft.Extensions.Hosting.IHostedService>(provider => new SeedMemoryFolder(
                    provider.GetRequiredService<iTerminal.Application.Services.ISettingsService>(), _sandbox));
                // The XAML pages' own services replace the application's defaults where they differ.
                services.AddSingleton<IStartFolder>(new FixedStartFolder(_root));
                // Deletes are permanent here: the suite works in its own folder and never reaches the user's recycle bin.
                services.AddSingleton<IDeletePolicy, PermanentDeletePolicy>();
                // The user menu's entries run on the real shell: here a fake reads the same menu file and records what would run.
                services.AddSingleton<iTerminal.Application.Services.UserMenu.IUserMenuService>(new FakeUserMenu(System.IO.Path.Combine(_sandbox, "usermenu.txt")));
                services.AddSingleton<iTerminal.Application.Services.SystemInfo.ISystemSampler>(new FakeSampler());
                // The real signature service, over a runner that has no tools: PEM signing runs in-process, and nothing runs gpg.
                services.AddSingleton<iTerminal.Application.Services.Signing.ISignatureService>(new iTerminal.Application.Services.Signing.SignatureService(new NoToolsRunner()));
                // A newer release is "available" and installing it only writes to the log: nothing is downloaded or run.
                services.AddSingleton<iTerminal.Application.Services.Updates.IUpdateService>(_updates);
                // Runtime dependencies in memory: nothing is downloaded, and installing only marks them installed.
                _dependencies.OfferAtStartup = TestContext.TestName == nameof(Dependencies_AreOfferedAtStartup_SpaceUnticks_EnterInstallsTheTickedOnes_SSkips);
                services.AddSingleton<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService>(_dependencies);
                // The disk manager's volumes: a lettered USB stick, and the sandbox folder as a fixed drive.
                services.AddSingleton<iTerminal.Presentation.Xaml.Models.IDiskList>(new FakeDisks(_sandbox));
                // The network manager's interfaces: a wired one that is up and a wireless one that is down.
                services.AddSingleton<iTerminal.Presentation.Xaml.Models.INetworkInterfaceSource>(new FakeInterfaces());
                // One iPhone on USB, and a file system for it that holds nothing: no test reaches usbmuxd.
                services.RemoveAll<iTerminal.Application.Services.IIPhoneDeviceService>();
                services.AddSingleton<iTerminal.Application.Services.IIPhoneDeviceService>(new FakeIPhones());
                services.RemoveAll<iTerminal.Application.Services.IIPhoneFileSystemService>();
                services.AddSingleton(EmptyService<iTerminal.Application.Services.IIPhoneFileSystemService>.Create());
                // SSH connections reach nothing: the drive opens on a file system that holds nothing.
                services.RemoveAll<iTerminal.Application.Services.ISshFileSystemService>();
                services.AddSingleton(EmptyService<iTerminal.Application.Services.ISshFileSystemService>.Create());
                // No test asks or changes the real package manager.
                services.RemoveAll<iTerminal.Application.Services.SoftwareUpdates.ISoftwareUpdateService>();
                services.AddSingleton<iTerminal.Application.Services.SoftwareUpdates.ISoftwareUpdateService>(_systemUpdates);
                // No test joins a swarm.
                services.RemoveAll<iTerminal.Application.Services.Torrents.ITorrentService>();
                services.AddSingleton<iTerminal.Application.Services.Torrents.ITorrentService>(_swarm);
                // No test reaches a model server.
                services.RemoveAll<iTerminal.Application.AI.IAiModelSource>();
                services.AddSingleton<iTerminal.Application.AI.IAiModelSource>(_models);
                // No test opens a port or reaches a printer.
                services.RemoveAll<iTerminal.Application.Services.Sharing.IFileShareService>();
                services.AddSingleton<iTerminal.Application.Services.Sharing.IFileShareService>(_share);
                services.RemoveAll<iTerminal.Application.Services.Printing.IPrintService>();
                services.AddSingleton<iTerminal.Application.Services.Printing.IPrintService>(_printers);
                // The real probes measure this machine and download from the internet.
                services.RemoveAll<iTerminal.Application.Services.Benchmark.IPerformanceBenchmarkService>();
                services.AddSingleton<iTerminal.Application.Services.Benchmark.IPerformanceBenchmarkService>(
                    new iTerminal.Application.Services.Benchmark.PerformanceBenchmarkService([new FakeProbe()]));
                if (TestContext.TestName == nameof(StartupWarnings_AreWrappedOverThePanels_KStopsTheOtherInstance_AndEnterDismisses))
                {
                    // As when another instance holds the database: a warning, and a location in memory whose K stops the other one.
                    var warnings = _startupWarnings = new iTerminal.Application.Services.StartupWarningService();
                    warnings.AddWarning("Another iTerminal is using the database, so this one runs on a copy in memory and nothing it changes is kept after it closes.");
                    services.AddSingleton(warnings);
                    services.AddSingleton<iTerminal.Application.Hosting.IDatabaseLocation>(_location);
                }
            },
            options: new ConsoleAppDriverOptions
            {
                Width = 80,
                Height = 14,
                Configuration = new Dictionary<string, string?>
                {
                    [iTerminal.Composition.iTerminalApplicationBuilderExtension.DataDirectoryKey] = _data,
                },
            });
        // The start-up splash is up until its time is out or a key closes it. The tests that press keys on start close it first,
        // as the other end-to-end tests do; the splash tests watch it open.
        if (TestContext.TestName is not (nameof(TheSplash_IsUpAtStartUp_AndClosesOnItsOwn) or nameof(TheSplash_ClosesAtOnce_OnEsc)))
        {
            await DismissSplashAsync();
        }
    }

    /// <summary>Closes the start-up splash the way a user does: Esc, or the time running out when it is not up yet.</summary>
    private async Task DismissSplashAsync()
    {
        const string Splash = "Welcome to iTerminal";
        await _app.WaitUntilAsync(() => _app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.SplashDialog || !_app.Screen.Contains(Splash),
            "the splash to open, or to be gone");
        if (_app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.SplashDialog)
        {
            await _app.PressAsync("Esc");
        }
        await _app.WaitForTextGoneAsync(Splash);
    }

    /// <summary>The start-up splash is up over the panels with the keyboard, and closes by itself after its display time.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSplash_IsUpAtStartUp_AndClosesOnItsOwn()
    {
        await _app.WaitForTextAsync("Welcome to iTerminal");
        Assert.IsTrue(_app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.SplashDialog, "the splash has the keyboard at start-up");
        await _app.WaitUntilAsync(() => _app.FocusedModal is not iTerminal.Presentation.Xaml.Dialogs.SplashDialog, "the splash closes");
        await _app.WaitForTextGoneAsync("Welcome to iTerminal");
        await _app.WaitForTextAsync("notes.txt");
    }

    /// <summary>Esc closes the start-up splash at once, and the panels are shown again.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSplash_ClosesAtOnce_OnEsc()
    {
        await _app.WaitForTextAsync("Welcome to iTerminal");
        Assert.IsTrue(await _app.PressAsync("Esc"), "Esc is handled by the splash");
        await _app.WaitForTextGoneAsync("Welcome to iTerminal");
        Assert.IsFalse(_app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.SplashDialog);
        await _app.WaitForTextAsync("notes.txt");
    }

    private bool IsScreenSaverUp => _app.FocusedModal is iTerminal.Presentation.Xaml.ScreenSavers.ScreenSaverOverlay;

    /// <summary>The name of the row under the cursor of the active panel: a key that reaches the panel moves it.</summary>
    private string? FocusedRow => _app.Desktop.Screens.OfType<MainScreen>().Single().ActivePanel.CurrentEntry?.Name;

    /// <summary>The rows the active panel holds, the .. row included: a streamed partial listing has fewer than the folder.</summary>
    private int ActivePanelRowCount => _app.Desktop.Screens.OfType<MainScreen>().Single().ActivePanel.ViewModel.Entries.Count;

    private void ConfigureScreenSaver(iTerminal.Presentation.ScreenSavers.ScreenSaverKind kind, int minutes)
    {
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        settings.Set(iTerminal.Domain.Data.Settings.ScreenSaverEffect, kind.ToString());
        settings.Set(iTerminal.Domain.Data.Settings.ScreenSaverIdleMinutes, minutes.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The settings are read twice a second and the idle pass runs between, so a "did not start" is only seen after that much time.
    /// </summary>
    private static Task SettleAsync() => Task.Delay(1200);

    /// <summary>Starts after the chosen idle time, with the chosen kind, and covers the panels while it runs.</summary>
    [Timeout(60_000)]
    [TestMethod]
    [DataRow(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Starfield)]
    [DataRow(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.MatrixRain)]
    [DataRow(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Clock)]
    public async Task ScreenSaver_StartsAfterItsIdleTime_WithTheChosenKind(iTerminal.Presentation.ScreenSavers.ScreenSaverKind kind)
    {
        ConfigureScreenSaver(kind, minutes: 2);
        _idle.Advance(TimeSpan.FromMinutes(1));
        await SettleAsync();
        Assert.IsFalse(IsScreenSaverUp, "one minute idle is short of the two the setting asks for");
        Assert.IsTrue(_app.Screen.Contains("notes.txt"), "the panels are shown while the screen saver waits");

        _idle.Advance(TimeSpan.FromMinutes(1.5));
        await _app.WaitUntilAsync(() => IsScreenSaverUp, "the screen saver starts once the idle time has passed");
        await _app.WaitUntilAsync(snapshot => !snapshot.Contains("notes.txt"), "the screen saver covers the panels");
        await _app.WaitUntilAsync(snapshot => Drawn(kind, snapshot), $"the {kind} screen saver is drawn");
    }

    /// <summary>What each kind draws: the clock its block digits, the rain its green glyphs, the starfield its stars.</summary>
    private static bool Drawn(iTerminal.Presentation.ScreenSavers.ScreenSaverKind kind, ConsoleSnapshot snapshot) => kind switch
    {
        iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Clock => snapshot.Lines.Any(line => line.Contains('█')),
        iTerminal.Presentation.ScreenSavers.ScreenSaverKind.MatrixRain => Enumerable.Range(0, snapshot.Height)
            .Any(y => Enumerable.Range(0, snapshot.Width).Any(x => snapshot.CharAt(x, y) != ' ' && snapshot.ForegroundAt(x, y) is iConsole.Display.Color.Green or iConsole.Display.Color.DarkGreen)),
        _ => snapshot.Lines.Any(line => line.Any(character => character is '*' or '+' or '#' or '.')),
    };

    /// <summary>
    /// A key press through the driver, and the activity it is. The production input job notes every key press; the test job
    /// (<c>VirtualTerminalInputJob</c>) is not given the activity service, so the press is noted here as production notes it.
    /// </summary>
    private async Task<bool> PressKeyAsync(string chord)
    {
        var handled = await _app.PressAsync(chord);
        _app.GetRequiredService<iConsole.Services.IUserActivityService>().NoteActivity();
        return handled;
    }

    /// <summary>A key press wakes the screen, and the key is used up doing so: the panel under the screen saver does not move.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task ScreenSaver_AKeyWakesTheScreen_AndIsNotPassedOnToThePanels()
    {
        ConfigureScreenSaver(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Clock, minutes: 1);
        var before = FocusedRow;
        _idle.Advance(TimeSpan.FromMinutes(1.5));
        await _app.WaitUntilAsync(() => IsScreenSaverUp, "the screen saver is up");

        Assert.IsTrue(await PressKeyAsync("Down"), "the screen saver takes the key");
        await _app.WaitUntilAsync(() => !IsScreenSaverUp, "the key wakes the screen");
        await SettleAsync();
        Assert.IsFalse(IsScreenSaverUp, "a key press does not start it again: the key restarted the idle clock");
        Assert.AreEqual(before, FocusedRow, "the key that woke the screen is not passed on to the panel");

        Assert.IsTrue(await PressKeyAsync("Down"), "a key after waking is handled");
        await _app.WaitUntilAsync(() => FocusedRow != before, "a key after waking reaches the panel");
    }

    /// <summary>Off never starts the screen saver, however long the terminal is left alone; choosing a kind starts it at once.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task ScreenSaver_Off_NeverStarts()
    {
        ConfigureScreenSaver(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Off, minutes: 1);
        _idle.Advance(TimeSpan.FromMinutes(30));
        await SettleAsync();
        Assert.IsFalse(IsScreenSaverUp, "Off keeps the screen saver down");
        Assert.IsTrue(_app.Screen.Contains("notes.txt"), "the panels stay on the screen");

        // The same idle time starts a kind as soon as one is chosen: it was Off that kept the screen saver down.
        ConfigureScreenSaver(iTerminal.Presentation.ScreenSavers.ScreenSaverKind.Clock, minutes: 1);
        await _app.WaitUntilAsync(() => IsScreenSaverUp, "the chosen kind starts after the idle time that has already passed");
    }

    [TestCleanup]
    public async Task StopAsync()
    {
        await _app.DisposeAsync();
        // The lock of the database is held by the warnings service of the start-up: releasing it lets Windows delete the folder.
        _startupWarnings?.Dispose();
        _startupWarnings = null;
        // Windows does not delete a file that is open, and the pooled SQLite connections of the stopped app keep the database open.
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        // A process that is still closing (git, a second instance of the app) can hold a file for a moment after it has stopped.
        for (var attempt = 1; Directory.Exists(_sandbox); attempt++)
        {
            ClearReadOnly(_sandbox);
            try
            {
                Directory.Delete(_sandbox, recursive: true);
            }
            catch (IOException) when (attempt < 50)
            {
                await Task.Delay(100);
            }
        }
    }

    /// <summary>Git writes its objects read-only, and Windows does not delete a read-only file: the attribute is cleared first.</summary>
    private static void ClearReadOnly(string folder)
    {
        foreach (string entry in Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(entry, FileAttributes.Normal);
        }
    }

    /// <summary>
    /// The folder the sandboxes are made in: the drive root's <c>ixt</c> on Windows, <c>/tmp</c> on macOS (a short link to
    /// <c>/private/tmp</c>, whose longer path would be cut off the panels), the temp folder elsewhere.
    /// </summary>
    private static string ShortTempRoot() =>
        OperatingSystem.IsWindows() ? System.IO.Path.Combine(System.IO.Path.GetPathRoot(System.IO.Path.GetTempPath())!, "ixt")
        : OperatingSystem.IsMacOS() && Directory.Exists("/tmp") ? "/tmp"
        : System.IO.Path.GetTempPath();

    /// <summary>
    /// On macOS <c>/tmp</c> is a link to <c>/private/tmp</c>, and the build tools report the resolved path. This drops that prefix, so a
    /// path reported by a tool can be compared with the path the test wrote.
    /// </summary>
    private static string WithoutPrivateLink(string path) =>
        OperatingSystem.IsMacOS() && path.StartsWith("/private/", StringComparison.Ordinal) ? path["/private".Length..] : path;

    /// <summary>Whether this account can create a symbolic link: on Windows that needs Developer Mode or an elevated process.</summary>
    private static bool CanCreateSymbolicLinks()
    {
        string target = System.IO.Path.Combine(ShortTempRoot(), "ixtlink-" + Guid.NewGuid().ToString("N")[..8]);
        string link = target + "-link";
        try
        {
            File.WriteAllText(target, "x");
            File.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            File.Delete(link);
            File.Delete(target);
        }
    }

    /// <summary>
    /// A row of the left panel, numbered as the panel's rows are: row 0 is its frame's top line (the title), row 1 the first entry.
    /// The menu bar is screen row 0, so panel row n is screen row n + 1; the frame's own column is left out.
    /// </summary>
    private static string Left(ConsoleSnapshot screen, int row) => screen.Line(row + 1).Substring(1, PanelWidth - 2);

    /// <summary>Whether a panel shows the row of that name marked: in bold yellow, or dark red under the cursor.</summary>
    private static bool IsMarked(ConsoleSnapshot screen, string name) =>
        screen.FindAll("║" + name + " ").Select(position => screen.Cell((int)position.X + 1, (int)position.Y))
            .Any(cell => cell.IsBold && cell.ForegroundColor is iConsole.Display.Color.Yellow or iConsole.Display.Color.DarkRed);

    private Task<ConsoleSnapshot> WaitForMarkedAsync(string name) =>
        _app.WaitUntilAsync(snapshot => IsMarked(snapshot, name), name + " is marked");

    /// <summary>The last line is the function-key bar: a click presses the key, and Shift shows the Shift keys.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task TheKeyBar_ShowsTheOriginalsKeys_AndAClickPressesOne()
    {
        await _app.ResizeAsync(120, 14);
        var screen = await _app.WaitForTextAsync("[F2-Terminal]");
        var bar = screen.Line(13).TrimEnd();
        Assert.AreEqual("[F1-Help][F2-Terminal][F3-View][F4-Edit][F5-Copy][F6-Rename][F7-Find][F8-Delete][F9-Tasks][F10-Quit][Calendar]", bar);

        await _app.ClickAsync(bar.IndexOf("F7-Find", StringComparison.Ordinal), 13);
        await _app.WaitForTextAsync("Find Files");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Find Files");

        // A terminal tells of Shift only with a key, which the input job records; the virtual terminal has no such job. On Windows the
        // key bar asks the keyboard itself, which a test cannot press, so the Shift layer is checked on the other systems only.
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        iConsole.Interop.RecentKeyModifiers.Record(new iConsole.Data.KeyEvent('\0', ConsoleKey.DownArrow, true, false, false));
        try
        {
            await _app.WaitUntilAsync(snapshot => snapshot.Line(13).Contains("[Shift-F1-", StringComparison.Ordinal), "the Shift keys show");
        }
        finally
        {
            iConsole.Interop.RecentKeyModifiers.Record(new iConsole.Data.KeyEvent('\0', ConsoleKey.DownArrow, false, false, false));
        }
    }

    /// <summary>The Menu key opens the row's menu with the screen's commands and their keys; a choice runs after the menu closes.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task TheContextMenu_OffersTheRowsCommands_AndRunsTheChosenOne()
    {
        await _app.ResizeAsync(80, 40);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await RunCommandAsync("Context menu");
        var menu = await _app.WaitForTextAsync("Checksums");
        foreach (var entry in new[] { "Open", "View", "Copy", "Move", "Delete", "Properties" })
        {
            Assert.IsTrue(menu.Contains(entry), entry);
        }

        await _app.ClickAsync("Checksums");
        await _app.WaitForTextGoneAsync("Secure wipe");
        await _app.WaitForTextAsync("SHA");
    }

    /// <summary>Esc closes the menu, and the keyboard goes back to the panel: the Menu key opens it again.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task ContextMenu_EscCloses_AndTheMenuKeyOpensItAgain()
    {
        await _app.ResizeAsync(80, 40);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.PressAsync("Menu");
        await _app.WaitForTextAsync("Checksums");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Checksums");

        await _app.PressAsync("Menu");
        await _app.WaitForTextAsync("Checksums");
    }

    /// <summary>Down moves the highlight to the next entry and Enter runs it: View opens the file's text.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task ContextMenu_EnterRunsTheHighlightedEntry()
    {
        await _app.ResizeAsync(80, 40);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.PressAsync("Menu");
        await _app.WaitForTextAsync("Checksums");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("root file");
        await _app.WaitForTextGoneAsync("Checksums");
    }

    /// <summary>A click on an entry runs it, and a click outside the menu closes it without reaching the panel under it.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task ContextMenu_AClickRunsTheEntry_AndAClickOutsideCloses()
    {
        await _app.ResizeAsync(80, 40);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.PressAsync("Menu");
        await _app.WaitForTextAsync("Checksums");
        await _app.ClickAsync(1, 38);
        await _app.WaitForTextGoneAsync("Checksums");

        await _app.PressAsync("Menu");
        await _app.WaitForTextAsync("Checksums");
        await _app.ClickAsync("View");
        await _app.WaitForTextAsync("root file");
    }

    /// <summary>Ctrl+Shift+F opens the bottom bar's menu; Down and Enter switch to the command line, and the menu closes.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task BottomBarMenu_EnterSwitchesTheBar_AndTheMenuCloses()
    {
        await _app.ResizeAsync(100, 40);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F");
        await _app.WaitForTextAsync("Full-screen command log");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Full-screen command log");
    }

    /// <summary>Alt+Shift+F11: the names in columns, read across; Right moves to the next one and Enter opens it.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task AltShiftF11_ShowsTheBriefListing_InColumns()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Alt+Shift+F11");
        await _app.WaitUntilAsync(snapshot => Left(snapshot, 1).StartsWith("..", StringComparison.Ordinal) && Left(snapshot, 1).Contains("│docs", StringComparison.Ordinal),
            "two names share a row");

        await _app.PressSequenceAsync("Right", "Enter");
        await _app.WaitForTextAsync("inside.txt");

        await _app.PressAsync("Alt+Shift+F11");
        await _app.WaitForTextAsync("│Folder│");
    }

    /// <summary>Ctrl+Shift+O shows the command log over the panels, where a command runs and its output stays; Ctrl+B puts it under them.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftO_ShowsTheCommandLog_AndCtrlB_PutsItUnderThePanels()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+O");
        await _app.WaitForTextAsync("Terminal>");
        await _app.WaitForTextGoneAsync("notes.txt");

        await _app.TypeAsync("echo logged-output");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.Contains("║sandbox: echo logged-output", StringComparison.Ordinal)), "the output");

        await _app.PressAsync("Ctrl+Shift+O");
        await _app.WaitForTextAsync("notes.txt");
        await _app.WaitForTextGoneAsync("Terminal>");

        await _app.PressAsync("Ctrl+B");
        await _app.WaitForTextAsync("Terminal>");
        await _app.WaitForTextAsync("notes.txt");

        // The key bar names the area that has the keyboard, and Alt+P brings back the command run before.
        await _app.WaitForTextAsync("[Terminal]  Enter:run");
        await _app.PressAsync("Alt+P");
        await _app.WaitForTextAsync("Terminal>echo logged-output");
    }

    /// <summary>Every row of the left panel, one after another.</summary>
    private static string LeftPanel(ConsoleSnapshot screen) => string.Join("\n", Enumerable.Range(1, 8).Select(row => Left(screen, row)));

    [Timeout(60_000)]
    [TestMethod]
    public async Task BothPanels_ListTheStartFolder()
    {
        var screen = await _app.WaitForTextAsync("notes.txt");

        Assert.IsTrue(Left(screen, 1).StartsWith(".. ", StringComparison.Ordinal), "A folder with a parent lists .. first.");
        Assert.IsTrue(Left(screen, 2).StartsWith("docs ", StringComparison.Ordinal), "Folders come before files.");
        Assert.IsTrue(Left(screen, 3).Contains("notes.txt", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAFolder_OpensItInTheActivePanel()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("inside.txt");
        // The list and the title are drawn by different controls, so a frame can show one before the other: each is waited for.
        var screen = await _app.WaitUntilAsync(
            snapshot => Left(snapshot, 0).Contains("docs", StringComparison.Ordinal), "the active panel's title is the folder it now shows");
        Assert.IsTrue(Left(screen, 2).StartsWith("deep ", StringComparison.Ordinal), "The folder's own folders come first.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Backspace_GoesBackToTheParent()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");

        await _app.PressAsync("Backspace");

        // notes.txt is on screen already, in the right panel: wait until the left panel has left the folder.
        var screen = await _app.WaitForTextGoneAsync("inside.txt");
        Assert.IsTrue(Left(screen, 2).StartsWith("docs ", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Tab_MakesTheRightPanelActive_AndEnterOpensItsFolder()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");

        var screen = await _app.WaitForTextAsync("inside.txt");
        Assert.IsFalse(Left(screen, 1).Contains("inside.txt", StringComparison.Ordinal), "The left panel keeps its folder.");
        Assert.IsTrue(Left(screen, 2).StartsWith("docs ", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Tab_FromTheAiBar_LeavesItForTheNextPanel()
    {
        var main = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        main.ViewModel.Chat.ModelInfo = "test-model";
        ((FakeChat)_app.GetRequiredService<iTerminal.Application.AI.IAiChatService>()).ServerRuns = true;
        await _app.WaitForTextAsync("AI  [test-model]>");
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        Assert.IsTrue(main.AiBar.IsFocused, "Tab twice from the left panel reaches the AI bar.");

        await _app.PressAsync("Shift+Tab");
        Assert.IsTrue(main.RightPanel.IsFocused, "Shift+Tab from the AI bar goes to the previous panel, the right one.");

        await _app.PressAsync("Tab");
        Assert.IsTrue(main.AiBar.IsFocused, "Tab from the right panel reaches the AI bar again.");

        await _app.PressAsync("Tab");
        Assert.IsTrue(main.LeftPanel.IsFocused, "Tab from the AI bar goes to the next panel, the left one.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Esc_InTheAiBar_ClearsTheQuestion_ThenLeavesTheBarForThePanel()
    {
        var main = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        main.ViewModel.Chat.ModelInfo = "test-model";
        ((FakeChat)_app.GetRequiredService<iTerminal.Application.AI.IAiChatService>()).ServerRuns = true;
        await _app.WaitForTextAsync("AI  [test-model]>");
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("z");
        await _app.WaitUntilAsync(_ => main.ViewModel.AiInput == "z", "the question is typed");

        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(_ => main.ViewModel.AiInput.Length == 0, "Esc clears the question");
        Assert.IsTrue(main.AiBar.IsFocused, "Esc with a question typed only clears it; the bar keeps the focus.");

        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(_ => main.RightPanel.IsFocused, "Esc with nothing to clear leaves the bar");
        Assert.IsFalse(main.AiBar.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Tab_FromAnUnavailableAiBar_LeavesItForTheNextPanel()
    {
        var main = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        Assert.IsTrue(main.AiBar.IsFocused, "Tab twice from the left panel reaches the AI bar.");
        await _app.PressAsync("Tab");
        Assert.IsTrue(main.LeftPanel.IsFocused, "Tab from the unavailable AI bar goes to the left panel.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheKeyLine_IsOnTheLastRow()
    {
        var screen = await _app.WaitForTextAsync("[F10-Quit]");

        Assert.AreEqual(13, screen.RowOf("[F10-Quit]"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F10_QuitsTheApplication()
    {
        await _app.WaitForTextAsync("notes.txt");

        Assert.IsTrue(await _app.PressAsync("F10"));

        await _app.WaitForExitAsync();
    }

    /// <summary>Opens docs in the right panel, so the left panel (still on the root) can copy, move or delete the root's files.</summary>
    private async Task OpenDocsOnTheRightAsync()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        // Tab from the right panel goes to the AI bar; Shift+Tab goes back to the left one.
        await _app.PressAsync("Shift+Tab");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_CopiesTheRowToTheOtherPanel()
    {
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "docs", "notes.txt")), "Nothing is copied before Enter.");
        await _app.PressAsync("Enter");

        var screen = await _app.WaitForTextAsync("Copied notes.txt.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "notes.txt")), "The copy is on disk, in the other panel's folder.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "notes.txt")), "The original stays.");
        Assert.IsTrue(Left(screen, 3).Contains("notes.txt", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F6_MovesTheRowToTheOtherPanel()
    {
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Shift+F6");
        await _app.WaitForTextAsync("Move file");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Moved notes.txt.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "notes.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "notes.txt")), "The original is gone.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7_AsksForAName_AndCreatesTheFolder()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Shift+F7");
        await _app.WaitForTextAsync("Create folder");
        await _app.TypeAsync("newdir");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Created newdir.");
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "newdir")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F8_AsksFirst_AndDeletesOnYes()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("Delete file");
        await _app.WaitForTextAsync("not available here, deleted for good");
        // No bin here: the button says the delete is for good, and the warning says it cannot be undone.
        await _app.WaitForTextAsync("Delete for good");
        await _app.WaitForTextAsync("This cannot be undone.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "notes.txt")), "Nothing is deleted before the answer.");

        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Deleted notes.txt.");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "notes.txt")));
    }

    /// <summary>
    /// Every width from 80 to 200: the menu titles stay whole, the clock stays at the end of the menu row, and a column is kept clear
    /// between the titles and the status text, so the indicators never run into the menu or the clock.
    /// </summary>
    [Timeout(900_000)]
    [TestMethod]
    public async Task MenuBar_StatusAndClock_DoNotOverlap_From80To200Columns()
    {
        const string Menus = "File Edit Navigate Tools Development Help";
        var clock = new System.Text.RegularExpressions.Regex(@"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} *$");
        foreach (var width in Enumerable.Range(80, 121))
        {
            await _app.ResizeAsync(width, 14);
            var screen = await _app.WaitUntilAsync(snapshot => clock.IsMatch(snapshot.Line(0)), $"the clock on the menu row at {width} columns");
            var row = screen.Line(0);
            Assert.IsTrue(row.StartsWith(Menus, StringComparison.Ordinal), $"{width} columns: the menu titles are whole: '{row}'");
            Assert.AreEqual(' ', row[Menus.Length], $"{width} columns: a column is kept clear after the menu titles: '{row}'");
            var clockStart = clock.Match(row).Index;
            Assert.AreEqual(' ', row[clockStart - 1], $"{width} columns: the status text does not touch the clock: '{row}'");
        }
    }

    /// <summary>Ctrl+T opens the Tools menu from the keyboard, as Ctrl+H opens Help: the menu's hot key letter, with no Alt+letter key.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task MenuBar_CtrlT_OpensTheToolsMenu()
    {
        await _app.ResizeAsync(80, 60);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+T");
        await _app.WaitForTextAsync("Disk Manager");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Disk Manager");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MenuBar_IsTheFirstRow_WithItsMenus()
    {
        var screen = await _app.WaitForTextAsync("notes.txt");

        Assert.IsTrue(screen.Line(0).Contains("File", StringComparison.Ordinal), "The File menu is on the menu row.");
        foreach (var menu in new[] { "File", "Edit", "Navigate", "Tools", "Development", "Help" })
        {
            Assert.IsTrue(screen.Line(0).Contains(menu, StringComparison.Ordinal), $"The {menu} menu is on the menu row.");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F3_ADocument_ShowsItsText_NotItsBytes()
    {
        await _app.WaitForTextAsync("zletter.rtf");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");

        var screen = await _app.WaitForTextAsync("Hello from the RTF letter");
        Assert.IsFalse(screen.Contains(@"\rtf1"), "The RTF markup is not shown.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Hello from the RTF letter");
    }

    [TestMethod]
    public async Task F3_ASolutionFile_OpensTheDevelopmentStudio()
    {
        await _app.WaitForTextAsync("zsolution.sln");
        await MoveCursorToAsync(rightPanel: false, "zsolution.sln");
        await _app.PressAsync("F3");

        // F3 on a solution is the Development studio, opened on that solution, not the text viewer.
        await _app.WaitForTextAsync("Development studio");
        Assert.IsFalse(_app.Screen.Contains("File: zsolution.sln"), "the solution is not shown as a file");
        await _app.PressAsync("Esc");
    }

    [TestMethod]
    public async Task F3_ASourceFile_ColoursItsKeywords()
    {
        await _app.WaitForTextAsync("zz.cs");
        for (var i = 0; i < 4; i++)
        {
            await _app.PressAsync("Down");
        }
        await _app.PressAsync("F3");

        var screen = await _app.WaitForTextAsync("public class Program");
        // The first row is the cursor's, which keeps the cursor colours; the keyword is on the next one.
        var keyword = screen.Find("public")!;
        Assert.AreEqual(iConsole.Services.SyntaxPalette.Default.Keyword, screen.ForegroundAt((int)keyword.X, (int)keyword.Y),
            "The keyword is drawn in the keyword colour of its language.");
        await _app.PressAsync("Esc");
    }

    [TestMethod]
    public async Task F3_ShowsTheFile_AndEscCloses()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");

        var screen = await _app.WaitForTextAsync("root file");
        Assert.IsTrue(screen.Line(1).Contains("notes.txt", StringComparison.Ordinal), "The viewer's first row names the file.");

        await _app.PressAsync("Esc");

        await _app.WaitForTextGoneAsync("root file");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_AWorkbook_OpensTheOfficeEditor_AndCtrlSSavesAnEdit()
    {
        await _app.WaitForTextAsync("zbook.xlsx");
        await _app.PressAsync("End");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("[Total");
        await _app.WaitForTextAsync("Esc close");

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Edit A1");
        await _app.TypeAsync("s");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("[Totals");
        await _app.PressAsync("Ctrl+S");

        await _app.WaitForTextAsync("Saved.");
        using var saved = iTerminal.Application.Formats.Office.OfficeDocuments.Open(
            await File.ReadAllBytesAsync(Path.Combine(_root, "zbook.xlsx")), iTerminal.Application.Formats.Office.OfficeKind.Spreadsheet);
        Assert.AreEqual("Totals", saved.GetText(0, 0, 0));
    }

    /// <summary>A workbook of one sheet whose A1 holds "Total".</summary>
    private static void WriteWorkbook(string path)
    {
        using var document = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(path, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook);
        var workbook = document.AddWorkbookPart();
        var sheet = workbook.AddNewPart<DocumentFormat.OpenXml.Packaging.WorksheetPart>();
        sheet.Worksheet = new DocumentFormat.OpenXml.Spreadsheet.Worksheet(new DocumentFormat.OpenXml.Spreadsheet.SheetData(
            new DocumentFormat.OpenXml.Spreadsheet.Row(new DocumentFormat.OpenXml.Spreadsheet.Cell
            {
                CellReference = "A1",
                DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.String,
                CellValue = new DocumentFormat.OpenXml.Spreadsheet.CellValue("Total"),
            }) { RowIndex = 1U }));
        workbook.Workbook = new DocumentFormat.OpenXml.Spreadsheet.Workbook(new DocumentFormat.OpenXml.Spreadsheet.Sheets(
            new DocumentFormat.OpenXml.Spreadsheet.Sheet { Name = "Data", SheetId = 1U, Id = workbook.GetIdOfPart(sheet) }));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_EditsTheFile_AndCtrlSSavesIt()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");

        await _app.TypeAsync("Edited ");
        await _app.PressAsync("Ctrl+S");

        // The save leaves the status empty; the row shows the text unchanged again.
        await _app.WaitForTextAsync("Unchanged");
        var path = Path.Combine(_root, "notes.txt");
        var text = await File.ReadAllTextAsync(path);
        Assert.AreEqual("Edited root file", text, "The typed text is on disk, the rest of the file is unchanged.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F1_ShowsTheKeys_AndEscCloses()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(80, 60);
        await _app.PressAsync("F1");

        // The commands that run here and now, under the focused panel's name.
        var help = await _app.WaitForTextAsync("Available commands:");
        Assert.IsTrue(help.Contains("Focused control: Left panel"), "The panel is named.");
        Assert.IsFalse(help.Contains("Command`1"), "No command shows its type's name.");
        await _app.PressAsync("Esc");

        await _app.WaitForTextGoneAsync("Available commands:");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_EscWithUnsavedText_AsksFirst()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");
        await _app.TypeAsync("Draft ");

        await _app.PressAsync("Esc");
        await _app.WaitForTextAsync("Discard unsaved changes?");
        await _app.PressAsync("n");
        // The text shows behind the question too, so wait for the question itself to go before the next Esc.
        await _app.WaitForTextGoneAsync("Discard unsaved changes?");
        await _app.WaitForIdleAsync(TimeSpan.FromSeconds(5));
        await _app.WaitForTextAsync("Draft root file");
        Assert.AreEqual("root file", await File.ReadAllTextAsync(Path.Combine(_root, "notes.txt")), "Nothing is written by Esc.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextAsync("Discard unsaved changes?");
        await _app.PressAsync("y");
        await _app.WaitForTextGoneAsync("Draft root file");
        Assert.AreEqual("root file", await File.ReadAllTextAsync(Path.Combine(_root, "notes.txt")), "Discarding leaves the file as it was.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task About_ShowsTheProductAndTheVersion()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ClickAsync("Help");
        await _app.ClickAsync("About");

        var screen = await _app.WaitForTextAsync("iTerminal BETA");
        Assert.IsTrue(screen.Find("Version ") is not null, "The version is on the About box.");
        Assert.IsTrue(screen.Find("Interface") is not null && screen.Find("XAML") is not null, "The About box names the XAML interface.");

        // The About box can take a moment to have the keyboard after it is drawn: a key that comes too early is not taken, so Esc is
        // pressed again while the box stays up.
        for (var attempt = 1; attempt <= 3 && _app.Screen.Contains("iTerminal BETA"); attempt++)
        {
            await _app.PressAsync("Esc");
            await Task.Delay(300);
        }
        await _app.WaitForTextGoneAsync("iTerminal BETA");
    }

    /// <summary>The panels and the dialogs are framed: a double-line border with the title in the top line, and closed at the bottom.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task Frames_AroundThePanelsAndTheDialogs_AreDrawnWhole()
    {
        await _app.WaitForTextAsync("notes.txt");
        var main = await _app.WaitUntilAsync(snapshot => snapshot.Line(12).StartsWith("AI  unavailable", StringComparison.Ordinal) && snapshot.Line(10).StartsWith("╚", StringComparison.Ordinal),
            "the panels take the room the AI bar leaves");
        Assert.IsTrue(main.Line(1).StartsWith("╔", StringComparison.Ordinal), "The left panel's frame starts on the row under the menu.");
        Assert.IsTrue(main.Line(1).Contains(_root, StringComparison.Ordinal), "The panel's title is in its top line.");
        Assert.IsTrue(main.Line(10).StartsWith("╚", StringComparison.Ordinal), "The panel's frame closes above the line about the row under the cursor.");
        Assert.IsTrue(main.Line(12).StartsWith("AI  unavailable: no server", StringComparison.Ordinal), "Without a model the AI bar takes one line.");
        Assert.IsTrue(main.Line(13).StartsWith("[F1-Help]", StringComparison.Ordinal), "The function keys are on the last line.");

        await _app.PressAsync("F1");
        var help = await _app.WaitForTextAsync("Esc: close this help");
        Assert.IsTrue(help.Line(0).StartsWith("╔", StringComparison.Ordinal) && help.Line(0).Contains("Help", StringComparison.Ordinal), "The help dialog's frame carries its title.");
        Assert.IsTrue(help.Line(help.Height - 1).StartsWith("╚", StringComparison.Ordinal), "The help dialog's frame closes at the bottom.");
        Assert.IsTrue(help.Line(1).StartsWith("║", StringComparison.Ordinal) && help.Line(1).EndsWith("║", StringComparison.Ordinal), "The dialog's text is inside its sides.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Esc: close this help");
    }

    /// <summary>
    /// With no assistant the AI bar is greyed out, and typing still reaches the command line: the text shows on its row and Enter runs
    /// it in the panel's folder, without the panel moving up to the parent folder.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task AiBarUnavailable_TypedText_ShowsOnTheCommandLine_AndEnterRunsItWithoutMovingThePanel()
    {
        await _app.WaitForTextAsync("notes.txt");
        var main = await _app.WaitUntilAsync(snapshot => snapshot.Line(12).StartsWith("AI  unavailable", StringComparison.Ordinal),
            "the AI bar reports that the assistant is unavailable");
        Assert.AreEqual(iConsole.Display.Color.DarkGray, main.ForegroundAt(0, 12), "The unavailable AI bar is drawn in grey.");

        await _app.TypeAsync("echo typed-in-bar");
        await _app.WaitForTextAsync(_root + "$ echo typed-in-bar");

        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("$ echo typed-in-bar");
        var after = await _app.WaitForTextAsync("notes.txt");
        Assert.IsTrue(after.Line(1).Contains(_root, StringComparison.Ordinal), "Enter ran the typed text; the panel stays in its folder instead of opening the parent row.");
    }

    /// <summary>F1 opens the help over the panels, Page Down scrolls it, F1 inside it does not stack a second help, and Esc closes it.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task Help_OpensOnF1_ScrollsWithPageDown_AndClosesOnEsc()
    {
        await _app.WaitForTextAsync("notes.txt");
        // The list of the commands needs room to be read as a list: the same screen as the help is compared on.
        await _app.ResizeAsync(140, 40);
        await _app.PressAsync("F1");
        var help = await _app.WaitForModalAsync<iTerminal.Presentation.Xaml.Dialogs.HelpDialog>();
        await _app.WaitForTextAsync("Available commands:");
        Assert.IsTrue(_app.Screen.Line(1).Contains("Esc: close this help", StringComparison.Ordinal), "The first line says how to close the help.");
        Assert.IsTrue(_app.Screen.Contains("Focused control: Left panel"), "The panel that had the keyboard is named.");

        await _app.PressAsync("PageDown");
        await _app.WaitUntilAsync(() => !_app.Screen.Line(1).Contains("Esc: close this help", StringComparison.Ordinal),
            "Page Down scrolls the help down a page");

        await _app.PressAsync("F1");
        await Task.Delay(300);
        Assert.AreSame(help, _app.FocusedModal, "F1 inside the help does not open a second help over it");

        await _app.PressAsync("Esc");
        await _app.WaitUntilAsync(() => _app.FocusedModal is not iTerminal.Presentation.Xaml.Dialogs.HelpDialog,
            "Esc closes the help and gives the keyboard back");
        await _app.WaitForTextGoneAsync("Esc: close this help");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FailedCopy_ShowsTheReason_InAMessageDialog()
    {
        await OpenDocsOnTheRightAsync();
        // The right panel's folder is deleted behind the screen: the copy out of it must fail, and say so.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");
        // The source folder is deleted after the dialog opened, so the copy itself fails.
        Directory.Delete(Path.Combine(_root, "docs"), recursive: true);
        await _app.PressAsync("Enter");

        var screen = await _app.WaitForTextAsync("Esc to close");
        Assert.IsTrue(screen.Line(0).StartsWith("╔", StringComparison.Ordinal) && screen.Line(0).Contains("Copy", StringComparison.Ordinal), "The failure is shown under the operation's name.");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("docs", StringComparison.Ordinal)), "The reason names the missing folder.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Esc to close");
    }

    /// <summary>A file operation that fails as a drive's client does: with an exception that is no I/O error.</summary>
    private sealed class FailingCommand(MainScreen screen) : iTerminal.Presentation.Xaml.Commands.FileCommand(screen)
    {
        public override string Title => "Copy";

        public override string Description => Title;

        protected override Task OpenAsync()
        {
            Begin(() => throw new InvalidOperationException("The drive refused the file."), Title);
            return Task.CompletedTask;
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailureThatIsNoIOError_IsShown_InAMessageDialog()
    {
        await _app.WaitForTextAsync("notes.txt");
        var main = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();

        await new FailingCommand(main).ExecuteAsync(null);

        await _app.WaitForTextAsync("The drive refused the file.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("The drive refused the file.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyOntoADrive_ThatFailsPartWay_SaysWhy_AndHowFarItCame()
    {
        // Names no other run used, since the memory drive lives as long as the test process.
        var first = $"a{Guid.NewGuid():N}"[..8] + ".txt";
        var second = $"b{Guid.NewGuid():N}"[..8] + ".txt";
        File.WriteAllText(Path.Combine(_root, first), "first");
        File.WriteAllText(Path.Combine(_root, second), "second");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync(second);
        await _app.PressSequenceAsync("Tab", "Down", "Enter", "Backspace", "Shift+Tab");
        await RunCommandAsync("Location");
        await _app.WaitForTextAsync("Go to location");
        await _app.TypeAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("memdrive://");

        await _app.PressAsync("Tab");
        await _app.PressSequenceAsync("Home", "Down", "Down", "Insert", "Insert");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy 2");
        // The second source goes after the dialog opened, so the copy fails when the first file is done.
        File.Delete(Path.Combine(_root, second));
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Esc to close");
        await _app.PressAsync("Esc");
        await _app.WaitForTextAsync("Copied 1 file. Stopped by an error.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Properties_AppliesANewDate_AndRefusesWhatIsNoDate()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Windows shows attributes in place of the mode.");
        }
        var path = System.IO.Path.Combine(_root, "notes.txt");
        await _app.ResizeAsync(100, 30);
        await PressOnNotesAsync();
        await _app.PressAsync("Ctrl+F12");
        await _app.WaitForTextAsync("Properties of notes.txt");

        // From the mode, one Tab is the modification date.
        await _app.PressAsync("Tab");
        await ClearTextBoxAsync();
        await _app.TypeAsync("yesterday");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Error: a date is yyyy-MM-dd");

        await ClearTextBoxAsync();
        await _app.TypeAsync("2020-05-01 10:20:30");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Mode (octal)");
        Assert.AreEqual(new DateTime(2020, 5, 1, 10, 20, 30), File.GetLastWriteTime(path));
    }

    [TestMethod]
    public async Task AltEnter_ShowsTheFileProperties()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+F12");

        var screen = await _app.WaitForTextAsync("9 bytes");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("notes.txt", StringComparison.Ordinal)), "The name is shown.");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("File", StringComparison.Ordinal)), "The kind is shown.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("9 bytes");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlG_InTheEditor_AsksForALine_AndEnterGoesThere()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");

        await _app.PressAsync("Ctrl+G");
        var screen = await _app.WaitForTextAsync("Go to line");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Enter go", StringComparison.Ordinal)), "The dialog says how to go.");

        await _app.TypeAsync("1");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Enter go");
        var editor = await _app.WaitForTextAsync("root file");
        Assert.IsTrue(editor.Lines.Any(line => line.Contains("[F2-Save]", StringComparison.Ordinal)), "The editor is still open under the dialog.");
        await _app.PressAsync("Esc");
    }

    /// <summary>notes.txt with forty lines: line 30 holds the word to find, below the first screen.</summary>
    private void WriteLongNotes() =>
        File.WriteAllLines(System.IO.Path.Combine(_root, "notes.txt"),
            Enumerable.Range(1, 40).Select(n => n == 30 ? "line 30 needle" : n == 35 ? "line 35 needle" : $"line {n}"));

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7_InTheViewer_FindsTheText_AndF3StepsToTheNextHit()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");
        Assert.IsFalse((await _app.WaitForTextAsync("line 1")).Lines.Any(line => line.Contains("needle", StringComparison.Ordinal)), "The hit starts below the first screen.");

        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Search text");
        await _app.TypeAsync("needle");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Search text");
        var screen = await _app.WaitForTextAsync("line 30 needle");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("F7 Search", StringComparison.Ordinal)), "The viewer is open again under the closed dialog.");

        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 35 needle");
        await _app.PressAsync("Esc");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7_WithNoHit_SaysSo_AndKeepsTheDialogOpen()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("root file");

        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Search text");
        await _app.TypeAsync("zzz");
        await _app.PressAsync("Enter");
        var screen = await _app.WaitForTextAsync("Not found");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Search text", StringComparison.Ordinal)), "The dialog stays open.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Search text");
        await _app.WaitForTextAsync("root file");
        await _app.PressAsync("Esc");
    }

    /// <summary>F5 in the viewer: the offset dialog opens over it, and Esc closes it and leaves the viewer as it was.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_InTheViewer_OpensGoToOffset_AndEscCloses()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");

        await _app.PressAsync("F5");
        var screen = await _app.WaitForTextAsync("Go to offset");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Offset", StringComparison.Ordinal) && line.Contains("0x0", StringComparison.Ordinal)),
            "The box opens holding 0x0.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Go to offset");
        await _app.WaitForTextAsync("line 1");
        await _app.PressAsync("Esc");
    }

    /// <summary>223 is the first byte of line 30 ("line 1" to "line 9" take seven bytes each, "line 10" to "line 29" eight).</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_ADecimalOffset_GoesToTheLineItFallsOn()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");

        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Go to offset");
        await _app.TypeAsync("223");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Go to offset");

        var screen = await _app.WaitForTextAsync("line 30 needle");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("F7 Search", StringComparison.Ordinal)), "The viewer is still open under the closed dialog.");
        await _app.PressAsync("Esc");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_AHexOffset_GoesToTheLineItFallsOn()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");

        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Go to offset");
        // The first character typed replaces the 0x0 the box opens with.
        await _app.TypeAsync("0xDF");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Go to offset");

        await _app.WaitForTextAsync("line 30 needle");
        await _app.PressAsync("Esc");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_AnInvalidOffset_SaysSo_AndKeepsTheDialogOpen()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");

        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Go to offset");
        await _app.TypeAsync("12x");
        await _app.PressAsync("Enter");
        var screen = await _app.WaitForTextAsync("Enter an offset");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Go to offset", StringComparison.Ordinal)), "The dialog stays open.");
        Assert.IsFalse(screen.Lines.Any(line => line.Contains("line 30 needle", StringComparison.Ordinal)), "The viewer has not moved.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Go to offset");
        await _app.WaitForTextAsync("line 1");
        await _app.PressAsync("Esc");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7_InTheEditor_ABrokenRegularExpression_SaysWhy()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");

        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Search text");
        await _app.TypeAsync("(");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.PressAsync("Shift+Tab");
        await _app.PressAsync("Enter");
        var screen = await _app.WaitForTextAsync("Invalid pattern");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Search text", StringComparison.Ordinal)), "The dialog stays open to mend the pattern.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Search text");
        await _app.PressAsync("Esc");
    }

    /// <summary>The unsaved text backups of the editor: kept where the store keeps them, under the file's full path.</summary>
    private iConsole.Services.EditorBackupStore BackupStore() => new(System.IO.Path.Combine(_data, "backups"));

    /// <summary>F4 in the editor switches to the hex view of the file's bytes and back to the text.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_InTheEditor_TogglesTheHexView_AndBack()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");

        await _app.PressAsync("F4");
        var hex = await _app.WaitForTextAsync("00000000  72 6F 6F 74 20 66 69 6C");
        Assert.IsTrue(hex.Lines.Any(line => line.Contains("|root file", StringComparison.Ordinal)), "The ASCII column shows the bytes.");
        Assert.IsTrue(hex.Lines.Any(line => line.Contains("[hex]", StringComparison.Ordinal)), "The title says the hex view is shown.");
        Assert.IsTrue(hex.Lines.Any(line => line.Contains("[F2-Save]", StringComparison.Ordinal)), "The editor is still open.");

        await _app.PressAsync("F4");
        // The text is on screen in the hex view's ASCII column too, so the wait is for the hex rows to go.
        var text = await _app.WaitForTextGoneAsync("00000000  72 6F");
        Assert.IsTrue(text.Lines.Any(line => line.Contains("root file", StringComparison.Ordinal)), "The text view is back.");
        Assert.IsTrue(text.Lines.Any(line => line.Contains("[LF]", StringComparison.Ordinal)), "The title shows the line ending again.");
        await _app.PressAsync("Esc");
    }

    /// <summary>F4 in the viewer switches to its hex dump and back, and the file name says it is the hex dump.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F4_InTheViewer_TogglesTheHexDump_AndBack()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("root file");

        await _app.PressAsync("F4");
        var hex = await _app.WaitForTextAsync("00000000  72 6F 6F 74 20 66 69 6C");
        Assert.IsTrue(hex.Lines.Any(line => line.Contains("notes.txt [HEX]", StringComparison.Ordinal)), "The name says the hex dump is shown.");
        Assert.IsTrue(hex.Lines.Any(line => line.Contains("F4 Text", StringComparison.Ordinal)), "The status says how to go back.");

        await _app.PressAsync("F4");
        var text = await _app.WaitForTextGoneAsync("00000000  72 6F");
        Assert.IsTrue(text.Lines.Any(line => line.Contains("root file", StringComparison.Ordinal)), "The text is back.");
        // The status line is drawn on the next idle pass after the switch, so it is waited for rather than read at once.
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.Contains("F7 Search", StringComparison.Ordinal)), "the text status to come back");
        await _app.PressAsync("Esc");
    }

    /// <summary>A file the text editor does not take (a binary) opens in its hex view; typing hex digits changes its bytes, and F2 writes them.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task HexEdit_AByteTypedOver_IsSavedToTheFile()
    {
        var path = System.IO.Path.Combine(_root, "edit.bin");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        var screen = await _app.WaitForTextAsync("00000000  00 11 22 33");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("[hex]", StringComparison.Ordinal)), "A binary opens in the hex view.");

        await _app.TypeAsync("41");
        await _app.WaitForTextAsync("00000000  41 11 22 33");
        await _app.PressAsync("F2");
        await _app.WaitUntilAsync(() => File.ReadAllBytes(path).SequenceEqual(new byte[] { 0x41, 0x11, 0x22, 0x33 }), "the edited byte is saved");
        await _app.WaitUntilAsync(() => BackupStore().Read(System.IO.Path.GetFullPath(path)) is null, "no backup is left of a saved file");
        await _app.PressAsync("Esc");
    }

    /// <summary>Unsaved text is backed up while it is edited, and the backup goes once the file is saved.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task UnsavedText_IsBackedUp_AndTheBackupGoesOnSave()
    {
        var path = System.IO.Path.Combine(_root, "notes.txt");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root file");

        await _app.TypeAsync("zz");
        await _app.WaitForTextAsync("zzroot file");
        await _app.WaitUntilAsync(() => BackupStore().Read(System.IO.Path.GetFullPath(path)) is { } backup && backup.Lines[0] == "zzroot file",
            "the unsaved text is backed up");

        await _app.PressAsync("F2");
        await _app.WaitUntilAsync(() => File.ReadAllText(path) == "zzroot file", "the text is saved");
        await _app.WaitUntilAsync(() => BackupStore().Read(System.IO.Path.GetFullPath(path)) is null, "the backup is removed on save");
        await _app.PressAsync("Esc");
    }

    /// <summary>F4 then F2 on a file that is not UTF-8 writes it in the encoding it had, not in UTF-8.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F2_InTheEditor_KeepsTheFilesEncoding()
    {
        var path = System.IO.Path.Combine(_root, "notes.txt");
        // 0xE9 is a letter in every single-byte ANSI code page and is not valid UTF-8, whatever culture the run has.
        File.WriteAllBytes(path, [0x72, 0x6F, 0x6F, 0x74, 0x20, 0xE9]);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root ");

        await _app.TypeAsync("z");
        await _app.WaitForTextAsync("zroot ");
        await _app.PressAsync("F2");
        await _app.WaitUntilAsync(() => File.ReadAllBytes(path).SequenceEqual(new byte[] { 0x7A, 0x72, 0x6F, 0x6F, 0x74, 0x20, 0xE9 }),
            "the file keeps its single byte encoding");
        await _app.PressAsync("Esc");
    }

    /// <summary>A character the file's encoding cannot hold is not written as something else: the save is refused and the title says why.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F2_InTheEditor_RefusesACharacterTheEncodingCannotHold()
    {
        var path = System.IO.Path.Combine(_root, "notes.txt");
        byte[] original = [0x72, 0x6F, 0x6F, 0x74, 0x20, 0xE9];
        File.WriteAllBytes(path, original);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("root ");

        // No single byte code page holds both this and the letters around it.
        await _app.TypeAsync("\u4E2D");
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Cannot save:");
        CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
        await _app.PressAsync("Esc");
    }

    /// <summary>F5 in the viewer's hex dump goes to the byte typed, not to the row it falls on: 223 is 0xDF, shown in the status.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_InTheViewersHexDump_GoesToTheExactByte()
    {
        WriteLongNotes();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("line 1");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("[HEX]");

        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Go to offset");
        await _app.TypeAsync("223");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Go to offset");

        var screen = await _app.WaitForTextAsync("Offset 0x000000DF");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("000000D0", StringComparison.Ordinal)), "The row of the byte is on screen.");
        await _app.PressAsync("Esc");
    }

    /// <summary>notes.txt with the text given, opened in the F4 editor on a screen tall and wide enough for the replace dialog.</summary>
    private async Task OpenNotesInEditorAsync(string text)
    {
        File.WriteAllText(System.IO.Path.Combine(_root, "notes.txt"), text);
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(120, 30);
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync(text.Split('\n')[0]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlR_InTheEditor_FindsTheNextHit_AndReplacesIt()
    {
        await OpenNotesInEditorAsync("alpha beta alpha\nbeta gamma");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextAsync("Replace text");
        await _app.TypeAsync("beta");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("B");
        await _app.PressAsync("Enter");

        // Replace the next hit from the cursor: the first "beta", and the dialog closes; the second line is left as it is.
        await _app.WaitForTextGoneAsync("Replace text");
        await _app.WaitForTextAsync("alpha B alpha");
        await _app.WaitForTextAsync("beta gamma");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Unchanged");
        Assert.AreEqual("alpha B alpha\nbeta gamma", await File.ReadAllTextAsync(System.IO.Path.Combine(_root, "notes.txt")), "The replaced text is saved.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlR_ReplaceAll_ChangesEveryHit_AndCloses()
    {
        await OpenNotesInEditorAsync("alpha beta alpha\nbeta gamma alpha");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextAsync("Replace text");
        await _app.TypeAsync("alpha");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("omega");

        // From the With box: Match case, Regular expression, Replace, then Replace all, which Space presses.
        for (var step = 0; step < 4; step++)
        {
            await _app.PressAsync("Tab");
        }
        await _app.PressAsync("Spacebar");

        await _app.WaitForTextGoneAsync("Replace text");
        await _app.WaitForTextAsync("omega beta omega");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Unchanged");
        Assert.AreEqual("omega beta omega\nbeta gamma omega", await File.ReadAllTextAsync(System.IO.Path.Combine(_root, "notes.txt")), "Every hit is replaced and saved.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlR_NothingToFind_SaysSo_AndKeepsTheDialogOpen()
    {
        await OpenNotesInEditorAsync("alpha beta");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextAsync("Replace text");
        await _app.TypeAsync("zzz");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("omega");
        await _app.PressAsync("Enter");

        var screen = await _app.WaitForTextAsync("was not found");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Nothing to replace: \"zzz\" was not found.", StringComparison.Ordinal)), "The dialog says what was not found.");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Replace text", StringComparison.Ordinal)), "The dialog stays open.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Replace text");
        await _app.WaitForTextAsync("alpha beta");
        await _app.PressAsync("Esc");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlR_ReplacesTheNextHit_AndRemembersWhatWasAsked()
    {
        await OpenNotesInEditorAsync("alpha alpha alpha");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextAsync("Replace text");
        await _app.TypeAsync("alpha");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("omega");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Replace text");
        await _app.WaitForTextAsync("omega alpha alpha");

        // The editor keeps what was asked: the dialog opens with it, and Enter replaces the next hit with no typing.
        await _app.PressAsync("Ctrl+R");
        var dialog = await _app.WaitForTextAsync("Replace text");
        Assert.IsTrue(dialog.Lines.Any(line => line.Contains("alpha", StringComparison.Ordinal) && line.Contains("omega", StringComparison.Ordinal)),
            "The dialog opens with the find and the replacement asked last.");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Replace text");
        await _app.WaitForTextAsync("omega omega alpha");
        await _app.PressAsync("Esc");
        await _app.WaitForTextAsync("Discard unsaved changes?");
        await _app.PressAsync("y");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_OpensTheCurrencyConverter_WhichConverts_AndF6Swaps()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Office", "Currency Converter");
        // The rates are stale on a first run, so the dialog downloads them: the sandbox answers with 1 EUR = 2 USD.
        await _app.WaitForTextAsync("1.00 EUR  =  2.00 USD");
        var converter = await _app.WaitForTextAsync("Rates of 2026-10-16 downloaded.");
        Assert.IsTrue(converter.Lines.Any(line => line.Contains("Rates of 2026-10-16 downloaded.", StringComparison.Ordinal)), "The status says which rates are in use.");
        Assert.IsTrue(converter.Lines.Any(line => line.Contains("1 USD", StringComparison.Ordinal)), "Each rate tile is headed by its currency.");
        Assert.IsTrue(converter.Lines.Any(line => line.Contains("0.50 EUR", StringComparison.Ordinal)), "The rate is shown both ways.");

        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("1.00 USD  =  0.50 EUR");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("0.50 EUR");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Weather_FindsAPlace_SavesIt_AndShowsItsForecast()
    {
        await OpenToolAsync("Weather");

        // No place is saved on a first run, so the search comes up with the keyboard in the query box.
        await _app.WaitForTextAsync("Found");
        await _app.TypeAsync("Buda");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Budapest, Budapest");
        await _app.WaitForTextAsync("1 found");

        // The place found has the keyboard: Enter saves it, and its forecast is fetched from the sandbox.
        await _app.PressAsync("Enter");
        var screen = await _app.WaitForTextAsync("9.5°C");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Saved Budapest", StringComparison.Ordinal) || line.Contains("Forecast updated", StringComparison.Ordinal)),
            "The status says what happened.");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Next 24 hours", StringComparison.Ordinal)), "The hourly view is the first.");

        await _app.TypeAsync("v");
        await _app.WaitForTextAsync("Next 7 days");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Next 7 days");
    }

    /// <summary>
    /// Opens a tool of Tools > Widgets by typing the first word of its title: the list jumps to the row it starts, as in the app, so a tool
    /// below the fold of a short screen is reached as one at the top is.
    /// </summary>
    private async Task OpenToolAsync(string title)
    {
        await _app.WaitForTextAsync("notes.txt");
        await RunCommandAsync(title);
    }

    /// <summary>Runs a command by name through the command palette, for the ones the menu bar does not list.</summary>
    private async Task RunCommandAsync(string title)
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+F1");
        await _app.WaitForTextAsync("Run: [");
        await _app.TypeAsync(title);
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Run: [");
    }

    /// <summary>
    /// Clicks down a path of the menu bar. The menus are longer than the suite's short screen, so it is made taller while one is open.
    /// </summary>
    private async Task ChooseAsync(params string[] path)
    {
        // A listed panel, whichever folder it shows: not every test is still at the root when it chooses.
        await _app.WaitForTextAsync("║..");
        await _app.ResizeAsync(80, 60);
        foreach (var item in path)
        {
            // Repainted first: a resize or a menu still being drawn would put the click on another row.
            await _app.WaitForIdleAsync(TimeSpan.FromSeconds(5));

            // The entry whose whole label this is: "System" must not take the "System Info" above it.
            var screen = await _app.WaitForTextAsync(item);
            var at = screen.FindAll(item).First(position =>
            {
                if ((int)position.Y == 0)
                {
                    return true;
                }
                var after = screen.Line((int)position.Y)[((int)position.X + item.Length)..];
                return after.Length == 0 || after.StartsWith("  ", StringComparison.Ordinal) || !char.IsLetterOrDigit(after.TrimStart()[..1].FirstOrDefault());
            });
            await _app.ClickAsync((int)at.X, (int)at.Y);
        }
        await _app.ResizeAsync(80, 14);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_YouTube_Searches_ShowsTheDetails_AndF2OpensThePage()
    {
        await OpenToolAsync("YouTube");
        await _app.WaitForTextAsync("Type a search above");
        await _app.TypeAsync("cats");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("1 videos found.");
        await _app.WaitForTextAsync("cats (sandbox)");
        await _app.WaitForTextAsync("Channel: Sandbox channel");
        await _app.WaitForTextAsync("Duration: 3:00");

        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Opened https://www.youtube.com/watch?v=sandbox0001");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Sandbox channel");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Encyclopedia_Searches_ReadsTheIntroduction_AndEnterReadsTheWhole()
    {
        await OpenToolAsync("Encyclopedia");
        await _app.WaitForTextAsync("Type a term above");
        await _app.TypeAsync("Danube");
        await _app.PressAsync("Enter");

        // The first result's introduction comes with the results.
        await _app.WaitForTextAsync("The sandbox introduction to Danube");
        await _app.WaitForTextAsync("History of Danube");
        await _app.WaitForTextAsync("Results (2)");

        // The cursor resting on the second result reads its introduction; Enter there reads the whole article.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("introduction to History of");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("whole sandbox article on History");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("History of Danube");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Translator_Translates_SwapsBack_AndF8AsksBeforeClearing()
    {
        await OpenToolAsync("Translator");
        await _app.WaitForTextAsync("Translation");
        await _app.TypeAsync("Guten Morgen");
        await _app.PressAsync("F5");

        // The sandbox engine tags the text with the target language and says it found German.
        await _app.WaitForTextAsync("[en] Guten Morgen");
        await _app.WaitForTextAsync("German (detected) → English");

        // F6 makes the translation the text, and English the source.
        await _app.PressAsync("F6");
        var screen = await _app.WaitForTextGoneAsync("German (detected)");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("From: [English", StringComparison.Ordinal)), "English is now the source.");

        // F8 over a text asks first; the second press clears.
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("Press F8 again");
        await _app.PressAsync("F8");
        await _app.WaitForTextGoneAsync("[en] Guten Morgen");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Translation");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Timetables_FindsAStop_AndShowsItsDepartures()
    {
        await OpenToolAsync("Timetables");
        await _app.WaitForTextAsync("Sandbox timetable");
        await _app.WaitForTextAsync("downloaded");

        // F7 searches a stop by name; Enter on a stop shows its departures.
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Type a stop name and press Enter.");
        await _app.TypeAsync("central");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("2 stops.");
        await _app.WaitForTextAsync("Central Market");
        await _app.WaitForTextAsync("Stops named \"central\"");

        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("2 departures from Central Station.");
        await _app.WaitForTextAsync("Airport");
        await _app.WaitForTextAsync("Departures from Central Station");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Sandbox timetable");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Stocks_AddsAStock_QuotesIt_AndRemovesItAfterAsking()
    {
        await OpenToolAsync("Stocks");
        // The default watchlist, quoted by the sandbox.
        await _app.WaitForTextAsync("9 on the list");
        await _app.WaitForTextAsync("AAPL Inc.");

        // a, a search, Enter on the first hit: the stock is on the list.
        await _app.TypeAsync("a");
        await _app.WaitForTextAsync("add a stock");
        await _app.TypeAsync("acme");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("2 found");
        await _app.WaitForTextAsync("Acme Holdings plc");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Added ACME.L");
        await _app.WaitForTextAsync("10 on the list");

        // d asks on the footer about the stock under the cursor; y removes it.
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Remove AAPL from the list?");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Removed AAPL");
        await _app.WaitForTextAsync("9 on the list");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Removed AAPL");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_MarketTerminal_LooksUpASecurity_ChartsIt_AndF6StopsWatchingIt()
    {
        // The chart needs a taller screen than the suite's; on a short one it is left out.
        await _app.ResizeAsync(80, 30);
        await OpenToolAsync("Market Terminal");
        await _app.WaitForTextAsync("AAPL 100.00 +1.01%");

        await _app.TypeAsync("aapl");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("AAPL  AAPL Inc.");
        // The sandbox's history climbs from 90 to 119 over thirty days.
        await _app.WaitForTextAsync("90.00 to 119.00");
        await _app.WaitForTextAsync("watched");

        // F8 steps the period; F6 takes the watched security off the watchlist.
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("Chart 5Y");
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("Removed AAPL");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Removed AAPL");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_MarketTerminal_OnAShortScreen_LeavesTheChartOut_AndKeepsTheStatus()
    {
        await OpenToolAsync("Market Terminal");
        await _app.TypeAsync("msft");
        await _app.PressAsync("Enter");
        var screen = await _app.WaitForTextAsync("MSFT  MSFT Inc.");
        await _app.WaitForTextAsync("F8:period");
        Assert.IsFalse(screen.Lines.Any(line => line.Contains("Chart ", StringComparison.Ordinal)), "No chart on 14 rows.");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("Symbol", StringComparison.Ordinal)), "The monitor keeps its heading.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Map_GoesToCoordinates_SavesThePlace_AndRemovesItAfterAsking()
    {
        await OpenToolAsync("Map");
        await _app.WaitForTextAsync("zoom 12/");

        // / searches; coordinates need no network.
        await _app.TypeAsync("/");
        await _app.WaitForTextAsync("Search or coordinates");
        await _app.TypeAsync("47.5, 19.04");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("zoom 14/");

        // m saves the centre; b lists the saved places; Delete asks, y removes.
        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("Saved: ");
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Saved places (1)");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove the saved place");
        await _app.TypeAsync("y");
        await _app.WaitForTextGoneAsync("Saved places (1)");

        // F1 is the help; any key goes back; Esc closes the map.
        await _app.PressAsync("F1");
        await _app.WaitForTextAsync("OpenStreetMap as ASCII art");
        await _app.TypeAsync("x");
        await _app.WaitForTextGoneAsync("OpenStreetMap as ASCII art");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("zoom 14/");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWidgets_Radio_AddsAStation_MarksItAFavourite_FiltersAndDeletesItAfterAsking()
    {
        await OpenToolAsync("Online radio");
        await _app.WaitForTextAsync(" stations");

        // n opens the form; Enter steps through the fields and saves on the last one.
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("New station:");
        await _app.TypeAsync("Sandbox FM");
        await _app.PressAsync("Enter");
        await _app.TypeAsync("Jazz");
        await _app.PressAsync("Enter");
        await _app.TypeAsync("https://sandbox.invalid/stream");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("https://sandbox.invalid/stream");

        // f marks it; v shows the favourites only.
        await _app.TypeAsync("f");
        await _app.WaitForTextAsync("Sandbox FM is a favourite");
        await _app.TypeAsync("v");
        await _app.WaitForTextAsync("Favourites  1 of");

        // d asks first; y deletes it, and the favourites are empty.
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Delete \"Sandbox FM\"? (y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("No favourite stations.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("No favourite stations.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltF5_RefusesPasswordsThatDiffer_AndAsksBeforeReplacingAnArchive()
    {
        var archive = Path.Combine(_root, "old.gz");
        File.WriteAllText(archive, "old");
        await _app.ResizeAsync(80, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.WaitForTextAsync("File: notes.txt");

        // Format, level, password: a password that the confirmation does not repeat is refused.
        await _app.PressAsync("Alt+F5");
        await _app.WaitForTextAsync("Compress notes.txt");
        await _app.PressSequenceAsync("Tab", "Tab", "Tab");
        await _app.TypeAsync("secret");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The passwords do not match.");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Compress notes.txt");

        // GZIP writes over the archive, so it asks; any key but y keeps the old one.
        await _app.PressAsync("Alt+F5");
        await _app.WaitForTextAsync("Compress notes.txt");
        await ClearTextBoxAsync();
        await _app.TypeAsync("old.gz");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Replace old.gz? (y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextGoneAsync("Replace old.gz? (y/n)");
        Assert.AreEqual("old", File.ReadAllText(archive));

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Replace old.gz? (y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Packed 1 into old.gz.");
        Assert.AreNotEqual("old", File.ReadAllText(archive));
    }

    [TestMethod]
    public async Task F5_CopiesToATypedFolder_AndAsksAboutAnExistingItem()
    {
        Directory.CreateDirectory(Path.Combine(_root, "elsewhere"));
        File.WriteAllText(Path.Combine(_root, "elsewhere", "notes.txt"), "old");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");

        // The other panel's folder is offered; typed over, a folder that does not exist is refused in the dialog.
        await ClearTextBoxAsync();
        await _app.TypeAsync("nowhere/notes.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("There is no folder");

        await ClearTextBoxAsync();
        await _app.TypeAsync("elsewhere");
        await _app.PressAsync("Enter");
        // Not ticked: the copy asks about the item already there. Skip keeps it.
        await _app.WaitForTextAsync("File already exists");
        await AnswerConflictAsync("Ctrl+S");
        await _app.WaitForTextAsync("1 already there, skipped.");
        Assert.AreEqual("old", File.ReadAllText(Path.Combine(_root, "elsewhere", "notes.txt")), "Skip keeps the old file.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_ExistingItemWithOverwriteTicked_IsReplacedWithoutAsking()
    {
        Directory.CreateDirectory(Path.Combine(_root, "elsewhere"));
        File.WriteAllText(Path.Combine(_root, "elsewhere", "notes.txt"), "old");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");
        await ClearTextBoxAsync();
        await _app.TypeAsync("elsewhere");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied notes.txt.");
        Assert.AreNotEqual("old", File.ReadAllText(Path.Combine(_root, "elsewhere", "notes.txt")), "The ticked copy replaced the old file.");
    }

    /// <summary>Copies the root's notes.txt to docs, where an old notes.txt already is: the overwrite question comes up.</summary>
    private async Task CopyNotesOntoAnExistingOneAsync()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "notes.txt"), "old");
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("notes.txt is already in the target folder.");
    }

    /// <summary>Marks the root's more.txt and notes.txt, which both have a twin in docs, and copies them: the overwrite question comes up first.</summary>
    private async Task CopyTwoMarkedOntoExistingOnesAsync()
    {
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await _app.WaitForTextAsync("2 marked");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy 2 items");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("is already in the target folder.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_ExistingItem_CtrlO_OverwritesIt()
    {
        await CopyNotesOntoAnExistingOneAsync();

        await _app.PressAsync("Ctrl+O");
        await _app.WaitForTextAsync("Copied notes.txt.");
        await _app.WaitForTextGoneAsync("is already in the target folder.");
        Assert.AreEqual("root file", File.ReadAllText(Path.Combine(_root, "docs", "notes.txt")), "Overwrite replaces the old file.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_ExistingItem_CtrlS_SkipsIt()
    {
        await CopyNotesOntoAnExistingOneAsync();

        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("1 already there, skipped.");
        Assert.AreEqual("old", File.ReadAllText(Path.Combine(_root, "docs", "notes.txt")), "Skip keeps the old file.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_MarkedItems_TickThenCtrlO_OverwritesEveryConflictWithoutAskingAgain()
    {
        await CopyTwoMarkedOntoExistingOnesAsync();

        // The tick applies the answer to the rest of the run: the second conflict is not asked about.
        await _app.PressAsync("Spacebar");
        await _app.PressAsync("Ctrl+O");
        await _app.WaitForTextAsync("Copied 2 items.");
        await _app.WaitForTextGoneAsync("is already in the target folder.");
        Assert.AreEqual("root file", File.ReadAllText(Path.Combine(_root, "docs", "notes.txt")));
        Assert.AreEqual("more", File.ReadAllText(Path.Combine(_root, "docs", "more.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_MarkedItems_CtrlC_CancelsTheWholeCopy()
    {
        await CopyTwoMarkedOntoExistingOnesAsync();

        await _app.PressAsync("Ctrl+C");
        await _app.WaitForTextAsync("Cancelled.");
        await _app.WaitForTextGoneAsync("is already in the target folder.");
        Assert.AreEqual("old", File.ReadAllText(Path.Combine(_root, "docs", "notes.txt")), "Cancel leaves the first item as it was.");
        Assert.AreEqual("old more", File.ReadAllText(Path.Combine(_root, "docs", "more.txt")), "Cancel stops the run before the second item.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7_RefusesAnExistingName_AndEscCreatesNothing()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Shift+F7");
        await _app.WaitForTextAsync("Create folder");
        await _app.TypeAsync("docs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("docs already exists.");

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("docs already exists.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F8_OnAFolder_KeepsItWhenRecursiveIsUnticked_AndEscDeletesNothing()
    {
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Down");
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("Delete folder");

        // Recursive starts ticked for a folder; the recycle bin is not there in the suite, so Tab lands on it.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The folder is not empty.");
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "docs")));

        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("The folder is not empty.");
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "docs")), "Esc deletes nothing.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF6_RenamesTheRow_AndRefusesAnExistingName()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("Name: [notes.txt");

        await ClearTextBoxAsync();
        await _app.TypeAsync("docs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("docs already exists.");

        await ClearTextBoxAsync();
        await _app.TypeAsync("renamed.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Renamed notes.txt to renamed.txt.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "renamed.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "notes.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF6_SelectsTheNameWithoutItsExtension_SoTypingKeepsIt()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("Name: [notes.txt");
        await _app.TypeAsync("memo");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Renamed notes.txt to memo.txt.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "memo.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF11_SortsThePanel_BySize_AndRReverses()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "aa.dat"), new string('x', 1000));
        File.WriteAllText(Path.Combine(_root, "docs", "zz.txt"), "z");
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.WaitUntilAsync(
            snapshot => Left(snapshot, 3).StartsWith("aa.dat", StringComparison.Ordinal) && Left(snapshot, 5).StartsWith("zz.txt", StringComparison.Ordinal),
            "by name: aa.dat, inside.txt, zz.txt after the deep folder");

        // s chooses Size at once: the smallest first; the folder stays above the files.
        await _app.PressAsync("Shift+F11");
        await _app.WaitForTextAsync("[ ] Reversed");
        await _app.TypeAsync("s");
        await _app.WaitForTextAsync("Sorted by size.");
        await _app.WaitUntilAsync(
            snapshot => Left(snapshot, 2).StartsWith("deep ", StringComparison.Ordinal)
                && Left(snapshot, 3).StartsWith("zz.txt", StringComparison.Ordinal) && Left(snapshot, 5).StartsWith("aa.dat", StringComparison.Ordinal),
            "by size: zz.txt, inside.txt, aa.dat");

        // r reverses and keeps the dialog open; Enter applies.
        await _app.PressAsync("Shift+F11");
        await _app.WaitForTextAsync("Size        •");
        await _app.TypeAsync("r");
        await _app.WaitForTextAsync("[x] Reversed");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Sorted by size, descending.");
        await _app.WaitUntilAsync(
            snapshot => Left(snapshot, 3).StartsWith("aa.dat", StringComparison.Ordinal) && Left(snapshot, 5).StartsWith("zz.txt", StringComparison.Ordinal),
            "by size, descending: aa.dat, inside.txt, zz.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Insert_MarksRows_AndF5CopiesEveryMarkedRow()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "more.txt"), "more");
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("inside.txt");

        // The right panel (docs): .., deep/, inside.txt, more.txt. Insert marks deep/ and inside.txt and moves on each time.
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await WaitForMarkedAsync("inside.txt");
        await _app.WaitForTextAsync("2 marked");

        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy 2 items");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 2 items.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "inside.txt")));
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "deep")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "more.txt")), "The unmarked row stays where it is.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NumPlus_MarksByPattern_NumStarInverts_AndF8DeletesTheMarkedRows()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "a.log"), "a");
        File.WriteAllText(Path.Combine(_root, "docs", "b.log"), "b");
        await _app.WaitForTextAsync("║docs ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");

        // A pattern that takes nothing keeps the dialog open and says so.
        await _app.PressAsync("NumPlus");
        await _app.WaitForTextAsync("Mark files");
        await ClearTextBoxAsync();
        await _app.TypeAsync("*.none");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("No file matches *.none.");

        await ClearTextBoxAsync();
        await _app.TypeAsync("*.log");
        await _app.PressAsync("Enter");
        await WaitForMarkedAsync("a.log");
        await _app.WaitForTextAsync("2 marked");

        // Num* inverts: the logs are unmarked, the folder and inside.txt marked; Num* again puts the logs back.
        await _app.PressAsync("NumStar");
        await WaitForMarkedAsync("inside.txt");
        await _app.PressAsync("NumStar");
        await WaitForMarkedAsync("b.log");

        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("Delete 2 items");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Deleted 2 items.");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "docs", "a.log")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "docs", "b.log")));
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "inside.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltF7_FindsFilesByContent_AndEnterOnAResultShowsItInThePanel()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "deep", "needle.md"), "hay\nthe needle is here\nhay");
        File.WriteAllText(Path.Combine(_root, "docs", "deep", "other.md"), "only hay");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Find Files");

        // Find *.md containing "needle", in the panel's folder and its subfolders.
        await ClearTextBoxAsync();
        await _app.TypeAsync("*.md");
        // Past the name's "Regular expression" box.
        await _app.PressSequenceAsync("Tab", "Tab");
        await _app.TypeAsync("needle");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in");
        var screen = await _app.WaitForTextAsync("needle is here");
        Assert.IsFalse(screen.Lines.Any(line => line.Contains("other.md", StringComparison.Ordinal)), "A file without the text is not found.");

        // Enter on the result: the panel shows its folder, with the cursor on it.
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Found 1 in");
        await _app.WaitUntilAsync(
            snapshot => snapshot.Line(1).Contains("deep", StringComparison.Ordinal) && snapshot.Lines.Any(line => line.Contains("needle.md", StringComparison.Ordinal)),
            "the left panel shows docs/deep");
        await _app.WaitForTextAsync("needle.md  ");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsCalculator_TypesAndEvaluates_AndItsButtonsRunInEachMode()
    {
        await OpenToolAsync("Calculator");
        await _app.WaitForTextAsync("< Basic >");

        // Typed: Enter is "=".
        await _app.TypeAsync("12+30");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync(" 42");

        // Scientific: the square root button.
        await _app.PressAsync("Delete");
        await _app.PressAsync("Ctrl+Right");
        await _app.WaitForTextAsync("< Scientific >");
        await _app.TypeAsync("81");
        await _app.ClickAsync("sqrt");
        await _app.WaitForTextAsync(" 9");

        // Programming: 255 shown in hexadecimal, and A-F type as digits there.
        await _app.PressAsync("Delete");
        await _app.PressAsync("Ctrl+Right");
        await _app.WaitForTextAsync("< Programming >");
        await _app.TypeAsync("255");
        await _app.ClickAsync("HEX");
        await _app.WaitForTextAsync("[Hexadecimal]");
        await _app.WaitForTextAsync(" FF");
        await _app.TypeAsync("1f");
        await _app.WaitForTextAsync(" 1F");

        // The base in use is marked on its key.
        await _app.WaitForTextAsync("[HEX]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsUnitConverter_ConvertsAsTheValueAndTheUnitsChange_AndCtrlSSwaps()
    {
        await OpenToolAsync("Unit Converter");
        await _app.WaitForTextAsync("Unit Converter — Length");

        // The value box has the keyboard; the units start at millimetres to centimetres.
        await ClearTextBoxAsync();
        await _app.TypeAsync("2.5");
        await _app.WaitForTextAsync("2.5 mm  =  0.25 cm");

        // Ctrl+S swaps the units, as the hint row says.
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("2.5 cm  =  25 mm");

        // A value that is not a number says so.
        await ClearTextBoxAsync();
        await _app.TypeAsync("abc");
        await _app.WaitForTextAsync("\"abc\" is not a number.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF3_ListsTheLanguagesByTheirOwnNames_AndEnterSwitchesTheInterface()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F3");
        var dialog = await _app.WaitForTextAsync("Deutsch");
        Assert.IsTrue(dialog.Lines.Any(line => line.Contains("English", StringComparison.Ordinal) && line.Contains('•')), "The language in use is marked.");
        Assert.IsTrue(dialog.Lines.Any(line => line.Contains("Français", StringComparison.Ordinal)));

        // Esc leaves the language as it was.
        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Deutsch", StringComparison.Ordinal)), "the dialog closes");

        // Enter on Deutsch switches: the dialog opens again with its German title and the dot on Deutsch.
        await _app.PressAsync("Ctrl+Shift+F3");
        await _app.WaitForTextAsync("Deutsch");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Français", StringComparison.Ordinal)), "the dialog closes");
        await _app.PressAsync("Ctrl+Shift+F3");
        var german = await _app.WaitForTextAsync("Sprache");
        Assert.IsTrue(german.Lines.Any(line => line.Contains("Deutsch", StringComparison.Ordinal) && line.Contains('•')), "German is in use now.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlL_MakesASymbolicLinkBesideTheFile_RefusesAnExistingName_AndMakesAHardLink()
    {
        if (!CanCreateSymbolicLinks())
        {
            Assert.Inconclusive("this account cannot create symbolic links (on Windows: Developer Mode or an elevated process)");
        }
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");

        // Both panels show the same folder, so the link is offered beside the file.
        await _app.PressAsync("Ctrl+L");
        await _app.WaitForTextAsync("notes - link.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Linked notes - link.txt");
        var symbolic = new FileInfo(Path.Combine(_root, "notes - link.txt"));
        Assert.AreEqual(Path.Combine(_root, "notes.txt"), symbolic.LinkTarget, "A symbolic link to the file.");

        // The cursor stays on notes.txt through the re-listing, and the same name again is refused in the dialog.
        await _app.PressAsync("Ctrl+L");
        await _app.WaitForTextAsync("Create link");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("notes - link.txt already exists.");

        // A hard link: a second name for the same file, not a link file.
        await ClearTextBoxAsync();
        await _app.TypeAsync(Path.Combine(_root, "second.txt"));
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("▣ Hard link");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Linked second.txt");
        var hard = new FileInfo(Path.Combine(_root, "second.txt"));
        Assert.IsNull(hard.LinkTarget, "A hard link is not a symbolic one.");
        Assert.AreEqual("root file", File.ReadAllText(hard.FullName));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF4_CreatesAnEmptyFile_AndRefusesAnExistingOrEmptyName()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+F4");
        await _app.WaitForTextAsync("Create file");

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Type a name for the file.");

        await _app.TypeAsync("notes.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("notes.txt already exists.");

        await ClearTextBoxAsync();
        await _app.TypeAsync("todo.md");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Created todo.md.");
        var created = new FileInfo(Path.Combine(_root, "todo.md"));
        Assert.IsTrue(created.Exists);
        Assert.AreEqual(0, created.Length, "The new file is empty.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsTheme_MarksTheThemeInUse_AndEnterAppliesAnother_StayingOpen()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "System", "Theme Manager");
        var dialog = await _app.WaitForTextAsync("Mainframe");
        Assert.IsTrue(dialog.Lines.Any(line => line.Contains("● Default", StringComparison.Ordinal)), "The theme in use is marked.");

        await _app.TypeAsync("Mainframe");
        await _app.PressAsync("Enter");
        var applied = await _app.WaitForTextAsync("Mainframe theme applied.");
        Assert.IsTrue(applied.Lines.Any(line => line.Contains("● Mainframe", StringComparison.Ordinal)), "The marker moves to the theme applied.");
        Assert.IsTrue(applied.Lines.Any(line => line.Contains("  Default", StringComparison.Ordinal)), "The dialog stays open.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsTasks_ListsARunningTask_PausesIt_AndCancelsItAfterAsking()
    {
        await _app.WaitForTextAsync("notes.txt");
        var task = new WaitingTask();
        await _app.GetRequiredService<iConsole.Tasks.TaskManager>().Add(task);

        await ChooseAsync("Tools", "Task Manager");
        await _app.WaitForTextAsync("Waiting for the test");

        await _app.TypeAsync("p");
        await _app.WaitForTextAsync("[paused] Waiting for the test");
        await _app.TypeAsync("p");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("[paused]", StringComparison.Ordinal)), "the task is resumed");

        // Any key but y keeps it; y cancels it, and it leaves the list.
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Cancel \"Waiting for the test\"?");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Task Manager (1)");
        Assert.IsFalse(task.CancellationTokenSource.IsCancellationRequested, "Any other key keeps the task running.");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Cancel \"Waiting for the test\"?");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("No background tasks are running.");
        Assert.IsTrue(task.CancellationTokenSource.IsCancellationRequested);
    }

    /// <summary>A task that runs until it is cancelled.</summary>
    private sealed class WaitingTask : iConsole.Tasks.BackgroundTask
    {
        public WaitingTask() => Name = "Waiting for the test";

        public override async Task ExecuteAsync()
        {
            try
            {
                await Task.Delay(Timeout.Infinite, CancellationTokenSource.Token);
            }
            catch (OperationCanceledException)
            {
                // Cancelled by the test, through the dialog.
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsStopwatch_StartsTakesLapsStopsAndResets()
    {
        await OpenToolAsync("Stopwatch");
        await _app.WaitForTextAsync("Ready");
        await _app.WaitForTextAsync("No laps yet.");

        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("Running");
        await _app.TypeAsync("l");
        await _app.WaitForTextAsync("Laps");
        await _app.WaitForTextAsync("   1  ");

        // R does nothing while it runs: a running time is not lost to a stray key.
        await _app.TypeAsync("r");
        await _app.PressAsync("Spacebar");
        // Stopped (Ready when no time had passed yet); the lap is kept until R.
        var stopped = await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Running", StringComparison.Ordinal)), "the stopwatch stops");
        Assert.IsTrue(stopped.Lines.Any(line => line.Contains("║   1  ", StringComparison.Ordinal)), "The lap is kept.");

        await _app.TypeAsync("r");
        await _app.WaitForTextAsync("Ready");
        await _app.WaitForTextAsync("No laps yet.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsTimers_StartsATypedTimer_PausesIt_AndRemovesItAfterAsking()
    {
        await OpenToolAsync("Timers");
        await _app.WaitForTextAsync("No timers.");

        await _app.TypeAsync("abc");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Count(line => line.Contains("No timers.", StringComparison.Ordinal)) == 1
            && !snapshot.Lines.Any(line => line.Contains("Running", StringComparison.Ordinal)), "a bad entry starts nothing");

        await ClearTextBoxAsync();
        await _app.TypeAsync("5 Tea");
        await _app.PressAsync("Enter");
        // The time left counts down from 05:00 as the test runs, so the rows are matched by state and label.
        await _app.WaitUntilAsync(snapshot => TimerRow(snapshot, "Running"), "the timer runs");

        // Space pauses it: Paused, or Ready when the clock had not moved yet.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.WaitUntilAsync(snapshot => TimerRow(snapshot, "Paused") || TimerRow(snapshot, "Ready"), "the timer is paused");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove \"Tea\"?");
        await _app.TypeAsync("n");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Remove", StringComparison.Ordinal)) && snapshot.Lines.Any(line => line.Contains("Tea", StringComparison.Ordinal)), "n keeps it");
        await _app.PressAsync("Delete");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("No timers.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsAlarms_AddsATypedAlarm_ShowsTheNextOne_SwitchesItOff_AndRemovesItAfterAsking()
    {
        // Two hours after the suite's clock, so the heading's countdown is known.
        var now = _app.GetRequiredService<iConsole.Services.IDateTimeProviderService>().Now;
        var time = now.AddHours(2).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        await OpenToolAsync("Alarms");
        await _app.WaitForTextAsync("No alarm is set");

        await _app.TypeAsync("25:99 Never");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Never", StringComparison.Ordinal) && line.Contains("on ", StringComparison.Ordinal)),
            "an hour that does not exist adds nothing");

        await ClearTextBoxAsync();
        await _app.TypeAsync($"{time} Wake up");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync($"on    {time}  Wake up");
        // The alarm is at the start of its minute, so the countdown reads 2:00:00 only when the clock is on a whole minute, and
        // 1:59:xx otherwise. The time and the hours are what the test checks.
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.Contains($"Next alarm: {time}, in 1:59:", StringComparison.Ordinal)
            || line.Contains($"Next alarm: {time}, in 2:00:00", StringComparison.Ordinal)), "the next alarm to count down two hours");

        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync($"off   {time}  Wake up");
        await _app.WaitForTextAsync("No alarm is set");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove \"Wake up\"?");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("No alarms.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsWorldClock_AddsAZone_ShowsItLarge_SwitchesToTheAnalogFace_AndRemovesItAfterAsking()
    {
        await OpenToolAsync("World clock");
        await _app.WaitForTextAsync("This computer");

        // The list has the keyboard first: Tab gives it to the entry box, which refuses what is not a zone.
        await _app.PressAsync("Shift+Tab");
        await _app.TypeAsync("Mars/Olympus");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("\"Mars/Olympus\" is not a time zone");

        await ClearTextBoxAsync();
        await _app.TypeAsync("Asia/Tokyo");
        await _app.PressAsync("Enter");
        var added = await _app.WaitForTextAsync("UTC+09:00");
        Assert.IsTrue(added.Lines.Any(line => line.Contains("Asia/Tokyo", StringComparison.Ordinal)), "The zone is listed.");

        // Tokyo is under the cursor, so it is the zone shown large; V turns the digits into a dial.
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Count(line => line.Contains("Asia/Tokyo", StringComparison.Ordinal)) == 2, "the zone is shown above the list too");
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("██");
        await _app.TypeAsync("v");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("██", StringComparison.Ordinal)), "the analog face replaces the digits");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove \"Asia/Tokyo\"?");
        await _app.TypeAsync("y");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains("Asia/Tokyo", StringComparison.Ordinal)), "the zone is removed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FileLabels_GivesTheRowAColourAndTags_WhichTheDialogShowsAgain()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await ChooseAsync("Edit", "Colour Labels and Tags");
        await _app.WaitForTextAsync("Colour labels and tags");

        await _app.TypeAsync("work, urgent, work");
        await _app.PressAsync("Shift+Tab");
        await _app.TypeAsync("r");
        await _app.WaitForTextAsync("red");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Labelled notes.txt.");

        var label = _app.GetRequiredService<iTerminal.Application.Services.Labels.IFileLabelService>().Get(Path.Combine(_root, "notes.txt"));
        Assert.AreEqual(iTerminal.Application.Services.Labels.LabelColour.Red, label.Colour);
        CollectionAssert.AreEqual(new[] { "work", "urgent" }, label.Tags.ToArray(), "Repeats are dropped.");

        // Opened again, the dialog shows what the file has.
        await ChooseAsync("Edit", "Colour Labels and Tags");
        await _app.WaitForTextAsync("work, urgent");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FileFilterByLabel_ShowsOnlyTheTaggedFiles_KeepsTheFolders_AndClearsAgain()
    {
        File.WriteAllText(Path.Combine(_root, "other.txt"), "other");
        var labels = _app.GetRequiredService<iTerminal.Application.Services.Labels.IFileLabelService>();
        await labels.WhenLoadedAsync();
        await labels.UpdateAsync([Path.Combine(_root, "notes.txt")], _ => new iTerminal.Application.Services.Labels.FileLabel(iTerminal.Application.Services.Labels.LabelColour.Blue, ["work"]));
        // Into docs and back, so the panel lists the file written after it started.
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("other.txt");

        await ChooseAsync("Edit", "Filter by Label");
        await _app.WaitForTextAsync("Filter by label");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("a, b");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("One tag at a time.");

        await ClearTextBoxAsync();
        await _app.TypeAsync("work");
        await _app.PressAsync("Enter");
        var filtered = await _app.WaitForTextAsync("[label: tag work]");
        Assert.IsTrue(filtered.Lines.Any(line => line.StartsWith("║notes.txt", StringComparison.Ordinal)), "The tagged file stays.");
        Assert.IsTrue(filtered.Lines.Any(line => line.StartsWith("║docs ", StringComparison.Ordinal)), "Folders stay, so the panel can be walked.");
        Assert.IsFalse(filtered.Lines.Any(line => line.StartsWith("║other.txt", StringComparison.Ordinal)), "The untagged file is hidden.");

        // Any colour and no tag show everything again.
        await ChooseAsync("Edit", "Filter by Label");
        await _app.WaitForTextAsync("Folders stay listed,");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Filter cleared.");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.StartsWith("║other.txt", StringComparison.Ordinal)), "every file is listed again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FileMultiRename_PreviewsThePattern_RefusesAPlanWithNothingToDo_AndRenamesTheMarkedRows()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "more.txt"), "more");
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("inside.txt");

        // docs: .., deep/, inside.txt, more.txt. The two files are marked.
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await _app.WaitForTextAsync("2 marked");

        await ChooseAsync("Edit", "Multi-rename");
        await _app.WaitForTextAsync("0 to rename, 2 not renamed");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Nothing to rename");

        // [C]_[N:2] keeps the extension.
        await ClearTextBoxAsync();
        await _app.TypeAsync("[C]_[N:2]");
        await _app.WaitForTextAsync("inside.txt -> inside_01.txt");
        await _app.WaitForTextAsync("more.txt -> more_02.txt");
        await _app.WaitForTextAsync("2 to rename, 0 not renamed");

        // Two rows with one new name are duplicates, and not renamed.
        await ClearTextBoxAsync();
        await _app.TypeAsync("same");
        await _app.WaitForTextAsync("duplicate");

        await ClearTextBoxAsync();
        await _app.TypeAsync("[C]_[N:2]");
        await _app.WaitForTextAsync("2 to rename");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Renamed 2 of 2.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "inside_01.txt")));
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "more_02.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "docs", "inside.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltAndShiftEnter_WriteNamesAndTheFolderOnTheCommandLine()
    {
        File.WriteAllText(Path.Combine(_root, "with blank.txt"), "x");
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("End");
        await _app.PressAsync("Alt+Enter");
        await _app.WaitForTextAsync("$ notes.txt");
        await _app.PressAsync("Esc");
        await _app.PressAsync("Shift+Enter");
        await _app.WaitForTextAsync("$ notes.txt");
        await _app.PressAsync("Esc");
        await _app.PressAsync("Ctrl+Shift+Enter");
        await _app.WaitForTextAsync("$ " + _root.TrimEnd('/'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF1_FindsACommandByName_AndRunsItOnTheFocusedPanel()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+F1");
        await _app.WaitForTextAsync("↑↓:choose");

        await _app.TypeAsync("zzzz");
        await _app.WaitForTextAsync("No command matches.");
        await ClearTextBoxAsync();

        // "create fol" finds Create folder, which runs as F7 would: its dialog opens over the panel.
        await _app.TypeAsync("create fol");
        await _app.WaitForTextAsync("F7");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Create folder");
        await _app.TypeAsync("from-palette");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Created from-palette.");
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, "from-palette")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF10_OffersTheEntriesThatApply_AndRunsOneByItsKey_ForTheFileUnderTheCursor()
    {
        File.WriteAllText(Path.Combine(_sandbox, "usermenu.txt"), "c  Count words\n    wc -w %f\n\n+ f *.tar.gz\nt  Unpack\n    tar -xzf %f\n");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");

        await _app.PressAsync("Shift+F10");
        var menu = await _app.WaitForTextAsync("Count words");
        Assert.IsFalse(menu.Lines.Any(line => line.Contains("Unpack", StringComparison.Ordinal)), "An entry for *.tar.gz is not offered for notes.txt.");

        await _app.TypeAsync("c");
        await _app.WaitForTextAsync("Ran Count words.");
        var fake = (FakeUserMenu)_app.GetRequiredService<iTerminal.Application.Services.UserMenu.IUserMenuService>();
        Assert.AreEqual("Count words", fake.Ran?.Item.Title);
        Assert.AreEqual(Path.Combine(_root, "notes.txt"), fake.Ran?.Context.CurrentFile, "The entry runs for the file under the cursor.");
    }

    /// <summary>The user menu over a file of the test's own, which records the entry run instead of running it on the shell.</summary>
    private sealed class FakeUserMenu(string path) : iTerminal.Application.Services.UserMenu.IUserMenuService
    {
        public (iTerminal.Application.Services.UserMenu.UserMenuItem Item, iTerminal.Application.Services.UserMenu.UserMenuContext Context)? Ran { get; private set; }

        public string FilePath => path;

        public IReadOnlyList<iTerminal.Application.Services.UserMenu.UserMenuItem> GetItems(string? fileName) =>
            File.Exists(path) ? [.. iTerminal.Application.Services.UserMenu.UserMenuParser.Parse(File.ReadAllText(path)).Where(item => item.AppliesTo(fileName))] : [];

        public Task<string?> RunAsync(iTerminal.Application.Services.UserMenu.UserMenuItem item, iTerminal.Application.Services.UserMenu.UserMenuContext context, CancellationToken cancellationToken = default)
        {
            Ran = (item, context);
            return Task.FromResult<string?>(null);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF12_MeasuresTheFolder_LargestFirst_AndWalksInAndOut()
    {
        // docs holds the big file, so it leads; notes.txt is 9 bytes.
        File.WriteAllBytes(Path.Combine(_root, "docs", "deep", "big.bin"), new byte[200_000]);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F12");
        var measured = await _app.WaitForTextAsync(" files, ");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.Contains("docs/", StringComparison.Ordinal) && line.Contains('%')), "the top level is listed");
        measured = await _app.WaitForTextAsync("docs/");
        var rows = measured.Lines.Where(line => line.Contains('%') && (line.Contains("docs/", StringComparison.Ordinal) || line.Contains("notes.txt", StringComparison.Ordinal))).ToList();
        Assert.IsTrue(rows[0].Contains("docs/", StringComparison.Ordinal), "Largest first: " + string.Join(" | ", rows));

        // Into docs, into deep, and back out: the cursor comes back on the folder it left.
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("deep/");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("big.bin");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("notes.txt");

        // S lists by name: folders first, then files.
        await _app.TypeAsync("s");
        await _app.WaitForTextAsync("BY NAME");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FileSynchronize_RefusesNestedFolders_ListsThePlanFirst_ThenCopiesBothWays()
    {
        Directory.CreateDirectory(Path.Combine(_root, "side"));
        File.WriteAllText(Path.Combine(_root, "side", "side.txt"), "side");

        // Left: the root, right: docs, which is inside it: refused.
        await OpenDocsOnTheRightAsync();
        await ChooseAsync("Edit", "Synchronise Folders");
        await _app.WaitForTextAsync("Enter compares the folders");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("cannot be synchronised with one of its own subfolders");
        await _app.PressAsync("Escape");

        // Left: side, listed after a step into docs and back. Side and docs are siblings.
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("║side ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("║side.txt ");

        // Without subfolders, both ways: each side gets the other's file.
        await ChooseAsync("Edit", "Synchronise Folders");
        await _app.WaitForTextAsync("Enter compares the folders");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("□ Compare subfolders");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Enter runs it.");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "docs", "side.txt")), "Nothing is copied by the preview.");

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Synchronised:");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "side.txt")), "The left file is copied to the right.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "side", "inside.txt")), "The right file is copied to the left.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF2_ListsTheDifferences_ThenMarksWhatEachSideHasNew_SoF5CopiesIt()
    {
        Directory.CreateDirectory(Path.Combine(_root, "side"));
        File.WriteAllText(Path.Combine(_root, "side", "side.txt"), "side");
        File.WriteAllText(Path.Combine(_root, "side", "inside.txt"), "docs file");
        File.SetLastWriteTimeUtc(Path.Combine(_root, "side", "inside.txt"), File.GetLastWriteTimeUtc(Path.Combine(_root, "docs", "inside.txt")));

        // Left: side (side.txt, inside.txt the same), right: docs (inside.txt, deep/).
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("║side ");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("║side.txt ");

        // The dialog is at least 19 rows tall.
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Shift+F2");
        await _app.WaitForTextAsync("Enter compares");
        await _app.PressAsync("Enter");
        var listed = await _app.WaitForTextAsync("1 only on the left, 1 folder");
        Assert.IsTrue(listed.Lines.Any(line => line.Contains("only left", StringComparison.Ordinal) && line.Contains("side.txt", StringComparison.Ordinal)));
        Assert.IsTrue(listed.Lines.Any(line => line.Contains("only right", StringComparison.Ordinal) && line.Contains("deep/", StringComparison.Ordinal)));
        Assert.IsFalse(listed.Lines.Any(line => line.Contains(" inside.txt", StringComparison.Ordinal) && line.Contains("only", StringComparison.Ordinal)), "The identical file is not listed.");

        // Comparing marks each side's own rows; Esc leaves the marks.
        await _app.PressAsync("Escape");
        var marked = await WaitForMarkedAsync("side.txt");
        Assert.IsTrue(IsMarked(marked, "deep"), "The right panel marks its own extra.");
        Assert.IsFalse(IsMarked(marked, "inside.txt"));

        // F5 from the left copies exactly the marked file across.
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy file");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied side.txt.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "side.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltF5PacksARow_AndShiftF5UnpacksItIntoAFolderOfItsOwn()
    {
        // The right panel shows docs: the archive is offered there.
        await OpenDocsOnTheRightAsync();
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Alt+F5");
        await _app.WaitForTextAsync("Compress notes.txt");
        await _app.WaitForTextAsync("notes.zip");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Packed 1 into notes.zip.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "notes.zip")));

        // On the right, on the archive: Shift+F5 unpacks it into the left panel's folder, in a folder of its own.
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("notes.zip");
        await _app.PressAsync("End");
        await _app.PressAsync("Shift+F5");
        await _app.WaitForTextAsync("Extract notes.zip");
        await _app.WaitForTextAsync("Into: file://" + Path.Combine(_root, "notes") + Path.DirectorySeparatorChar);
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Unpacked 1 files.");
        Assert.AreEqual("root file", File.ReadAllText(Path.Combine(_root, "notes", "notes.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF12_ShowsTheChecksums_ComparesATypedOne_AndF2WritesTheSha256File()
    {
        // The dialog needs more than 14 rows for what it says under the compare box.
        await _app.ResizeAsync(100, 30);
        var file = Path.Combine(_root, "notes.txt");
        var sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));
        var md5 = Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(File.ReadAllBytes(file)));

        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Shift+F12");
        await _app.WaitForTextAsync(md5);

        await _app.TypeAsync(md5);
        await _app.WaitForTextAsync("✓ Matches the MD5.");
        await ClearTextBoxAsync(md5.Length);
        await _app.TypeAsync(new string('0', 64));
        await _app.WaitForTextAsync("✗ Does NOT match the SHA-256.");

        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Saved notes.txt.sha256.");
        Assert.AreEqual(sha256 + " *notes.txt", File.ReadAllText(file + ".sha256").TrimEnd());
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("notes.txt.sha256 already says so.");

        // Opened again, the written checksum is checked without being asked.
        await _app.PressAsync("Escape");
        await _app.PressAsync("Shift+F12");
        await _app.WaitForTextAsync("✓ matches notes.txt.sha256");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CommandCompareFiles_ShowsTwoMarkedFilesSideBySide_AndIgnoresCase()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "one\ntwo\nthree\nfour\n");
        File.WriteAllText(Path.Combine(_root, "b.txt"), "one\nTWO\nthree\nfour\nfive\n");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("a.txt");

        // Rows: .., docs/, a.txt, b.txt, notes.txt.
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await WaitForMarkedAsync("b.txt");
        await ChooseAsync("Edit", "Compare Files");
        // The summary can be drawn a frame before the rows, so wait until the rows are on screen too.
        var shown = await _app.WaitUntilAsync(
            screen => screen.Contains("2 differences: 1 changed, 0 only left, 1 only right.")
                && screen.Lines.Any(line => line.Contains("five", StringComparison.Ordinal) && line.Contains("│", StringComparison.Ordinal))
                && screen.Lines.Any(line => line.Contains("two", StringComparison.Ordinal) && line.Contains("│", StringComparison.Ordinal) && line.Contains("TWO", StringComparison.Ordinal)),
            "the summary and both changed rows to be drawn");
        Assert.IsTrue(shown.Lines.Any(line => line.Contains("two", StringComparison.Ordinal) && line.Contains("│", StringComparison.Ordinal) && line.Contains("TWO", StringComparison.Ordinal)), "The changed line stands beside its old self.");
        Assert.IsTrue(shown.Lines.Any(line => line.Contains("five", StringComparison.Ordinal) && line.IndexOf('│') < line.IndexOf("five", StringComparison.Ordinal)), "The line only the right file has is on the right.");

        await _app.PressAsync("c");
        await _app.WaitForTextAsync("1 difference: 0 changed, 0 only left, 1 only right.  (1/1) [ignore case]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlF10_ComparesTheMarkedFiles_AndQuitsOnlyWhenThereIsNothingToCompare()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "one\ntwo\n");
        File.WriteAllText(Path.Combine(_root, "b.txt"), "one\nTWO\n");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("a.txt");

        // Rows: .., docs/, a.txt, b.txt, notes.txt.
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await WaitForMarkedAsync("b.txt");
        await _app.PressAsync("Ctrl+F10");
        await _app.WaitForTextAsync("1 difference: 1 changed, 0 only left, 0 only right.");
        Assert.IsFalse(_app.HasExited, "Ctrl+F10 compares two marked files; it does not quit.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("1 difference: 1 changed, 0 only left, 0 only right.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlF10_WithNothingToCompare_QuitsAsTheOriginalDoes()
    {
        await _app.WaitForTextAsync("notes.txt");

        // Nothing is marked and the cursor is on the parent row: there is no pair of files to compare.
        await _app.PressAsync("Ctrl+F10");
        Assert.IsTrue(_app.HasExited, "Ctrl+F10 with no two files to compare quits, as the original's does.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF6_GroupsTheCopies_KeepsOne_AndDeletesTheMarkedAfterAsking()
    {
        // notes.txt has two copies: an older one in docs and a newer one at the top.
        File.WriteAllText(Path.Combine(_root, "docs", "old-copy.txt"), File.ReadAllText(Path.Combine(_root, "notes.txt")));
        File.WriteAllText(Path.Combine(_root, "copy.txt"), File.ReadAllText(Path.Combine(_root, "notes.txt")));
        File.SetLastWriteTime(Path.Combine(_root, "docs", "old-copy.txt"), new DateTime(2020, 1, 1));

        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F6");
        await _app.WaitForTextAsync("3 × 9");
        await _app.WaitForTextAsync("1 group,");

        // A marks all but the oldest; one more Space on the oldest is refused.
        await _app.PressAsync("a");
        await _app.WaitForTextAsync("Marked 2 files");
        var marked = await _app.WaitForTextAsync("Marked 2 files");
        Assert.IsTrue(marked.Lines.Any(line => line.Contains(Path.Combine("docs", "old-copy.txt"), StringComparison.Ordinal) && line.Contains("[ ]", StringComparison.Ordinal)), "The oldest copy is kept.");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("Keep at least one copy");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Delete 2 files (");
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("Nothing was deleted.");
        Assert.IsTrue(File.Exists(Path.Combine(_root, "copy.txt")), "n keeps them.");

        await _app.PressAsync("Delete");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted 2 files.");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "copy.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(_root, "notes.txt")));
        Assert.IsTrue(File.Exists(Path.Combine(_root, "docs", "old-copy.txt")));
    }

    [Timeout(90_000)]
    [TestMethod]
    public async Task CtrlShiftE_EncryptsWithAConfirmedPassphrase_KeepsTheOriginalOnN_AndDecryptsBack()
    {
        var file = Path.Combine(_root, "notes.txt");
        var original = File.ReadAllText(file);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+Shift+E");
        await _app.WaitForTextAsync("Source: notes.txt");

        // A mismatched passphrase is refused, and the passphrase is never drawn.
        await _app.TypeAsync("correct horse");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("correct house");
        var typed = await _app.PressAsync("Enter") ? await _app.WaitForTextAsync("The passphrases do not match.") : null;
        Assert.IsFalse(typed!.Lines.Any(line => line.Contains("correct", StringComparison.Ordinal)), "The passphrase is masked.");
        await ClearTextBoxAsync(13);
        await _app.PressAsync("Shift+Tab");
        await ClearTextBoxAsync(13);
        await _app.TypeAsync("correct horse");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("correct horse");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("original file(s)? No recycle bin", TimeSpan.FromSeconds(30));
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("The originals were kept.");
        Assert.IsTrue(File.Exists(file + ".enc"));
        Assert.AreNotEqual(original, File.ReadAllText(file + ".enc"));
        await _app.PressAsync("Escape");

        // Decrypting: the .enc is moved aside first, since nothing is overwritten.
        File.Delete(file);
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("notes.txt.enc");
        await _app.PressAsync("End");
        await _app.PressAsync("Ctrl+Shift+E");
        await _app.WaitForTextAsync("Mode: [Decrypt");
        await _app.TypeAsync("correct horse");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("original file(s)? No recycle bin", TimeSpan.FromSeconds(30));
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("1 original(s) deleted.");
        Assert.AreEqual(original, File.ReadAllText(file));
        Assert.IsFalse(File.Exists(file + ".enc"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF8_ArmsOnTheFirstEnter_AnyOtherKeyWithdraws_AndTheSecondEnterWipes()
    {
        var file = Path.Combine(_root, "notes.txt");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+Shift+F8");
        await _app.WaitForTextAsync("Wipe notes.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("This destroys the data for good.");
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("Withdrawn.");
        Assert.IsTrue(File.Exists(file));

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Press Enter again to wipe,");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Wiped 1 files and 0 folders");
        Assert.IsFalse(File.Exists(file));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF8_PassKeysPickTheMethod_AndTheArrowsStepThroughIt()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.PressAsync("Ctrl+Shift+F8");
        await _app.WaitForTextAsync("Method  1 pass of random bytes");
        await _app.PressAsync("3");
        await _app.WaitForTextAsync("Method  3 passes (zeros, ones, random)");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("Method  7 passes");
        await _app.PressAsync("Up");
        await _app.WaitForTextAsync("Method  3 passes (zeros, ones, random)");
        await _app.PressAsync("Escape");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlF11_ShowsTheSamplersSnapshot_WhileItHoldsAWatch()
    {
        var sampler = (FakeSampler)_app.GetRequiredService<iTerminal.Application.Services.SystemInfo.ISystemSampler>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 40);
        await _app.PressAsync("Ctrl+F11");
        await _app.WaitForTextAsync("Collecting system information…");
        Assert.AreEqual(1, sampler.Watchers, "The dialog watches the sampler while it is open.");

        sampler.Publish();
        var report = await _app.WaitForTextAsync("Processor load  ");
        Assert.IsTrue(report.Lines.Any(line => line.Contains("Processor load", StringComparison.Ordinal) && line.Contains("42 %", StringComparison.Ordinal)));
        Assert.IsTrue(report.Lines.Any(line => line.Contains("Memory used", StringComparison.Ordinal) && line.Contains("75 %", StringComparison.Ordinal)));
        await _app.WaitForTextAsync("Test Processor 9000");

        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(() => sampler.Watchers == 0, "closing lets go of the sampler");
    }

    /// <summary>Presses a key until the text shows, at most a few times, for keys that the focus may take a moment to reach.</summary>
    private async Task PressUntilAsync(string key, string text)
    {
        for (var attempt = 0; attempt < 6 && _app.Screen.FindAll(text).Count == 0; attempt++)
        {
            await _app.PressAsync(key);
            await Task.Delay(500);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FilePanel_UpDownAndPages_MoveTheCursorOneRowAndOnePage()
    {
        await _app.WaitForTextAsync("notes.txt");
        // The folders come first: .., bulk, docs, then the files. Down reaches bulk, Enter lists its sixty files.
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("f00.txt");
        // A large folder streams: the first batch of its files shows unsorted, while the rest is still being read, and the sorted
        // listing replaces it. A key pressed in that window lands on an unsorted row, which the sorted listing keeps under the
        // cursor. So wait for the whole folder (its files and the .. row) before the first key.
        var listed = Directory.GetFileSystemEntries(Path.Combine(_root, "bulk")).Length + 1;
        await _app.WaitUntilAsync(() => ActivePanelRowCount == listed, "the whole of bulk is listed");
        // The cursor starts on the .. row; one Down reaches the first file.
        Assert.AreEqual("..", FocusedRow, "the cursor starts on the .. row");
        await _app.PressAsync("Down");
        await _app.WaitUntilAsync(() => FocusedRow == "f00.txt", "Down reaches the first file");
        await _app.PressAsync("Down");
        await _app.WaitUntilAsync(() => FocusedRow == "f01.txt", "Down moves the cursor one row");

        await _app.PressAsync("Up");
        await _app.WaitUntilAsync(() => FocusedRow == "f00.txt", "Up moves the cursor back one row");

        await _app.PressAsync("PageDown");
        await _app.WaitUntilAsync(() => FocusedRow != "f00.txt", "PageDown moves the cursor");
        var afterPageDown = FocusedRow;
        Assert.IsNotNull(afterPageDown);
        Assert.IsTrue(string.CompareOrdinal(afterPageDown, "f00.txt") > 0, "PageDown moves the cursor down the list");
        var pageDownIndex = int.Parse(afterPageDown![1..3], System.Globalization.CultureInfo.InvariantCulture);
        Assert.IsTrue(pageDownIndex >= 5, $"a page is more than a few rows (cursor at {afterPageDown})");
        // The list scrolls to the cursor: the row the panel names is on the screen.
        await _app.WaitUntilAsync(() => _app.Screen.Find(afterPageDown) is not null, "the list scrolls to the cursor row");

        await _app.PressAsync("PageUp");
        await _app.WaitUntilAsync(() => FocusedRow == "f00.txt", "PageUp moves the cursor back to the first file");
    }
    /// <summary>After a dialog closes, the arrows still move the panel's cursor: the focus comes back to the panel, and its list takes the keys.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task FilePanel_ArrowsWorkAfterADialogCloses()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(80, 60);
        await _app.PressAsync("F1");
        await _app.WaitForTextAsync("Available commands:");
        await _app.PressAsync("Esc");
        await _app.WaitUntilAsync(snapshot => !snapshot.Contains("Available commands:"), "the help closes");

        Assert.AreEqual("..", FocusedRow, "the cursor starts on the .. row");
        await _app.PressAsync("Down");
        await _app.WaitUntilAsync(() => FocusedRow == "docs", "Down moves the cursor after the dialog closes");
        await _app.PressAsync("Up");
        await _app.WaitUntilAsync(() => FocusedRow == "..", "Up moves the cursor back after the dialog closes");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FilePanel_BriefListing_ArrowsAndPagesMoveTheCursor()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("f00.txt");
        await _app.PressAsync("Alt+Shift+F11");
        await _app.WaitUntilAsync(() => FocusedRow == "..", "the cursor is on .. in the brief listing");

        await _app.PressAsync("Right");
        await _app.WaitUntilAsync(() => FocusedRow != "..", "Right moves to the next column");
        var afterRight = FocusedRow;
        await _app.PressAsync("Left");
        await _app.WaitUntilAsync(() => FocusedRow == "..", "Left moves back");

        await _app.PressAsync("PageDown");
        await _app.WaitUntilAsync(() => FocusedRow is not null && FocusedRow != "..", "PageDown moves the brief cursor");
        var afterPage = FocusedRow;
        Assert.IsNotNull(afterPage);
        Assert.IsNotNull(afterRight);
        await _app.WaitUntilAsync(() => _app.Screen.Find(afterPage!) is not null, "the brief listing shows the cursor row");

        await _app.PressAsync("PageUp");
        await _app.WaitUntilAsync(() => FocusedRow == "..", "PageUp returns to the top of the brief listing");
        await _app.PressAsync("Alt+Shift+F11");
    }

    /// <summary>
    /// A long-running process whose id is part of no other process's id or name: the process manager filters by both, so the
    /// id 668 also listed 5668 and 3668.
    /// </summary>
    private static System.Diagnostics.Process StartAProcessTheFilterFindsAlone()
    {
        System.Diagnostics.ProcessStartInfo start = new(OperatingSystem.IsWindows() ? "ping" : "sleep",
            OperatingSystem.IsWindows() ? "-n 300 127.0.0.1" : "300") { UseShellExecute = false, CreateNoWindow = true };
        // The rejected ones stay alive until one is found, so that their ids are not handed out again.
        List<System.Diagnostics.Process> rejected = [];
        try
        {
            while (rejected.Count < 50)
            {
                System.Diagnostics.Process child = System.Diagnostics.Process.Start(start)!;
                string id = child.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!System.Diagnostics.Process.GetProcesses().Any(other => other.Id != child.Id
                    && (other.Id.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(id, StringComparison.Ordinal)
                        || other.ProcessName.Contains(id, StringComparison.Ordinal))))
                {
                    return child;
                }
                rejected.Add(child);
            }
            throw new AssertFailedException("No process id that the filter finds alone.");
        }
        finally
        {
            foreach (System.Diagnostics.Process process in rejected)
            {
                process.Kill();
                process.Dispose();
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltF12_FiltersByTheId_AndEndsTheProcessOnlyOnY()
    {
        // The only process this test ends is one it started itself.
        using System.Diagnostics.Process child = StartAProcessTheFilterFindsAlone();
        try
        {
            var id = child.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            await _app.WaitForTextAsync("notes.txt");
            await _app.ResizeAsync(120, 30);
            await _app.PressAsync("Alt+F12");
            await _app.WaitForTextAsync("processes ·");
            await _app.TypeAsync(id);
            await _app.WaitForTextAsync("1 of ");
            await _app.PressAsync("Tab");
            // The first Delete can land before the list has the focus, so press it until the question is up.
            await PressUntilAsync("Delete", "y:yes");
            await _app.WaitForTextAsync($"(PID {id})?  y:yes");
            await _app.PressAsync("n");
            await _app.WaitForTextAsync("1 of ");
            Assert.IsFalse(child.HasExited, "n leaves it running.");

            await PressUntilAsync("Delete", "y:yes");
            await _app.PressAsync("y");
            Assert.IsTrue(child.WaitForExit(10_000), "y ends it.");
            await _app.WaitForTextAsync("0 of ");
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill();
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsSettings_SavesAtOnce_ThePanelPageHidesDotFiles_AndThePagesChangeWithCtrlDown()
    {
        File.WriteAllText(Path.Combine(_root, ".hidden"), "dot file");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync(".hidden");
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();

        await ChooseAsync("Tools", "Settings");
        await _app.WaitForTextAsync("Draw pictures as Sixel bitmaps");
        await _app.PressAsync("Spacebar");
        await _app.WaitUntilAsync(() => settings.GetAsBool(iTerminal.Domain.Data.Settings.SixelEnabled, true) == false, "the Sixel switch is saved at once");

        // The sixth page: the panels' options.
        foreach (var page in new[] { "Saved hosts", "Enable date", "Music folder:", "Documents folder:", "Left panel order" })
        {
            await _app.PressAsync("Ctrl+Down");
            await _app.WaitForTextAsync(page);
        }
        // Past the two orders and their Reversed boxes to the first listing switch.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Spacebar");
        await _app.WaitUntilAsync(() => settings.GetAsBool(iTerminal.Application.Panels.PanelViewOptionsSettings.ShowHiddenKey, true) == false, "saved");
        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(snapshot => !snapshot.Lines.Any(line => line.Contains(".hidden", StringComparison.Ordinal)) && snapshot.Lines.Any(line => line.Contains("notes.txt", StringComparison.Ordinal)),
            "the panels no longer show the dot file");
    }

    private static bool TryReadAll(string path, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (IOException)
        {
            text = string.Empty;
            return false;
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftAltF3_CreatesTheManifest_AndVerifyFindsAChangedAndAnExtraFile()
    {
        await _app.WaitForTextAsync("notes.txt");
        // The status line under the rows needs more than the default 14 rows.
        await _app.ResizeAsync(80, 30);
        await _app.PressAsync("Shift+Alt+F3");
        await _app.WaitForTextAsync("Covers: the whole folder tree");
        await _app.PressAsync("F2");
        // The write runs on a background job, and F3 is ignored while that job is still running (the dialog is busy). The file is
        // complete once the job has written it, but the job only reports back on the next idle pass: so wait for the job's
        // outcome line, not for the file, before F3.
        await _app.WaitForTextAsync("Saved SHA256SUMS:");
        string written = string.Empty;
        Assert.IsTrue(TryReadAll(Path.Combine(_root, "SHA256SUMS"), out written), "the manifest exists once it is saved");
        StringAssert.Contains(written, " *notes.txt");
        StringAssert.Contains(written, " *docs/inside.txt");

        await _app.PressAsync("F3");
        var clean = await _app.WaitForTextAsync("OK, 0 changed, 0 missing, 0 extra, 0 unreadable.");
        // The list holds every row, the OK ones too, one line each: the status word in a column of eleven, then the path.
        Assert.IsTrue(clean.Lines.Any(line => line.Contains("OK          notes.txt", StringComparison.Ordinal)), "the OK rows are listed");

        File.WriteAllText(Path.Combine(_root, "notes.txt"), "changed");
        File.WriteAllText(Path.Combine(_root, "docs", "new.txt"), "new");
        await _app.PressAsync("F3");
        var found = await _app.WaitForTextAsync("1 changed, 0 missing, 1 extra");
        Assert.IsTrue(found.Lines.Any(line => line.Contains("changed", StringComparison.Ordinal) && line.Contains("notes.txt", StringComparison.Ordinal)));
        Assert.IsTrue(found.Lines.Any(line => line.Contains("extra", StringComparison.Ordinal) && line.Contains("docs/new.txt", StringComparison.Ordinal)));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftL_RefusesAPlainFile_AndPointsASymbolicLinkElsewhere()
    {
        var link = Path.Combine(_root, "link.txt");
        File.CreateSymbolicLink(link, "notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("link.txt");

        // Rows: .., docs/, link.txt, notes.txt. A plain file is refused.
        await _app.PressAsync("Home");
        await _app.PressAsync("End");
        await _app.PressAsync("Ctrl+Shift+L");
        await _app.WaitForTextAsync("This is not a link");
        await _app.PressAsync("Escape");

        await _app.PressAsync("Up");
        await _app.PressAsync("Ctrl+Shift+L");
        await _app.WaitForTextAsync("A symbolic link to a file.");
        await ClearTextBoxAsync(9);
        await _app.TypeAsync("docs/inside.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("link.txt now leads elsewhere.");
        Assert.AreEqual(Path.Combine("docs", "inside.txt"), new FileInfo(link).LinkTarget, "The target is written relative, as it was.");
        Assert.AreEqual("docs file", File.ReadAllText(link));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SecurityStripMetadata_SkipsOtherFiles_AsksTwice_AndRemovesTheExif()
    {
        var picture = Path.Combine(_root, "photo.jpg");
        File.WriteAllBytes(picture, JpegWithCameraMake("SecretCam"));
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("photo.jpg");

        // Rows: .., docs/, notes.txt, photo.jpg: both files marked, only the picture is written.
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await WaitForMarkedAsync("photo.jpg");
        await ChooseAsync("Edit", "Strip Metadata");
        await _app.WaitForTextAsync("1 other files are skipped");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Enter again to strip.");
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("Withdrawn.");
        Assert.IsTrue(System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(picture)).Contains("SecretCam", StringComparison.Ordinal));

        await _app.PressAsync("Enter");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Stripped 1; 0 had nothing to remove.");
        Assert.IsFalse(System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(picture)).Contains("SecretCam", StringComparison.Ordinal), "The camera make is gone.");
        Assert.AreEqual("root file", File.ReadAllText(Path.Combine(_root, "notes.txt")), "The text file is untouched.");
    }

    /// <summary>A JPEG with an EXIF block that holds only the camera make, then the scan data and the end marker.</summary>
    private static byte[] JpegWithCameraMake(string make)
    {
        byte[] makeBytes = [.. System.Text.Encoding.ASCII.GetBytes(make), 0];
        var tiff = new byte[26 + makeBytes.Length];
        "II"u8.CopyTo(tiff);
        tiff[2] = 42;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(tiff.AsSpan(4), 8);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(tiff.AsSpan(8), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(tiff.AsSpan(10), 0x010F);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(tiff.AsSpan(12), 2);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(tiff.AsSpan(14), (uint)makeBytes.Length);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(tiff.AsSpan(18), 26);
        makeBytes.CopyTo(tiff, 26);
        byte[] exif = [.. "Exif\0\0"u8, .. tiff];
        var stream = new MemoryStream();
        stream.Write([0xFF, 0xD8, 0xFF, 0xE1]);
        stream.Write([(byte)((exif.Length + 2) >> 8), (byte)(exif.Length + 2)]);
        stream.Write(exif);
        stream.Write([0xFF, 0xDA, 0x00, 0x03, 0x01, 0x00, 0x00, 0x12, 0x34, 0xFF, 0xD9]);
        return stream.ToArray();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF3_AddsAProgram_OpensTheFileWithIt_AndRemovesItAfterAsking()
    {
        var launcher = _app.GetRequiredService<iTerminal.Test.SandboxServices.Launcher>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Shift+F3");
        await _app.WaitForTextAsync("System default");

        // Ins: a new program for *.txt.
        await _app.PressAsync("Insert");
        await _app.WaitForTextAsync("A new program to open these files with");
        await _app.TypeAsync("myeditor --wait");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("My editor");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("myeditor --wait");
        await _app.WaitForTextAsync("● My editor  (*.txt)");

        // Enter on it closes the dialog and opens the file with it (the sandbox only records the launch).
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Opened notes.txt with My editor.");
        Assert.AreEqual(1, launcher.Launches.Count);
        Assert.AreEqual("myeditor --wait", launcher.Launches[0].Association?.Command);
        Assert.AreEqual(Path.Combine(_root, "notes.txt"), launcher.Launches[0].FilePath);

        await _app.PressAsync("Shift+F3");
        await _app.WaitForTextAsync("● My editor");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove My editor? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Removed My editor.");
        await _app.WaitForTextGoneAsync("● My editor");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SecurityPermissions_AddsAnEntry_CyclesItsRights_KeepsInheritedOnes_AndRemovesAfterY()
    {
        var file = Path.Combine(_root, "notes.txt");
        var acl = _app.GetRequiredService<iTerminal.Application.Services.AccessControl.IAccessControlService>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await RunCommandAsync("Permissions");
        await _app.WaitForTextAsync("SANDBOX\\Users");

        // The first row is inherited: it is not changed here.
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("That entry is inherited");

        await _app.PressAsync("Insert");
        await _app.WaitForTextAsync("Add an entry");
        await _app.TypeAsync("SANDBOX\\Guest");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("SANDBOX\\Guest: Read.");
        Assert.IsTrue(acl.Read(file).Entries.Any(entry => entry.Principal == "SANDBOX\\Guest" && entry.Rights == "Read"));

        // The new entry is first; Enter edits it, and the right arrow gives it the next rights.
        await _app.PressAsync("Home");
        await _app.PressSequenceAsync("Enter", "Right", "Enter");
        await _app.WaitForTextAsync("SANDBOX\\Guest:");
        await _app.WaitUntilAsync(() => acl.Read(file).Entries.First(entry => entry.Principal == "SANDBOX\\Guest").Rights != "Read", "the rights change");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove the entry for SANDBOX\\Guest?");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Removed the entry for SANDBOX\\Guest.");
        Assert.IsFalse(acl.Read(file).Entries.Any(entry => entry.Principal == "SANDBOX\\Guest"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftF7_SignsWithAPemKey_ChecksWithThePublicKey_AndNoticesAChange()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        File.WriteAllText(Path.Combine(_sandbox, "private.pem"), key.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(Path.Combine(_sandbox, "public.pem"), key.ExportSubjectPublicKeyInfoPem());
        var file = Path.Combine(_root, "notes.txt");

        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+Shift+F7");
        await _app.WaitForTextAsync("File  notes.txt");
        // The test host runs no tools (NoToolsRunner). Windows also checks Authenticode, through PowerShell, which then cannot start.
        await _app.WaitForTextAsync(OperatingSystem.IsWindows() ? "PowerShell could not be started." : "No signature found");

        // gpg is not there: F2 says so and offers F4.
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("gpg is not installed");

        await _app.TypeAsync(Path.Combine(_sandbox, "private.pem"));
        await _app.PressAsync("F4");
        await _app.WaitUntilAsync(() => File.Exists(file + ".sig"), "the detached signature is written");
        await _app.WaitForTextAsync("Key signature: ");

        await ClearTextBoxAsync(Path.Combine(_sandbox, "private.pem").Length);
        await _app.TypeAsync(Path.Combine(_sandbox, "public.pem"));
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Good");

        File.WriteAllText(file, "changed");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("BAD signature");
    }

    /// <summary>A process runner with no tools installed: every program fails to start.</summary>
    private sealed class NoToolsRunner : iTerminal.Application.Services.Processes.IExternalProcessRunner
    {
        private static readonly iTerminal.Application.Services.Processes.ProcessOutput NotInstalled = new(-1, string.Empty, "not installed");

        public Task<iTerminal.Application.Services.Processes.ProcessOutput> RunAsync(string fileName, IReadOnlyList<string> arguments, string? workingDirectory = null,
            CancellationToken cancellationToken = default) => Task.FromResult(NotInstalled);

        public Task<iTerminal.Application.Services.Processes.ProcessOutput> RunToStreamAsync(string fileName, IReadOnlyList<string> arguments, Stream destination,
            string? workingDirectory = null, Func<Stream, Task>? writeStandardInput = null, CancellationToken cancellationToken = default) => Task.FromResult(NotInstalled);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SecurityStreams_PreviewsTextAndHex_AndRemovesAStreamAfterY()
    {
        var file = Path.Combine(_root, "notes.txt");
        var streams = _app.GetRequiredService<iTerminal.Test.SandboxServices.StreamAttributes>();
        streams.Set(file, "Zone.Identifier", "[ZoneTransfer]\nZoneId=3");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await ChooseAsync("File", "Streams and Attributes");
        await _app.WaitForTextAsync("Streams of notes.txt");
        await _app.WaitForTextAsync("ZoneId=3");
        await _app.WaitForTextAsync("── text ──");

        await _app.PressAsync("h");
        await _app.WaitForTextAsync("── hex ──");
        await _app.WaitForTextAsync("00000000  5b 5a 6f 6e");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove Zone.Identifier? It cannot be brought back. (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted Zone.Identifier.");
        await _app.WaitForTextGoneAsync("Zone.Identifier ");
        Assert.IsTrue(streams.Calls.Contains($"delete {file} Zone.Identifier"), string.Join(" | ", streams.Calls));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToolsScreens_ListsTheMainScreenAsTheCurrentOne()
    {
        await _app.WaitForTextAsync("notes.txt");
        await RunCommandAsync("Screen manager");
        await _app.WaitForTextAsync("Screen manager");
        await _app.WaitForTextAsync("Terminal  (current)");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Screen manager");
    }

    [TestMethod]
    public void ScreensModel_DisplayName_DropsTheNamespaceAndSuffix_AndSpacesTheWords()
    {
        Assert.AreEqual("Terminal", iTerminal.Presentation.Xaml.Models.ScreensModel.DisplayName("iTerminal.Presentation.Screens.TerminalScreen"));
        Assert.AreEqual("Music Player", iTerminal.Presentation.Xaml.Models.ScreensModel.DisplayName("MusicPlayerScreen"));
        Assert.AreEqual("Screen", iTerminal.Presentation.Xaml.Models.ScreensModel.DisplayName("Screen"));
        Assert.AreEqual("(unnamed)", iTerminal.Presentation.Xaml.Models.ScreensModel.DisplayName(" "));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartupWarnings_AreWrappedOverThePanels_KStopsTheOtherInstance_AndEnterDismisses()
    {
        await _app.WaitForTextAsync("Warning");
        // Wrapped, not cut: the end of the sentence is on the screen.
        await _app.WaitForTextAsync("kept after it closes.");
        await _app.WaitForTextAsync("Press K to stop the other instance");

        await _app.PressAsync("k");
        await _app.WaitForTextAsync("The other instance was stopped.");
        Assert.AreEqual(1, _location.Stops);
        // Once only.
        await _app.PressAsync("k");
        Assert.AreEqual(1, _location.Stops);

        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Warning");
        await _app.WaitForTextAsync("notes.txt");
    }

    /// <summary>A database location in memory, as when another instance holds the database; it counts the stops asked of it.</summary>
    private sealed class FakeDatabaseLocation : iTerminal.Application.Hosting.IDatabaseLocation
    {
        private int _stops;

        public int Stops => _stops;

        public bool IsInMemory => true;

        public string? StopOtherInstance()
        {
            Interlocked.Increment(ref _stops);
            return null;
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UpdateOffer_OpensAsXaml_EnterInstalls_ShowsTheLog_AndTellsTheAppToClose()
    {
        var closing = 0;
        _updates.Available = FakeUpdates.Offer;
        await _app.WaitForTextAsync("notes.txt");
        // As the update check job does: the dialog by its kind, over the screen.
        var command = _app.GetRequiredService<iTerminal.Presentation.Services.DialogCommands.IDialogCommandFactory>().CreateScope()
            .Command(iTerminal.Presentation.Services.DialogCommands.DialogCommandKind.UpdateDialog, (Action)(() => Interlocked.Increment(ref closing)));
        command.Control = _app.Desktop.Screens.First();
        _ = command.RunAsync(null);

        await _app.WaitForTextAsync("iTerminal 9.9.9 is available. You have 1.0.0.");
        await _app.WaitForTextAsync("iTerminal closes while the installer runs.");
        await _app.WaitForTextAsync("Enter install the update");

        _updates.Release.Reset();
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Downloading iTerminal-9.9.9.msi");
        await _app.WaitForTextAsync("1.0 of 2.0 MB");
        _updates.Release.Set();
        await _app.WaitForTextGoneAsync("is available");
        Assert.AreEqual(1, _updates.Installs);
        Assert.AreEqual(1, closing);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UpdateOffer_SSkipsTheRelease_AndAFailedInstallSaysSo()
    {
        _updates.Available = FakeUpdates.Offer;
        await _app.WaitForTextAsync("notes.txt");
        var factory = _app.GetRequiredService<iTerminal.Presentation.Services.DialogCommands.IDialogCommandFactory>();
        var command = factory.CreateScope().Command(iTerminal.Presentation.Services.DialogCommands.DialogCommandKind.UpdateDialog);
        command.Control = _app.Desktop.Screens.First();
        _ = command.RunAsync(null);
        await _app.WaitForTextAsync("is available");

        _updates.Succeeds = false;
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The update did not install. Press Enter to try again.");

        await _app.PressAsync("s");
        await _app.WaitForTextGoneAsync("is available");
        Assert.IsTrue(_updates.IsSkipped);
    }

    /// <summary>An update service with release 9.9.9 on offer; installing it writes the log and the progress a download would.</summary>
    private sealed class FakeUpdates : iTerminal.Application.Services.Updates.IUpdateService
    {
        private readonly List<string> _log = [];
        private int _installs;

        /// <summary>Holds an install half-way, so a test can look at its progress; set by default.</summary>
        public ManualResetEventSlim Release { get; } = new(true);

        public bool Succeeds { get; set; } = true;

        public int Installs => _installs;

        public string CurrentVersion => "1.0.0";

        /// <summary>The release 9.9.9, which a test puts on offer. Nothing is on offer by default: the update check job opens the dialog for any release it finds here, so a release left on by default would cover whatever screen a test opens.</summary>
        public static iTerminal.Application.Services.Updates.UpdateInfo Offer { get; } =
            new("9.9.9", new iTerminal.Application.Services.RuntimeDependencies.GitHubAsset("iTerminal-9.9.9.msi", "https://example.invalid/iTerminal-9.9.9.msi", 2_097_152, null));

        public iTerminal.Application.Services.Updates.UpdateInfo? Available { get; set; }

        public bool IsSkipped { get; private set; }

        public iTerminal.Application.Services.Updates.UpdateInstallKind InstallKind => iTerminal.Application.Services.Updates.UpdateInstallKind.Installer;

        public bool CanInstall => true;

        public bool IsBusy { get; private set; }

        public iTerminal.Application.Services.RuntimeDependencies.TransferProgress? Transfer { get; private set; }

        public IReadOnlyList<string> Log
        {
            get
            {
                lock (_log)
                {
                    return [.. _log];
                }
            }
        }

        public string ReleasesAddress => "https://example.invalid/releases";

        /// <summary>Whether the background check finds the update. Off by default: the offer is opened by a test on purpose, not by the check at start-up.</summary>
        public bool OfferOnCheck { get; set; }

        public Task<iTerminal.Application.Services.Updates.UpdateInfo?> CheckAsync(CancellationToken cancellationToken) => Task.FromResult(OfferOnCheck ? Available : null);

        public void Skip() => IsSkipped = true;

        public Task<bool> InstallAsync(CancellationToken cancellationToken)
        {
            IsBusy = true;
            lock (_log)
            {
                _log.Add("Downloading iTerminal-9.9.9.msi");
            }
            Transfer = new(1_048_576, 2_097_152);
            Release.Wait(TimeSpan.FromSeconds(30), cancellationToken);
            Transfer = new(2_097_152, 2_097_152);
            IsBusy = false;
            if (!Succeeds)
            {
                return Task.FromResult(false);
            }
            Interlocked.Increment(ref _installs);
            return Task.FromResult(true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Dependencies_AreOfferedAtStartup_SpaceUnticks_EnterInstallsTheTickedOnes_SSkips()
    {
        await _app.WaitForTextAsync("Runtime dependencies");
        await _app.WaitForTextAsync("▣ Chromium");
        await _app.WaitForTextAsync("missing, 1.50 would be installed");
        await _app.WaitForTextAsync("▣ Whisper model");
        await _app.WaitForTextAsync("1.0 installed, 1.1 is newer");
        await _app.WaitForTextAsync("Browser automation for the web widgets.");

        // The second one is unticked: Enter installs only Chromium.
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("Speech to text in the AI bar.");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("□ Whisper model");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Installed Chromium 1.50.");
        await _app.WaitForTextAsync("The install finished; what is listed still needs work.");
        await _app.WaitForTextGoneAsync("▣ Chromium");
        CollectionAssert.AreEqual(new[] { "chromium" }, _dependencies.Installed.ToArray());

        // S skips what is ticked (nothing now) and closes.
        await _app.PressAsync("s");
        await _app.WaitForTextGoneAsync("Runtime dependencies");
        Assert.AreEqual(1, _dependencies.Skips);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task HelpDependencies_WithNothingToDo_SaysSo_InsteadOfOpening()
    {
        await _app.WaitForTextAsync("notes.txt");
        _dependencies.Clear();
        await ChooseAsync("Tools", "System", "Runtime Dependencies");
        await _app.WaitForTextAsync("Every runtime dependency is installed and up to date.");
    }

    /// <summary>Two dependencies that need work, in memory; installing marks the chosen ones installed and logs it.</summary>
    private sealed class FakeDependencies : iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService
    {
        private readonly List<string> _log = [];
        private volatile IReadOnlyList<iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyStatus> _statuses =
        [
            new("chromium", "Chromium", "Browser automation for the web widgets.", null, "1.50", iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyState.Missing),
            new("whisper", "Whisper model", "Speech to text in the AI bar.", "1.0", "1.1", iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyState.UpdateAvailable),
        ];

        public bool OfferAtStartup { get; set; }

        public System.Collections.Concurrent.ConcurrentQueue<string> Installed { get; } = new();

        public int Skips { get; private set; }

        public IReadOnlyList<iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyStatus> Statuses => _statuses;

        public bool IsReady => true;

        public IReadOnlyList<string> Log
        {
            get
            {
                lock (_log)
                {
                    return [.. _log];
                }
            }
        }

        public bool IsBusy { get; private set; }

        public bool ShouldOfferAtStartup => OfferAtStartup;

        public void DismissStartupOffer()
        {
        }

        public void Clear() => _statuses = [];

        public bool IsInstalled(string id) => _statuses.Any(status => status.Id == id && status.State == iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyState.Installed);

        public Task CheckAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void StartInstall() => StartInstall(null);

        public void StartInstall(IReadOnlyCollection<string>? ids)
        {
            IsBusy = true;
            _ = Task.Run(() => InstallAsync(CancellationToken.None, ids));
        }

        public Task InstallAsync(CancellationToken cancellationToken) => InstallAsync(cancellationToken, null);

        public async Task InstallAsync(CancellationToken cancellationToken, IReadOnlyCollection<string>? ids)
        {
            IsBusy = true;
            await Task.Delay(100, cancellationToken);
            foreach (var status in _statuses.Where(status => ids is null || ids.Contains(status.Id)))
            {
                Installed.Enqueue(status.Id);
                lock (_log)
                {
                    _log.Add($"Installed {status.Name} {status.TargetVersion}.");
                }
            }
            _statuses = [.. _statuses.Select(status => ids is null || ids.Contains(status.Id)
                ? status with { State = iTerminal.Application.Services.RuntimeDependencies.RuntimeDependencyState.Installed, InstalledVersion = status.TargetVersion }
                : status)];
            IsBusy = false;
        }

        public void SkipOffers() => SkipOffers(null);

        public void SkipOffers(IReadOnlyCollection<string>? ids) => Skips++;

        public bool IsPermanentlySkipped(string id) => false;

        public void SetPermanentlySkipped(string id, bool skipped)
        {
        }

        public void InvalidateInstalled(string id)
        {
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AiApproval_ShowsTheActions_YApproves_NRefuses_AndEnterIsNotYes()
    {
        await _app.WaitForTextAsync("notes.txt");
        var approvals = _app.GetRequiredService<iTerminal.Application.AI.IAiActionApprovalService>();
        Assert.IsInstanceOfType<iTerminal.Presentation.Xaml.Application.XamlApprovalService>(approvals);

        var first = Task.Run(() => approvals.ConfirmAsync(new iTerminal.Application.AI.AiActionApprovalRequest("Delete two files", ["Delete /tmp/a.txt", "Delete /tmp/b.txt"])));
        await _app.WaitForTextAsync("Approve AI action?");
        await _app.WaitForTextAsync("Delete two files");
        await _app.WaitForTextAsync("Delete /tmp/b.txt");
        await _app.PressAsync("Enter");
        await Task.Delay(200);
        Assert.IsFalse(first.IsCompleted, "Enter does not approve");
        await _app.PressAsync("y");
        Assert.IsTrue(await first);
        await _app.WaitForTextGoneAsync("Approve AI action?");

        var second = Task.Run(() => approvals.ConfirmAsync(new iTerminal.Application.AI.AiActionApprovalRequest("Run a command", ["Run command: ls"])));
        await _app.WaitForTextAsync("Run command: ls");
        await _app.PressAsync("n");
        Assert.IsFalse(await second);

        // Nothing to do: refused without asking.
        Assert.IsFalse(await approvals.ConfirmAsync(new iTerminal.Application.AI.AiActionApprovalRequest("Nothing", [])));
    }

    /// <summary>
    /// The assistant's open_dialog reaches the XAML screen from its own worker: the named dialog opens over the panels, a name the host does
    /// not have is refused, and the dialog's own keys close it.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task AiAction_OpensTheNamedDialog_AndRefusesAnUnknownName()
    {
        await _app.WaitForTextAsync("notes.txt");
        var ui = _app.GetRequiredService<iTerminal.Presentation.AI.IUiService>();
        Assert.IsInstanceOfType<iTerminal.Presentation.Xaml.Application.XamlUiService>(ui);
        CollectionAssert.Contains(ui.OpenableDialogNames.ToList(), "settings");
        CollectionAssert.Contains(ui.OpenableDialogNames.ToList(), "calculator");

        // The assistant calls from a worker thread, as its chat does.
        Assert.IsFalse(await Task.Run(() => ui.OpenDialogAsync("no_such_dialog")), "a name the host does not have is refused");
        Assert.IsTrue(await Task.Run(() => ui.OpenDialogAsync("settings")), "the named dialog opens");
        await _app.WaitUntilAsync(() => _app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.SettingsDialog, "the settings dialog opens");

        await _app.PressAsync("Esc");
        await _app.WaitUntilAsync(() => _app.FocusedModal is not iTerminal.Presentation.Xaml.Dialogs.SettingsDialog, "the settings dialog closes");
    }

    /// <summary>
    /// The assistant's run_command after its approval: the command the palette offers runs by its entry on the screen, with the panel it
    /// names focused, and the screen shows what the command did.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task AiAction_RunsAPaletteCommand_OnTheScreen()
    {
        await _app.WaitForTextAsync("notes.txt");
        var ui = _app.GetRequiredService<iTerminal.Presentation.AI.IUiService>();
        var offered = ui.CommandsOffered(iTerminal.Presentation.Services.PanelNames.Left);
        var hidden = offered.Single(entry => entry.Command is iTerminal.Presentation.Xaml.Commands.HiddenFilesCommand);

        Assert.IsTrue(await Task.Run(() => ui.RunCommandAsync(iTerminal.Presentation.Services.PanelNames.Left, hidden)));
        // Hidden files are shown by default, so the command turns them off.
        await _app.WaitForTextAsync("Hidden files are not shown.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CommandMountImage_FillsInTheImageUnderTheCursor_RefusesOtherFiles_MountsAndUnmounts()
    {
        var image = Path.Combine(_root, "disk.iso");
        File.WriteAllBytes(image, new byte[2048]);
        var drives = _app.GetRequiredService<iTerminal.Test.SandboxServices.DriveActions>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync("disk.iso");
        // .., docs/, disk.iso
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await RunCommandAsync("Mount image");
        await _app.WaitForTextAsync("Disk image");
        await _app.WaitForTextAsync("disk.iso");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("disk.iso is mounted as Z:");
        Assert.IsTrue(drives.Calls.Contains($"mount {image}"), string.Join(" | ", drives.Calls));

        // On a file that is not an image the command does nothing.
        await _app.PressAsync("Down");
        await RunCommandAsync("Mount image");
        await Task.Delay(300);
        Assert.AreEqual(0, _app.Screen.FindAll("Disk image").Count);

        // Back on the image, the box is filled in; a path that is not an image is refused.
        await _app.PressAsync("Up");
        await RunCommandAsync("Mount image");
        await _app.WaitForTextAsync("Disk image");
        await ClearTextBoxAsync(image.Length);
        await _app.TypeAsync(Path.Combine(_root, "notes.txt"));
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Only .iso, .vhd and .vhdx files can be mounted.");
        await ClearTextBoxAsync(Path.Combine(_root, "notes.txt").Length);
        await _app.TypeAsync(image);
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("disk.iso is unmounted.");
        Assert.IsTrue(drives.Calls.Contains($"unmount {image}"), string.Join(" | ", drives.Calls));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AltF9_ListsTheDrives_EjectsAfterY_AndFormatsOnlyOnceTheLetterIsTypedBack()
    {
        var drives = _app.GetRequiredService<iTerminal.Test.SandboxServices.DriveActions>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(140, 40);
        await _app.PressAsync("Alt+F9");
        await _app.WaitForTextAsync("Disk manager");
        await _app.WaitForTextAsync("2 of 2 drives, all types");
        await _app.WaitForTextAsync("E:\\");
        await _app.WaitForTextAsync("USBSTICK");
        await _app.WaitForTextAsync("14.9 GB");
        await _app.WaitForTextAsync("██████░░░░  60%");

        // A letter the list does not use stays out of the filter: "/" is the way into it.
        await _app.TypeAsync("q");
        await _app.PressAsync("e");
        await _app.WaitForTextAsync("Eject E:\\? (y/n)");
        Assert.IsFalse(_app.Screen.Contains("0 of 2 drives"), _app.Screen.ToString());
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("E:\\ can be removed safely.");
        Assert.IsTrue(drives.Calls.Contains("eject E:\\"), string.Join(" | ", drives.Calls));

        await _app.PressAsync("f");
        await _app.WaitForTextAsync("Format E:\\");
        await _app.WaitForTextAsync("Everything on this drive will be erased.");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Type E to confirm that E: is to be erased.");
        Assert.IsFalse(drives.Calls.Any(call => call.StartsWith("format", StringComparison.Ordinal)));
        await _app.TypeAsync("e");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("E:\\ was formatted as FAT32.");
        Assert.IsTrue(drives.Calls.Contains("format E:\\ FAT32 'USBSTICK' quick=True"), string.Join(" | ", drives.Calls));

        // A drive with no letter is not formatted here.
        await _app.PressAsync("Down");
        await _app.PressAsync("f");
        await _app.WaitForTextAsync("Format " + _sandbox[..Math.Min(_sandbox.Length, 16)]);
        await _app.TypeAsync("x");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Not a lettered drive.");
        await _app.PressAsync("Escape");

        // Enter opens the drive in the panel.
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Disk manager");
        await _app.WaitForTextAsync("║f ");
    }

    /// <summary>The disk manager's volumes: a lettered USB stick (60% used) and the sandbox folder.</summary>
    private sealed class FakeDisks(string sandbox) : iTerminal.Presentation.Xaml.Models.IDiskList
    {
        public IReadOnlyList<iTerminal.Presentation.Xaml.Models.DiskEntry> Read() =>
        [
            new("E:\\", "USBSTICK", "FAT32", "Removable", 16_000_000_000, 6_400_000_000, true),
            new(sandbox, string.Empty, "ext4", "Fixed", 100_000_000_000, 50_000_000_000, false),
        ];
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CommandLine_TypingGoesToIt_EnterRunsInThePanelFolder_AndF2ShowsTheOutput()
    {
        await _app.WaitForTextAsync("notes.txt");

        // Typing goes to the command line; Backspace edits it, Esc clears it, and the panel keeps its keys meanwhile.
        await _app.TypeAsync("lx");
        await _app.WaitForTextAsync(_root + "$ lx");
        await _app.PressAsync("Backspace");
        await _app.TypeAsync("s -la");
        await _app.WaitForTextAsync(_root + "$ ls -la");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("$ ls -la");

        // The sandbox's shell answers "sandbox: " and the line.
        await _app.TypeAsync("ls -la");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("ls -la: done  sandbox: ls -la");
        await _app.WaitForTextGoneAsync("$ ls -la");

        await _app.ResizeAsync(140, 40);
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Terminal - ls -la");
        await _app.WaitForTextAsync("sandbox: ls -la");
        await _app.PressAsync("Ctrl+Right");
        // The pages are Output, Error, Environment Variables and Command: the run's details sit under its list.
        await _app.PressAsync("Ctrl+Right");
        await _app.PressAsync("Ctrl+Right");
        await _app.PressAsync("Ctrl+Right");
        await _app.WaitForTextAsync("Exit code: 0");
        await _app.WaitForTextAsync("Folder:    " + _root);
        await _app.PressAsync("Ctrl+2");
        await _app.WaitForTextAsync("No errors.");
        await _app.PressAsync("Ctrl+3");
        var variable = iTerminal.Application.Services.Shell.CommandEnvironment.Describe().Split(Environment.NewLine)[0];
        await _app.WaitForTextAsync(variable[..Math.Min(40, variable.Length)]);
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Terminal - ls -la");

        // With nothing typed, Enter opens the row as before.
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CommandLine_Cd_MovesThePanel_AndAMissingFolderIsSaid()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.TypeAsync("cd docs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        // The command line shows while there is something on it, with the panel's folder.
        await _app.TypeAsync("x");
        await _app.WaitForTextAsync(Path.Combine(_root, "docs") + "$ x");
        await _app.PressAsync("Esc");

        await _app.TypeAsync("cd nowhere");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("cd: nowhere is not a folder.");

        await _app.TypeAsync("cd ..");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("notes.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftAltF9_ListsTheMachines_ShutsDownAfterY_StartsWithEnter_AndOpensTheConsole()
    {
        if (OperatingSystem.IsMacOS())
        {
            Assert.Inconclusive("The virtual machine manager has no backend on macOS (libvirt is Linux-only), so Shift+Alt+F9 is not offered there.");
        }
        var virsh = _app.GetRequiredService<iTerminal.Test.SandboxServices.VirtCli>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+Alt+F9");
        await _app.WaitForTextAsync("Virtual machine manager · 1 running, 0 stopped, 0 other");
        await _app.WaitForTextAsync("● running");
        await _app.WaitForTextAsync("Command: virsh");

        // Shutting down asks first; n keeps it running.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Shut down sandbox-vm? (y/n)");
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("Nothing was done.");
        Assert.IsTrue(virsh.Actions.IsEmpty);

        await _app.PressAsync("d");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("○ shut off");
        await _app.WaitForTextAsync("Virtual machine manager · 0 running, 1 stopped, 0 other");
        await _app.WaitForTextAsync("Command: virsh");

        // Enter starts a shut-off machine; C opens its console.
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("● running");
        await _app.PressAsync("c");
        await _app.WaitUntilAsync(() => virsh.Actions.Contains("console sandbox-vm"), "the console is launched");
        CollectionAssert.AreEqual(new[] { "shutdown", "start", "console sandbox-vm" }, virsh.Actions.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheInfoLine_CountsAFocusedFolder_AndWarnsAboutADisguisedFile()
    {
        // Rows: "..", the folders by name, then the files. The counted folder holds three files, one of them in a subfolder.
        Directory.CreateDirectory(Path.Combine(_root, "counted", "inner"));
        File.WriteAllText(Path.Combine(_root, "counted", "a.txt"), "a");
        File.WriteAllText(Path.Combine(_root, "counted", "b.txt"), "b");
        File.WriteAllText(Path.Combine(_root, "counted", "inner", "c.txt"), "c");
        File.WriteAllText(Path.Combine(_root, "aaa.pdf.exe"), "x");
        // The panel lists its folder when it is entered, so the new rows show after a visit to "docs" and back.
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("docs");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("counted");
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("Files: 3");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("Double extension: shows .pdf");
    }

    [TestMethod]
    public void TheXamlCommandAssemblyIsOneTheKeyMapScans()
    {
        var contributions = _app.GetRequiredService<IEnumerable<iTerminal.Application.Extensions.ICommandAssemblyContribution>>();

        CollectionAssert.Contains(contributions.Select(contribution => contribution.Assembly).ToList(),
            typeof(iTerminal.Presentation.Xaml.Application.XamlCommandAssembly).Assembly);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftAltF1_OpensTheDateTimeAndTimeZoneWindow_AndEscClosesIt()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Shift+Alt+F1");
        await _app.WaitForTextAsync("Time zone:");
        await _app.WaitForTextAsync("Date (UTC):");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Time zone:");
    }

    /// <summary>A key, then the app's idle pass: the pop-up takes a key that follows a mode key only once the mode has begun.</summary>
    private async Task PressAndSettleAsync(string chord)
    {
        await _app.PressAsync(chord);
        await _app.WaitForIdleAsync(TimeSpan.FromSeconds(2));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftAltF1_DateTimePopUp_MovesWithCtrlF7_ResizesWithCtrlF8_AndEnterEndsTheMove()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Shift+Alt+F1");
        await _app.WaitForTextAsync("Time zone:");

        // Its [X] sits in the top border, three cells in from the right corner: for an 80 cell pop-up the left edge is 76 cells before it.
        var closeAt = _app.Screen.Find("[X]");
        Assert.IsNotNull(closeAt, "the [X] is drawn");
        int startX = (int)closeAt.X, startY = (int)closeAt.Y;

        // Ctrl+F7 moves it: an arrow moves it one cell, Shift takes five; Enter ends the move and the pop-up stays up.
        await PressAndSettleAsync("Ctrl+F7");
        await PressAndSettleAsync("Right");
        await PressAndSettleAsync("Shift+Right");
        await PressAndSettleAsync("Down");
        await PressAndSettleAsync("Enter");
        var moved = _app.Screen.Find("[X]");
        Assert.IsNotNull(moved, "the [X] is still drawn after the move");
        Assert.AreEqual(startX + 6, (int)moved.X, "Right and Shift+Right move the pop-up six cells to the right");
        Assert.AreEqual(startY + 1, (int)moved.Y, "Down moves it a row down");
        Assert.IsTrue(_app.Screen.Contains("Time zone:"), "Enter ends the move; it does not close the pop-up");
        Assert.AreEqual(1, _app.Screen.Lines.Count(line => line.Contains("Date, Time and TimeZone", StringComparison.Ordinal)),
            "the pop-up is drawn once: the place it was moved from is painted again" + Environment.NewLine + _app.Screen.Dump());

        // Ctrl+F8 resizes it from its bottom right corner: Right adds a column and Down a row, and the top left corner stays where it is.
        int leftX = (int)moved.X - 76;
        await PressAndSettleAsync("Ctrl+F8");
        await PressAndSettleAsync("Right");
        await PressAndSettleAsync("Down");
        await PressAndSettleAsync("Escape");
        var resized = _app.Screen.Find("[X]");
        Assert.IsNotNull(resized, "the [X] is still drawn after the resize");
        Assert.AreEqual((int)moved.X + 1, (int)resized.X, "the right edge, and the [X] with it, moves one column");
        Assert.AreEqual((int)moved.Y, (int)resized.Y, "the top edge does not move when the pop-up is resized");
        Assert.AreEqual('╚', _app.Screen.Line((int)moved.Y + 22)[leftX], "the bottom left corner moved down a row with the resize");
        Assert.IsTrue(_app.Screen.Contains("Time zone:"), "Escape ends the resize and the pop-up stays up");

        // With no move or resize under way, Escape closes it.
        await PressAndSettleAsync("Escape");
        await _app.WaitForTextGoneAsync("Time zone:");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlF5_ListsTheInterfaces_ShowsTheDetails_CopiesTheAddress_AndFilters()
    {
        var clipboard = _app.GetRequiredService<iConsole.Services.ITextClipboardService>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F5");
        await _app.WaitForTextAsync("Network manager");
        await _app.WaitForTextAsync("2 of 2 interfaces, 1 up");
        await _app.WaitForTextAsync("eth0   ");
        await _app.WaitForTextAsync("wlan0   ");
        await _app.WaitForTextAsync("Gateway 192.168.1.1   DNS 1.1.1.1");
        await _app.WaitForTextAsync("Speed 1 Gbit/s");

        await _app.PressAsync("Ctrl+C");
        await _app.WaitForTextAsync("Copied IPv4 192.168.1.20 to the clipboard.");
        Assert.AreEqual("192.168.1.20", await clipboard.GetTextAsync());

        await _app.PressAsync("Tab");
        await _app.TypeAsync("wlan");
        await _app.WaitForTextAsync("1 of 2 interfaces, 1 up");
        await _app.WaitForTextGoneAsync("eth0   ");
        await _app.WaitForTextAsync("MAC 66:77:88:99:aa:bb");
    }

    /// <summary>Two interfaces, read the same every time: eth0 up at 1 Gbps, wlan0 down.</summary>
    private sealed class FakeInterfaces : iTerminal.Presentation.Xaml.Models.INetworkInterfaceSource
    {
        public IReadOnlyList<iTerminal.Presentation.Model.NetworkInterfaceDetails> Read() =>
        [
            new("eth0", "Wired adapter", System.Net.NetworkInformation.OperationalStatus.Up, System.Net.NetworkInformation.NetworkInterfaceType.Ethernet,
                ["192.168.1.20"], ["fe80::1"], ["192.168.1.1"], ["1.1.1.1"], "00:11:22:33:44:55", 1_000_000_000, 1500, 2_048_000, 1_024_000),
            new("wlan0", "Wireless adapter", System.Net.NetworkInformation.OperationalStatus.Down, System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211,
                [], [], [], [], "66:77:88:99:aa:bb", null, 1500, 0, 0),
        ];
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CompareFiles_BinaryFiles_AreShownAsHex_WithTheDifferingRowsMarked()
    {
        // Two 40-byte files with zeros in them (binary), differing in byte 0x09 and in byte 0x21.
        var left = Enumerable.Range(0, 40).Select(i => (byte)(i % 3 == 0 ? 0 : 'A' + i % 26)).ToArray();
        var right = (byte[])left.Clone();
        right[0x09] = (byte)'z';
        right[0x21] = (byte)'y';
        File.WriteAllBytes(Path.Combine(_root, "a.bin"), left);
        File.WriteAllBytes(Path.Combine(_root, "b.bin"), right);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync("b.bin");

        // Rows: .., docs/, a.bin, b.bin, notes.txt; the two .bin files are marked.
        await _app.PressAsync("Home");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Insert");
        await _app.PressAsync("Insert");
        await WaitForMarkedAsync("b.bin");
        await ChooseAsync("Edit", "Compare Files");
        await _app.WaitForTextAsync("2 bytes in 2 place(s).");
        // Row 0x08 holds the first difference, marked: the right side has 'z' (7a) where the left has a zero; row 0x20 the second.
        // Wait for the whole table in one condition: the rows are drawn in one pass, but the check must not depend on which frame it lands in.
        var screen = await _app.WaitUntilAsync(
            snapshot => snapshot.Lines.Any(line => line.Contains("│00008 497a 4b4c 004e 4f00 IzKL.NO.", StringComparison.Ordinal))
                && snapshot.Contains("00000 0042 4300 4546 0048 .BC.EF.H") && snapshot.Contains("│00000"),
            "the first two rows of the comparison");
        Assert.IsTrue(screen.Lines.Any(line => line.Contains("│00008 497a 4b4c 004e 4f00 IzKL.NO.", StringComparison.Ordinal)), "the right side of the first difference is the other file's byte");
        Assert.IsTrue(screen.Contains("00000 0042 4300 4546 0048 .BC.EF.H") && screen.Contains("│00000"), "a row that is the same is not marked");
        await _app.WaitForTextAsync("│00020 4779");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task GoLocation_OpensTheMemoryDrive_CopyGoesIn_ViewReadsThroughIt_AndBackspaceReturns()
    {
        // The memory drive lives as long as the test process, so the file copied onto it has a name no other run used.
        var name = $"m{Guid.NewGuid():N}"[..8] + ".txt";
        File.WriteAllText(Path.Combine(_root, name), "memory text");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync(name);
        await _app.PressSequenceAsync("Tab", "Down", "Enter", "Backspace", "Shift+Tab");
        await _app.WaitUntilAsync(() => _app.Screen.Line(4)[..PanelWidth].Contains(name, StringComparison.Ordinal)
            && _app.Screen.Line(4)[PanelWidth..].Contains(name, StringComparison.Ordinal), "both panels list the file");
        await RunCommandAsync("Location");
        await _app.WaitForTextAsync("Go to location");
        await _app.TypeAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("memdrive://");

        // From the local right panel (rows .., docs/, the file, notes.txt) the file is copied onto the drive in the left one.
        await _app.PressAsync("Tab");
        await _app.PressSequenceAsync("Home", "Down", "Down");
        await _app.WaitForTextAsync("File: " + name);
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 1 file.");
        await _app.PressAsync("Tab");
        await _app.WaitUntilAsync(() => LeftPanel(_app.Screen).Contains(name, StringComparison.Ordinal), "the copy shows on the drive");

        // F3 reads the file through the drive; F8 says it works on local folders only.
        var rows = LeftPanel(_app.Screen).Split('\n').ToList();
        var index = rows.FindIndex(row => row.Contains(name, StringComparison.Ordinal));
        await _app.PressAsync("Home");
        for (var i = 0; i < index; i++)
        {
            await _app.PressAsync("Down");
        }
        await _app.WaitForTextAsync("File: " + name);
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("memory text");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("memory text");
        await _app.PressAsync("F8");
        await _app.WaitForTextAsync("works on local folders");
        Assert.IsTrue(File.Exists(Path.Combine(_root, name)), "nothing local was touched");

        // Backspace at the drive's top goes back to the folder the panel came from.
        await _app.PressAsync("Backspace");
        await _app.WaitUntilAsync(() => LeftPanel(_app.Screen).Contains("docs ", StringComparison.Ordinal), "the local folder is back");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyAFolder_OntoTheMemoryDrive_CopiesItsFiles_AndTheyReadBack()
    {
        // The folder has a name no other run used, since the memory drive lives as long as the test process.
        var folder = $"f{Guid.NewGuid():N}"[..8];
        var local = Path.Combine(_root, folder);
        Directory.CreateDirectory(local);
        File.WriteAllText(Path.Combine(local, "inside.txt"), "folder text");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync(folder);
        await _app.PressSequenceAsync("Tab", "Down", "Enter", "Backspace", "Shift+Tab");
        await RunCommandAsync("Location");
        await _app.WaitForTextAsync("Go to location");
        await _app.TypeAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("memdrive://");

        // The right panel's folder: the folder under the cursor is copied onto the drive in the left panel.
        await _app.PressAsync("Tab");
        await _app.PressSequenceAsync("Home", "Down", "Down");
        await _app.WaitForTextAsync("Folder: " + folder);
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 1 file.");
        await _app.PressAsync("Tab");
        await _app.WaitUntilAsync(() => LeftPanel(_app.Screen).Contains(folder, StringComparison.Ordinal), "the folder shows on the drive");

        // Enter opens it on the drive, and its file is there.
        var rows = LeftPanel(_app.Screen).Split('\n').ToList();
        var index = rows.FindIndex(row => row.Contains(folder, StringComparison.Ordinal));
        await _app.PressAsync("Home");
        for (var i = 0; i < index; i++)
        {
            await _app.PressAsync("Down");
        }
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        Assert.IsTrue(Directory.Exists(local), "nothing local was touched");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Enter_OnAFile_RunsItWithTheSystemsProgram()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Down");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");

        var launcher = _app.GetRequiredService<iTerminal.Test.SandboxServices.Launcher>();
        await _app.WaitUntilAsync(() => launcher.Launches.Any(l => l.Association is null && l.FilePath.EndsWith("notes.txt", StringComparison.Ordinal)),
            "the file is handed to the system's program");
    }

    [TestMethod]
    public async Task CopyAndMove_BetweenTheDiskAndTheMemoryDrive_BothWays()
    {
        // Names no other run used, since the memory drive lives as long as the test process.
        var name = $"c{Guid.NewGuid():N}"[..8] + ".txt";
        var moved = $"v{Guid.NewGuid():N}"[..8] + ".txt";
        File.WriteAllText(Path.Combine(_root, name), "copied both ways");
        File.WriteAllText(Path.Combine(_root, moved), "moved onto the drive");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync(name);
        await _app.PressSequenceAsync("Tab", "Down", "Enter", "Backspace", "Shift+Tab");
        await RunCommandAsync("Location");
        await _app.WaitForTextAsync("Go to location");
        await _app.TypeAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("memdrive://");

        // Disk to drive: the file under the cursor of the right (disk) panel is copied onto the drive in the left panel.
        await _app.PressAsync("Tab");
        await MoveCursorToAsync(rightPanel: true, name);
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("memdrive://");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 1 file.");
        // The drive now holds the file, so the disk copy goes: the copy back is then not a conflict with it.
        File.Delete(Path.Combine(_root, name));

        // Drive to disk: the drive's file is copied back into the right panel's folder, which lists it.
        await _app.PressAsync("Tab");
        await MoveCursorToAsync(rightPanel: false, name);
        await _app.PressAsync("F5");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 1 file.");
        await _app.WaitUntilAsync(() => Enumerable.Range(1, 8).Any(row => _app.Screen.Line(row)[PanelWidth..].Contains(name, StringComparison.Ordinal)),
            "the disk lists the copy from the drive");
        Assert.IsTrue(File.Exists(Path.Combine(_root, name)), "the file copied from the drive is on the disk");

        // Disk to drive as a move: the file leaves the disk and is on the drive. After a copy the focus is on the command line, so two
        // Tabs reach the disk panel (the first goes to the drive panel).
        await _app.PressSequenceAsync("Tab", "Tab");
        await MoveCursorToAsync(rightPanel: true, moved);
        await _app.PressAsync("Shift+F6");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Moved 1 file.");
        await _app.WaitUntilAsync(() => !File.Exists(Path.Combine(_root, moved)), "the moved file left the disk");
        await _app.PressAsync("Tab");
        await _app.WaitUntilAsync(() => LeftPanel(_app.Screen).Contains(moved, StringComparison.Ordinal), "the drive holds the moved file");
    }

    /// <summary>The index of the named row among the rows of one panel, from the top, or -1 when it is not listed.</summary>
    private int RowIndexOf(bool rightPanel, string name)
    {
        var screen = _app.Screen;
        for (var row = 2; row <= 9; row++)
        {
            var line = screen.Line(row);
            var panel = rightPanel ? line[PanelWidth..] : line[..PanelWidth];
            if (panel.Contains(name, StringComparison.Ordinal))
            {
                return row - 2;
            }
        }
        return -1;
    }

    /// <summary>
    /// Puts the cursor on the named row of one panel: the row's index on screen is read, then Home and that many Downs are pressed,
    /// and the status line is waited for once the cursor has landed.
    /// </summary>
    /// <summary>Answers the "File already exists" prompt with a key. A copy's progress window can be drawn over the prompt, and a key
    /// that comes too early is not taken: the key is sent again until the prompt's title is gone (its body can be covered, so the body is not used).</summary>
    private async Task AnswerConflictAsync(string key)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            await _app.PressAsync(key);
            try
            {
                await _app.WaitForTextGoneAsync("File already exists", TimeSpan.FromSeconds(2));
                return;
            }
            catch (Exception)
            {
                // Not taken yet: the key is sent again.
            }
        }
        await _app.WaitForTextGoneAsync("File already exists");
    }

    private async Task MoveCursorToAsync(bool rightPanel, string name)
    {
        // A copy or a move reloads the listing, and the reload puts the cursor back at the top: keys pressed during it land on
        // another row. So the cursor is placed again when the status line does not name the file after a short wait.
        const int Attempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            var index = -1;
            await _app.WaitUntilAsync(() =>
            {
                index = RowIndexOf(rightPanel, name);
                return index >= 0;
            }, $"{name} is listed in the panel");
            // A click on the row focuses that panel and puts the cursor on the file, whichever panel had the keys: the Tab count after a
            // copy or a move differs between systems, and keys sent to the other panel moved nothing.
            await _app.ClickAsync((rightPanel ? PanelWidth : 0) + 3, index + 2);
            if (attempt == Attempts)
            {
                await _app.WaitForTextAsync("File: " + name);
                return;
            }
            try
            {
                await _app.WaitForTextAsync("File: " + name, TimeSpan.FromSeconds(3));
                return;
            }
            catch (Exception)
            {
                // The listing reloaded under the cursor: place it again.
            }
        }
    }

    [TestMethod]
    public async Task Enter_OnAZip_OpensItAsAFolder_AndCopyTakesAFileOut()
    {
        using (var zip = System.IO.Compression.ZipFile.Open(Path.Combine(_root, "pack.zip"), System.IO.Compression.ZipArchiveMode.Create))
        {
            using var writer = new StreamWriter(zip.CreateEntry("inner/readme.md").Open());
            writer.Write("zipped text");
        }
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync("pack.zip");
        // Rows: .., docs/, notes.txt, pack.zip.
        await _app.PressAsync("End");
        await _app.WaitForTextAsync("pack.zip  ");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("║inner ");
        await _app.PressAsync("End");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("readme.md");

        // Copied out of the archive into the local right panel.
        await _app.PressAsync("End");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Copy");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Copied 1 file.");
        Assert.AreEqual("zipped text", File.ReadAllText(Path.Combine(_root, "readme.md")));

        // Up twice: inside the archive, then out of it to its folder.
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("║inner ");
        await _app.PressAsync("Backspace");
        await _app.WaitUntilAsync(() => LeftPanel(_app.Screen).Contains("pack.zip", StringComparison.Ordinal), "back in the zip's folder");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task IPhoneBrowser_ListsTheDevices_AndEnterOpensTheChosenOneAsADrive()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "iPhone Browser");
        await _app.WaitForTextAsync("iPhone browser");
        await _app.WaitForTextAsync("2 devices found.");
        await _app.WaitForTextAsync("Test iPhone (iPhone14,2)  0000-TEST-UDID");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("iPhone browser");
        await _app.WaitForTextAsync("iphone://0000-SECOND/");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NetworkHosts_ListsTheScan_TheFormConnectsAndSaves_AndDDeletesTheSavedOne()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+Alt+F8");
        await _app.WaitForTextAsync("Network Browser");
        await _app.WaitForTextAsync("192.0.2.17 (SSH)");
        await _app.WaitForTextAsync("192.0.2.17\\photos (SMB)");
        await _app.WaitForTextAsync("Hosts (2)");
        await _app.WaitForTextGoneAsync("(scanning…)");

        // Letters the host list does not use stay out of the form, which would still hold them when it opens.
        await _app.TypeAsync("zq");

        // Enter on the SSH host fills the form and moves to it; the connection is saved with its password.
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Connect to 192.0.2.17 (SSH)");
        await _app.WaitForTextAsync("User:");
        Assert.IsFalse(_app.Screen.Contains("zq"), _app.Screen.ToString());
        await _app.TypeAsync("ada");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("secret");
        await _app.PressSequenceAsync("Tab", "Tab", "Spacebar");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Network Browser");
        await _app.WaitForTextAsync("ssh://ada@192.0.2.17");
        var profiles = _app.GetRequiredService<iTerminal.Application.Services.INetworkProfileService>();
        var saved = profiles.GetAll().Single(profile => profile.Host == "192.0.2.17");
        Assert.AreEqual("ada", saved.Username);
        Assert.IsTrue(saved.HasSavedCredential);
        var passwords = _app.GetRequiredService<iTerminal.Application.Services.IPasswordManager>();
        Assert.AreEqual("secret", passwords.GetSecret(saved.Id));

        // The saved connection is listed first; D asks, y deletes it and its password.
        await _app.PressAsync("Shift+Alt+F8");
        await _app.WaitForTextAsync("* ada@192.0.2.17 (SSH, saved)");
        await _app.PressAsync("Home");
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete the saved connection ada@192.0.2.17 and its password? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted ada@192.0.2.17.");
        Assert.IsFalse(profiles.GetAll().Any(profile => profile.Id == saved.Id));
        Assert.IsNull(passwords.GetSecret(saved.Id));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ToDo_AddsATask_MarksItDone_HidesDone_SetsAReminder_AndDeletesAfterY()
    {
        var store = _app.GetRequiredService<iTerminal.Application.Services.ToDo.ToDoStore>();
        foreach (var old in store.Visible(true))
        {
            store.Remove(old.Id);
        }
        // The dialog is 80 by 24.
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Y");
        await _app.WaitForTextAsync("0 open  ·  0 done");

        // N types a task: "!" is high priority, "@" the due date, here long past.
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("New task");
        await _app.TypeAsync("!Buy milk @2020-01-01");
        await _app.PressAsync("Enter");
        var added = await _app.WaitForTextAsync("Buy milk  ");
        Assert.IsTrue(added.Lines.Any(line => line.Contains("[ ]", StringComparison.Ordinal) && line.Contains("High", StringComparison.Ordinal) && line.Contains("2020-01-01", StringComparison.Ordinal) && line.Contains("Buy milk", StringComparison.Ordinal)));
        Assert.AreEqual(iTerminal.Domain.Model.ToDo.ToDoPriority.High, store.Visible(true).Single().Priority);

        // Space marks it done; H hides the done tasks, and shows them again.
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("[x]");
        await _app.PressAsync("h");
        await _app.WaitForTextGoneAsync("Buy milk");
        await _app.PressAsync("h");
        await _app.WaitForTextAsync("[x]");

        // Space opens it again; R sets a reminder.
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("[ ]");
        await _app.PressAsync("r");
        await _app.WaitForTextAsync("Remind me at:");
        await _app.TypeAsync("2030-01-01T09:00");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("01-01 09:00");
        Assert.AreEqual(new DateTime(2030, 1, 1, 9, 0, 0), store.Visible(true).Single().RemindAt);

        // D asks; n keeps it, y deletes it.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete \"Buy milk\"? (y/n)");
        await _app.PressAsync("n");
        await _app.WaitForTextGoneAsync("(y/n)");
        Assert.AreEqual(1, store.Visible(true).Count);
        await _app.PressAsync("d");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("0 open  ·  0 done");
        Assert.AreEqual(0, store.Visible(true).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Environment_AddsChangesAndRemovesAUserVariable_AndSStepsTheScope()
    {
        var settings = _app.GetRequiredService<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>();
        var user = iTerminal.Application.Services.SystemSettings.EnvironmentScope.User;
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+H");
        await _app.WaitForTextAsync(OperatingSystem.IsWindows() ? "Saved in the registry"
            : OperatingSystem.IsMacOS() ? "Saved in ~/.zprofile"
            : "Saved for systemd user sessions");
        await _app.WaitForTextAsync("EDITOR ");

        // A name that is not a name is refused, and the form stays open. A space is valid in a Windows name, so the name has an "=", which no platform takes.
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("New variable in the User scope");
        await _app.TypeAsync("BAD=NAME");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("1");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("New variable in the User scope");
        Assert.IsTrue(_app.Screen.Contains("Tab/Shift+Tab move"), "the form stays open");
        await _app.PressAsync("Escape");
        await _app.WaitForTextAsync("N new  E change");

        // A new one is set in the user's environment.
        await _app.PressAsync("n");
        await _app.TypeAsync("MY_VAR");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("42");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(() => _app.Screen.Lines.Any(line => line.Contains("MY_VAR ", StringComparison.Ordinal) && line.Contains("42", StringComparison.Ordinal)), "the row");
        Assert.IsTrue((await settings.GetEnvironmentAsync(user)).Any(v => v is { Name: "MY_VAR", Value: "42" }));

        // E changes its value; the name stays.
        await _app.PressAsync("e");
        await _app.WaitForTextAsync("Change the value; the name stays");
        await _app.PressSequenceAsync("Backspace", "Backspace");
        await _app.TypeAsync("43");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(() => _app.Screen.Lines.Any(line => line.Contains("MY_VAR ", StringComparison.Ordinal) && line.Contains("43", StringComparison.Ordinal)), "the row");

        // D asks, y removes it.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete \"MY_VAR\"? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitUntilAsync(() => !_app.Screen.Lines.Any(line => line.Contains("MY_VAR ", StringComparison.Ordinal) && line.Contains("43", StringComparison.Ordinal)), "removed");
        Assert.IsFalse((await settings.GetEnvironmentAsync(user)).Any(v => v.Name == "MY_VAR"));

        // S goes on to the machine's environment.
        await _app.PressAsync("s");
        await _app.WaitForTextAsync("SANDBOX_MACHINE");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Contacts_RefusesABadEmail_AddsTheContact_FiltersIt_AndDeletesAfterY()
    {
        var store = _app.GetRequiredService<iTerminal.Presentation.Model.Contacts.ContactStore>();
        foreach (var old in store.Find())
        {
            store.Remove(old.Id);
        }
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+K");
        await _app.WaitForTextAsync("No contacts. Press N to add one.");

        // The email is refused, and the form stays on it until it reads.
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("New contact");
        await _app.TypeAsync("Ada Lovelace");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("not-an-email");
        await _app.PressSequenceAsync("Enter", "Enter", "Enter", "Enter");
        await _app.WaitForTextAsync("is not an email address");
        Assert.IsTrue(_app.Screen.Contains("Tab/Shift+Tab move"), "the form stays open");
        Assert.AreEqual(0, store.Count);
        for (var i = 0; i < "not-an-email".Length; i++)
        {
            await _app.PressAsync("Backspace");
        }
        await _app.TypeAsync("ada@example.test");
        await _app.PressSequenceAsync("Enter", "Enter", "Enter", "Enter");
        await _app.WaitForTextGoneAsync("New contact");
        await _app.WaitForTextAsync("ada@example.test");
        Assert.AreEqual("ada@example.test", store.Find().Single().Email);

        // The filter keeps the contacts that hold its words.
        await _app.TypeAsync("/zzz");
        await _app.WaitForTextAsync("No contact matches");
        await _app.PressSequenceAsync("Backspace", "Backspace", "Backspace");
        await _app.TypeAsync("lovelace");
        await _app.WaitForTextAsync("Filter: lovelace_");

        // D on the list asks; y deletes.
        await _app.PressAsync("Enter");
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete \"Ada Lovelace\"? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("No contact");
        Assert.AreEqual(0, store.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Recipes_PreloadedOnesAreReadOnly_TheFormChecks_SavesAndDeletes()
    {
        var recipes = _app.GetRequiredService<iTerminal.Application.Services.Recipes.IRecipeService>();
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Office", "Recipes");
        await _app.WaitForTextAsync("of them your own.");
        await _app.WaitForTextAsync("Ingredients:");
        await _app.PressAsync("e");
        await _app.WaitForTextAsync("comes with iTerminal and cannot be changed");

        // An empty recipe is refused; a typed one is saved.
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("A new recipe");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("A recipe needs a title.");
        await _app.TypeAsync("Toast");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("Home");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("bread");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("toast it");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextGoneAsync("A new recipe");
        await _app.WaitForTextAsync("Added Toast.");
        await _app.WaitForTextAsync("Toast  (Home)  *");
        await _app.WaitForTextAsync("  - bread");
        await _app.WaitForTextAsync("  1. toast it");
        var saved = (await recipes.GetAllAsync()).Single(recipe => recipe.Title == "Toast");
        CollectionAssert.AreEqual(new[] { "bread" }, saved.Ingredients.ToArray());

        // D asks, y deletes it.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete the recipe Toast? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted Toast.");
        Assert.IsFalse((await recipes.GetAllAsync()).Any(recipe => recipe.Title == "Toast"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Passwords_AreHiddenUntilV_CanBeAddedAndChanged_AndDeletedAfterY()
    {
        var passwords = _app.GetRequiredService<iTerminal.Application.Services.IPasswordManager>();
        foreach (var old in passwords.List())
        {
            passwords.Delete(old.Id);
        }
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+X");
        await _app.WaitForTextAsync("0 saved  ·  unlocked");

        // A password without a title is refused.
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("New password");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Give the password a title");
        await _app.TypeAsync("Router");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("admin");
        await _app.PressSequenceAsync("Tab", "Tab");
        await _app.TypeAsync("hunter2");
        await _app.WaitForTextAsync("Strength: ");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Saved \"Router\".");
        var saved = passwords.List().Single();
        Assert.AreEqual("hunter2", saved.Password);
        Assert.AreEqual("admin", saved.Username);
        Assert.IsFalse(_app.Screen.Contains("hunter2"), "the password is not shown");

        // E opens the entry in the form; Ctrl+R shows its password there, and Ctrl+R hides it again.
        await _app.PressAsync("e");
        await _app.WaitForTextAsync("Change Router");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextAsync("hunter2");
        await _app.PressAsync("Ctrl+R");
        await _app.WaitForTextGoneAsync("hunter2");
        await _app.PressAsync("Escape");
        await _app.WaitForTextAsync("1 saved  ·  unlocked");

        // E changes the title; the password stays.
        await _app.PressAsync("e");
        await _app.WaitForTextAsync("Change Router");
        await _app.TypeAsync("2");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Saved \"Router2\".");
        Assert.AreEqual("hunter2", passwords.List().Single().Password);

        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete \"Router2\"?");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted \"Router2\".");
        Assert.AreEqual(0, passwords.List().Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Workspaces_SavesTheScreen_PutsItBackByNumber_RenamesAndDeletes()
    {
        var workspaces = _app.GetRequiredService<iTerminal.Application.Services.Workspaces.IWorkspaceService>();
        foreach (var old in workspaces.GetAll())
        {
            workspaces.Delete(old.Name);
        }
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F2");
        await _app.WaitForTextAsync("No workspaces yet");

        // S saves the screen under the typed name.
        await _app.PressAsync("s");
        await _app.WaitForTextAsync("Save the screen as a workspace:");
        await _app.TypeAsync("Home");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Saved 'Home'.");
        await _app.WaitForTextAsync("●  1 Home");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Workspaces ");

        // The panel moves into docs; 1 puts the saved screen back.
        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Ctrl+Shift+F2");
        await _app.WaitForTextAsync("○  1 Home");
        await _app.PressAsync("1");
        await _app.WaitForTextAsync("Workspace 'Home'");
        await _app.WaitForTextGoneAsync("inside.txt");

        await _app.PressAsync("Ctrl+Shift+F2");
        await _app.WaitForTextAsync("●  1 Home");
        await _app.PressAsync("r");
        await _app.WaitForTextAsync("Rename 'Home':");
        await _app.TypeAsync("Home2");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Renamed to 'Home2'.");
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete 'Home2'? y deletes");

        // Any other key keeps the workspace and only withdraws the question: n must not open the save form.
        await _app.PressAsync("n");
        await _app.WaitForTextGoneAsync("Delete 'Home2'? y deletes");
        Assert.IsFalse(_app.Screen.Contains("Save the screen as a workspace:"), "n does not open the save form");
        Assert.AreEqual(1, workspaces.GetAll().Count, "the workspace is kept");

        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete 'Home2'? y deletes");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted 'Home2'.");
        Assert.AreEqual(0, workspaces.GetAll().Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SoftwareUpdates_ListsThem_InstallsOnEnter_AndChecksAgain()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "System", "Software updates");
        await _app.WaitForTextAsync("Fake: 2 update(s) waiting to be installed.");
        await _app.WaitForTextAsync("alpha  1.0 -> 1.1  [main]");

        // Enter installs: the system's own tool asks what it needs to.
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Fake: the system is up to date.");
        await _app.WaitForTextAsync("Installed.");
        Assert.AreEqual(1, _systemUpdates.Installs);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Plugins_AFileThatIsNoPluginFails_WithTheReason()
    {
        var plugins = _app.GetRequiredService<iTerminal.Application.Services.Plugins.IPluginManagerService>();
        Directory.CreateDirectory(plugins.Folder);
        var junk = Path.Combine(plugins.Folder, "junk.dll");
        File.WriteAllText(junk, "not an assembly");
        try
        {
            await _app.WaitForTextAsync("notes.txt");
            await ChooseAsync("Tools", "System", "Plugin manager");
            await _app.WaitForTextAsync("[ ] junk.dll");
            await _app.WaitForTextAsync("not loaded");
            await _app.PressAsync("Spacebar");
            await _app.WaitForTextAsync("junk.dll                       failed");
        }
        finally
        {
            File.Delete(junk);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NetworkTools_NeedsATarget_ThenShowsTheToolsOutput()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Network", "Network tools");
        await _app.WaitForTextAsync("Send echo requests to a host");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Type a host name or an address first.");
        // The tool box has the focus, so Tab goes on to the target.
        await _app.PressAsync("Tab");
        await _app.TypeAsync("example.test");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Pinging example.test with 4 echo requests:");
        await _app.WaitForTextAsync("Finished.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Benchmark_ScoresTheProbes_OnEnter()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+B");
        await _app.WaitForTextAsync("Enter starts the benchmark.");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Finished. Enter runs it again.");
        await _app.WaitForTextAsync("Overall score  2,000");
        await _app.WaitForTextAsync("Fake probe");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EditMetadata_WritesAPngsText_AfterCheckingItIsReadable()
    {
        var path = Path.Combine(_root, "dot.png");
        File.WriteAllBytes(path, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync("dot.png");

        // Rows: .., docs/, dot.png, notes.txt.
        await _app.PressAsync("Home");
        await _app.PressSequenceAsync("Down", "Down");
        await _app.WaitForTextAsync("dot.png  ");
        await RunCommandAsync("Edit metadata");
        await _app.WaitForTextAsync("Image text");
        await _app.TypeAsync("A single dot");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Image text");
        var written = iTerminal.Application.Services.Images.ImageMetadataEdit.From(iTerminal.Application.Services.Images.ImageInfoReader.ReadFile(path));
        Assert.AreEqual("A single dot", written.Description);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EditMetadata_RefusesABadYear_AndWritesTheTags()
    {
        var path = Path.Combine(_root, "song.mp3");
        File.WriteAllBytes(path, [.. Enumerable.Range(0, 300).Select(i => (byte)(i * 7 + 3))]);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Enter", "Backspace");
        await _app.WaitForTextAsync("song.mp3");
        await _app.PressAsync("End");
        await _app.WaitForTextAsync("song.mp3  ");
        await RunCommandAsync("Edit metadata");
        await _app.WaitForTextAsync("Tags — song.mp3");
        await _app.TypeAsync("Morning");
        await _app.PressSequenceAsync("Tab", "Tab", "Tab");
        await _app.TypeAsync("20");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The year is four digits, or blank.");
        await _app.TypeAsync("26");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Tags — song.mp3");
        var tags = iTerminal.Application.Services.Music.MusicTagReader.ReadAll(path);
        Assert.AreEqual("Morning", tags.Title);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FileTransfer_SharesTheFileUnderTheCursor_UntilTheDialogCloses()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("End");
        await ChooseAsync("Tools", "Network", "File transfer");
        await _app.WaitForTextAsync("http://192.0.2.1:8080/token/");
        await _app.WaitForTextAsync("Requests served: 0");
        CollectionAssert.AreEqual(new[] { Path.Combine(_root, "notes.txt") }, _share.Shared.ToArray());
        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(_ => _share.Stops == 1, "the share stopped");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Print_SendsTheCopies_AndAsksBeforeCancellingAJob()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("End");
        await _app.PressAsync("Ctrl+P");
        await _app.WaitForTextAsync("Printer    Office (default)  [1/1]  idle");
        await _app.WaitForTextAsync("report.pdf");
        await _app.TypeAsync("+");
        await _app.WaitForTextAsync("Copies     2");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Sent.");
        Assert.AreEqual(("Office", Path.Combine(_root, "notes.txt"), 2), _printers.Printed);

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Cancel job 7 (report.pdf)? y cancels it.");
        await _app.PressAsync("n");
        Assert.AreEqual(0, _printers.Cancelled);
        await _app.PressAsync("Delete");
        await _app.PressAsync("y");
        await _app.WaitForTextGoneAsync("report.pdf");
        Assert.AreEqual(7, _printers.Cancelled);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SystemSettings_AsksBeforeChangingAVariable_AndSetsTheTimeZone()
    {
        var settings = _app.GetRequiredService<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>();
        Assert.IsInstanceOfType<iTerminal.Test.SandboxServices.SystemSettings>(settings);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F10");
        await _app.WaitForTextAsync("Computer name  : SANDBOX");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("EDITOR = vim");
        await _app.PressAsync("Insert");
        await _app.TypeAsync("COLOUR=red");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Set COLOUR for User? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("COLOUR = red");

        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("[Test/Zone-A]");
        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("? (y/n)");
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("Nothing was changed.");
        Assert.AreEqual("Test/Zone-A", settings.CurrentTimeZoneId);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AiModels_UsesAModel_DownloadsOne_AndAsksBeforeDeleting()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(80, 30);
        await _app.PressAsync("Ctrl+F2");
        await _app.WaitForTextAsync("alpha");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Active      : alpha");
        await _app.WaitForTextAsync("Session     : 0 (0 user, 0 assistant)  Thinking: No");
        // D on a model the source holds asks for the name of one to download.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Model to download");
        await _app.TypeAsync("beta");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("beta is downloaded.");
        await _app.WaitForTextAsync("beta      ");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Delete alpha from Fake? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("Deleted alpha.");
        CollectionAssert.AreEqual(new[] { "beta" }, _models.Names.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AiModels_AddsAnMcpServer_TestsIt_AndEscGoesBackOneLayer()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(80, 30);
        await _app.PressAsync("Ctrl+F2");
        await _app.WaitForTextAsync("alpha");
        await _app.PressAsync("m");
        await _app.WaitForTextAsync("N server  F skills");
        await _app.PressAsync("n");
        await _app.WaitForTextAsync("Token variable");
        await _app.TypeAsync("files");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("run-files");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("[x] MCP    files");
        await _app.PressAsync("t");
        await _app.WaitForTextAsync("files: connected, 0 tools");

        await _app.PressAsync("a");
        await _app.WaitForTextAsync("Instructions");
        await _app.TypeAsync("helper");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("Helps");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("[x] Agent  helper");

        await _app.PressAsync("l");
        await _app.WaitForTextAsync("[x] sample_tool");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("[ ] sample_tool");
        await _app.PressAsync("Escape");
        await _app.WaitForTextAsync("[x] Agent  helper");
        await _app.PressAsync("Escape");
        await _app.WaitForTextAsync("Model sources");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_GoesDownTheTree_AndKeepsAFavourite()
    {
        await _app.WaitForTextAsync("notes.txt");
        // The selector is 80% of the screen, and its strip of nine pages needs the rows of a taller one.
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        // Ctrl+A adds the folder the panel shows, Ctrl+D asks before it removes the favourite under the cursor.
        await _app.PressAsync("Ctrl+A");
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        await _app.WaitUntilAsync(_ => settings.Get("Favourites")?.Contains(Path.GetFileName(_root), StringComparison.Ordinal) == true, "the favourite is kept");
        await _app.PressAsync("Ctrl+D");
        await _app.WaitForTextAsync("from the favourites? (y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextGoneAsync("from the favourites?");
        Assert.IsFalse(iTerminal.Application.Services.FolderListCodec.Split(settings.Get("Favourites")!).Any(each => each.Length > 0));

        // Favourites, Drives, History, Places, Tree.
        await _app.PressSequenceAsync("Right", "Right", "Right", "Right");
        await _app.WaitForTextAsync("< 4-Folder Tree");
        await _app.WaitForTextAsync("docs/");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("< 4-Folder Tree");
        await _app.WaitForTextAsync("inside.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task KeyMap_RemapsACommand_AndTheOldKeyStopsOpeningIt()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Shift+Alt+F1");
        await Task.Delay(500);
        Assert.IsFalse(_app.Screen.Contains("UTC offset"), "the default key no longer opens the window");

        await _app.PressAsync("Ctrl+Shift+X");
        await _app.WaitForTextAsync("UTC offset");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_CtrlUpAndCtrlDown_MoveAlongThePages_AndPlainArrowsStayInTheList()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");

        // A plain Down goes to the page's own list, a Ctrl+Down to the strip.
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("< 0-Favourites");
        await _app.PressAsync("Ctrl+Down");
        await _app.WaitForTextAsync("< 1-Drives");
        await _app.PressAsync("Ctrl+Down");
        await _app.WaitForTextAsync("< 2-Recent");
        await _app.PressAsync("Ctrl+Up");
        await _app.WaitForTextAsync("< 1-Drives");
        await _app.PressAsync("Ctrl+Up");
        await _app.WaitForTextAsync("< 0-Favourites");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_JumpsToAPage_CompletesAPath_AndGoesWithCtrlG()
    {
        await GoToAsync(Path.Combine(_root, "docs"));
        await _app.WaitForTextAsync("inside.txt");
        await GoToAsync(_root);
        await _app.WaitForTextAsync("notes.txt");
        // The selector is 80% of the screen, and its strip of nine pages needs the rows of a taller one.
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        await _app.PressAsync("Ctrl+6");
        await _app.WaitForTextAsync("< 6-Path");
        await _app.TypeAsync(Path.Combine(_root, "do"));
        await _app.PressAsync("Tab");
        await _app.PressAsync("Ctrl+G");
        await _app.WaitForTextGoneAsync("< 6-Path");
        await _app.WaitForTextAsync("inside.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_PathBox_ShowsItsPlaceholder_AndSuggestsAVisitedFolder()
    {
        await GoToAsync(Path.Combine(_root, "docs"));
        await _app.WaitForTextAsync("inside.txt");
        await GoToAsync(_root);
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        await _app.PressAsync("Ctrl+6");
        await _app.WaitForTextAsync("< 6-Path");
        // The empty box shows the example.
        await _app.WaitForTextAsync("e.g. /home/me, C:\\Users, ssh://host/path");

        // A typed part of a visited folder lists it in a box under the text, as the original's completion list does.
        await _app.TypeAsync(Path.Combine(_root, "do"));
        await _app.WaitUntilAsync(s => s.Lines.Any(l => l.Contains("╔") && l.Contains("╗")), "the suggestion box is drawn");
        await _app.WaitForTextAsync("file://");
        Assert.IsTrue(_app.Screen.Lines.Any(l => l.Contains("║file://", StringComparison.Ordinal)), _app.Screen.Dump());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_DrivesListTheCloudRowsWithTheirReason_AndTheSshBoxShowsItsPlaceholder()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        await _app.PressAsync("Ctrl+Down");
        await _app.WaitForTextAsync("< 1-Drives");
        // The cloud drives that are not signed in are listed, each with the reason.
        await _app.WaitForTextAsync("Cloud sign-in not configured");
        await _app.WaitForTextAsync("Select drive");

        await _app.PressAsync("Ctrl+5");
        await _app.WaitForTextAsync("< 5-SSH");
        await _app.WaitForTextAsync("user@host");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_RecentAndPlaces_ShowTheFolderNamesAndThePlacesOfTheApp()
    {
        await GoToAsync(Path.Combine(_root, "docs"));
        await _app.WaitForTextAsync("inside.txt");
        await GoToAsync(_root);
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");

        // Recent: each visited folder is its name, two spaces, then its path.
        await _app.PressAsync("Ctrl+Down");
        await _app.PressAsync("Ctrl+Down");
        await _app.WaitForTextAsync("< 2-Recent");
        await _app.WaitForTextAsync(Path.GetFileName(_root) + "  " + _root);

        // Places: the operating system's folders with their names, then the app's own drives.
        await _app.PressAsync("Ctrl+Down");
        await _app.WaitForTextAsync("< 3-Places");
        await _app.WaitForTextAsync("musiccatalog://");
        await _app.WaitForTextAsync("memdrive://");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_FtpPage_OffersNewServer_AndNOpensTheForm()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        await _app.PressAsync("Ctrl+8");
        await _app.WaitForTextAsync("< 8-FTP/SFTP");
        await _app.WaitForTextAsync("No FTP or SFTP servers are saved. Press N to add one.");
        // The page's two buttons: Select folder, then New server.
        await _app.WaitForTextAsync("Select folder");
        await _app.WaitForTextAsync("New server…");

        await _app.PressAsync("N");
        await _app.WaitUntilAsync(() => _app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.ConnectionFormDialog, "the add-a-server form");
        await _app.PressAsync("Escape");
        await _app.WaitUntilAsync(() => _app.FocusedModal is iTerminal.Presentation.Xaml.Dialogs.FolderSelectorDialog, "back on the selector");
    }

    /// <summary>The dialogs that had no hints of their own name their keys on the key bar, as the other dialogs do.</summary>
    [Timeout(60_000)]
    [TestMethod]
    [DataRow("Timers", "Space:Start or pause")]
    [DataRow("Alarms", "Space:Turn the alarm on or off")]
    [DataRow("World clock", "V:Switch the face")]
    public async Task KeyBar_NamesTheKeysOfADialogThatHadNone(string tool, string hint)
    {
        await _app.ResizeAsync(140, 40);
        await OpenToolAsync(tool);
        await _app.WaitForTextAsync(hint);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Watch_HasItsFourTabs_InTheFrameAt140x40_AsTheOriginal()
    {
        // The Watch dialog has no key: it is run by name, and its frame is the 140 by 40 screen's.
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(140, 40);
        await RunCommandAsync("Watch");
        await _app.WaitForTextAsync("< World clock >");
        Assert.IsTrue(_app.Screen.Lines.Any(line => line.Contains("═ Watch ═", StringComparison.Ordinal)), "the Watch frame is drawn");
        Assert.IsTrue(_app.Screen.Contains("│ Alarm │ Stopwatch │"), "the four tabs, in the original's order");

        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("< Alarm >");
        await _app.WaitForTextAsync("No alarm is set");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("< Stopwatch >");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("< Timers >");
        await _app.WaitForTextAsync("No timers. Press N");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Bluetooth_ConnectsTheSandboxDevice_AndAsksBeforeForgettingIt()
    {
        Assert.IsInstanceOfType<iTerminal.Test.SandboxServices.Bluetooth>(_app.GetRequiredService<iTerminal.Application.Services.Bluetooth.IBluetoothService>());
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+J");
        await _app.WaitForTextAsync("Sandbox Headphones");
        await _app.TypeAsync("c");
        await _app.WaitForTextAsync("Connected to Sandbox Headphones.");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Remove \"Sandbox Headphones\" from this computer? (y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Removed Sandbox Headphones.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UsersAndGroups_AddsAUser_AndAsksBeforeDeletingOne()
    {
        var accounts = _app.GetRequiredService<iTerminal.Test.SandboxServices.SystemSettings.UsersAndGroups>();
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "System", "User and group manager");
        await _app.WaitForTextAsync("Sandbox User");
        // One prompt each for the user name, the full name and the password.
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("║ User name");
        await _app.TypeAsync("ann");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("║ Full name");
        await _app.TypeAsync("Ann Example");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("║ Password");
        await _app.TypeAsync("secret-1");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(() => accounts.HasUser("ann"), "the user is created");
        await _app.WaitForTextAsync("2 of 2 shown");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Delete user \"sandbox-user\"?");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Delete user");
        Assert.IsTrue(accounts.HasUser("ann"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Calendar_AddsAMeetingOnTheNextDay_AndAsksBeforeDeletingIt()
    {
        var store = _app.GetRequiredService<iTerminal.Presentation.Model.Calendar.MeetingStore>();
        var tomorrow = DateOnly.FromDateTime(_app.GetRequiredService<iConsole.Services.IDateTimeProviderService>().Now).AddDays(1);
        await _app.WaitForTextAsync("notes.txt");
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+D");
        await _app.WaitForTextAsync("Mo Tu We Th");
        await _app.PressAsync("Right");
        await _app.TypeAsync("n");
        await _app.TypeAsync("nonsense");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Type a start time and a title");
        await _app.PressAsync("Escape");
        await _app.TypeAsync("n");
        await _app.TypeAsync("14:30 45 Standup");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("14:30–15:15  Standup");
        Assert.AreEqual("Standup", store.On(tomorrow).Single().Title);

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Delete \"Standup\"? (y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextGoneAsync("14:30–15:15");
        Assert.AreEqual(0, store.On(tomorrow).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Packages_SearchesAndInstalls_OnlyAfterAYes()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Alt+F8");
        await _app.ResizeAsync(140, 40);
        await _app.WaitForTextAsync("FakePM");
        await _app.WaitForTextAsync("2.45.0 -> 2.46.0");
        await _app.TypeAsync("s");
        await _app.TypeAsync("Python");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Python Launcher");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Install Python 3.12 (Python.Python.3.12)?  y:yes  any other key:no");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Done.");
        await _app.WaitForTextAsync("FakePM");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Torrents_AddsAMagnet_PausesIt_AndAsksBeforeRemoving()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+F1");
        await _app.WaitForTextAsync("BitTorrent");
        await _app.WaitForTextAsync("No torrents yet");
        await _app.TypeAsync("a");
        await _app.TypeAsync("magnet:?xt=urn:btih:abc");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Added.");
        await _app.WaitForTextAsync("debian.iso");
        await _app.PressAsync("Spacebar");
        await _app.WaitForTextAsync("Paused \"debian.iso\".");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("y keeps the downloaded files, w deletes them too");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Removed \"debian.iso\".");
        Assert.IsFalse(_swarm.DeletedData);
        Assert.AreEqual(0, _swarm.Snapshot().Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Scan_FromTheFeeder_SavesBothPagesInThePanelsFolder()
    {
        Assert.IsInstanceOfType<iTerminal.Test.SandboxServices.Scanning>(_app.GetRequiredService<iTerminal.Application.Services.Scanning.IScanService>());
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+I");
        await _app.WaitForTextAsync("Choose a scanner and press Enter to scan.");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Feeder (all pages)");
        await _app.TypeAsync("s");
        await _app.WaitForTextAsync("Page 1 of 2");
        await _app.TypeAsync("w");
        await _app.WaitForTextAsync("Saved to ");
        Assert.AreEqual(2, Directory.GetFiles(_root, "scan-*.png").Length);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task GitSync_DeletesAMergedBranch_OnlyAfterAYes()
    {
        // A repository of the test's own, with a branch that is already in main.
        static void Git(string folder, params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in (string[])["-c", "user.name=t", "-c", "user.email=t@example.test", "-c", "commit.gpgsign=false", .. arguments])
            {
                start.ArgumentList.Add(argument);
            }
            using var process = System.Diagnostics.Process.Start(start)!;
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, process.StandardError.ReadToEnd());
        }
        Git(_root, "init", "-b", "main");
        Git(_root, "commit", "--allow-empty", "-m", "first");
        Git(_root, "branch", "done-work");

        await _app.WaitForTextAsync("notes.txt");
        // The box opens maximized, so its list needs the screen's rows: the branch lists are below the header.
        await _app.ResizeAsync(100, 40);
        await _app.PressAsync("Ctrl+Shift+G");
        await _app.WaitForTextAsync("done-work  (merged)");
        await _app.PressAsync("Alt+C");
        await _app.WaitForTextAsync("Delete 1 local branch(es) merged into main? (y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Cancelled.");
        await _app.PressAsync("Alt+C");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Deleted 1 merged branch(es).");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The branch has no upstream branch");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RemoteConnections_SavesAnSmbAndAnS3Site()
    {
        var connections = _app.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>();
        await _app.WaitForTextAsync("notes.txt");
        // The form's thirteen rows need more than the suite's usual 14-row screen.
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Alt+F2");
        await _app.WaitForTextAsync("B browse files  N new");

        await _app.TypeAsync("n");
        await _app.TypeAsync("Nas");
        await _app.PressAsync("Tab");
        // From SSH to SMB, the sixth segment.
        for (var i = 0; i < 5; i++)
        {
            await _app.PressAsync("Right");
        }
        await _app.PressAsync("Tab");
        await _app.TypeAsync("nas.example.test");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("needs a share name");
        // The refusal puts the cursor in the Folder field.
        await _app.TypeAsync("media");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(_ => connections.GetAll().Count == 1, "SMB saved");
        Assert.AreEqual("smb://nas.example.test/media/", connections.GetAll()[0].DriveUrl);

        await _app.TypeAsync("n");
        await _app.TypeAsync("Backups");
        await _app.PressAsync("Tab");
        for (var i = 0; i < 6; i++)
        {
            await _app.PressAsync("Right");
        }
        await _app.PressAsync("Tab");
        // The endpoint stays empty (Amazon); the port is disabled, so the next field is the user.
        await _app.PressAsync("Tab");
        await _app.TypeAsync("AKIAEXAMPLE");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("secret access key");
        await _app.TypeAsync("not-a-real-secret");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(_ => connections.GetAll().Count == 2, "S3 saved");
        var s3 = connections.GetAll().Single(c => c.Name == "Backups");
        Assert.AreEqual("s3://AKIAEXAMPLE@/", s3.DriveUrl);
        Assert.IsTrue(s3.HasSavedCredential);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Connections_AddsOne_ConnectsOnTheSandboxShell_AndAsksBeforeRemoving()
    {
        var shell = _app.GetRequiredService<iTerminal.Test.SandboxServices.Shell>();
        var connections = _app.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Alt+F2");
        await _app.WaitForTextAsync("B browse files  N new");
        await _app.TypeAsync("n");
        await _app.TypeAsync("Build box");
        // Past the Type segments to the host.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("build.example.test");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Build box");
        await _app.WaitUntilAsync(_ => connections.GetAll().Count == 1, "saved");

        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(_ => shell.IsRunning, "the shell has the terminal");
        StringAssert.Contains(shell.LastLaunch!.Location, "build.example.test");
        shell.Exit();
        await _app.WaitForTextAsync("Session with Build box ended");

        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("Delete \"Build box\"? Press y");

        // Only y deletes: a second d asks again and the connection stays, as the hint on the dialog says.
        await _app.PressAsync("d");
        await _app.WaitForTextAsync("Delete \"Build box\"? Press y");
        Assert.AreEqual(1, connections.GetAll().Count, "d does not delete");

        await _app.TypeAsync("y");
        await _app.WaitUntilAsync(_ => connections.GetAll().Count == 0, "removed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Games_TicTacToe_PlaysAMove_AndAsksBeforeStartingOver()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Games", "Tic-Tac-Toe");
        await _app.WaitForTextAsync("against the computer");
        await _app.WaitForTextAsync("X to move.");
        await _app.PressAsync("Enter");
        // The computer answers, and it is X's turn again with a game on.
        await _app.WaitUntilAsync(snapshot => _app.Screen.Contains("O") && _app.Screen.Contains("X to move."), "the computer has answered");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("(y/n)");
        // Esc answers the question and leaves the window open.
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("(y/n)");
        await _app.WaitForTextAsync("against the computer");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("(y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextGoneAsync("(y/n)");
        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("two players");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Games_AGameIsKeptWhenItsWindowCloses()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Games", "Tic-Tac-Toe");
        await _app.WaitForTextAsync("against the computer");
        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("two players");
        await _app.PressSequenceAsync("Enter", "Escape");
        await _app.WaitForTextGoneAsync("two players");

        await ChooseAsync("Tools", "Games", "Tic-Tac-Toe");

        await _app.WaitForTextAsync("two players");
        await _app.WaitForTextAsync("O to move.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Games_Chess_DrawsItsBoard()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Games", "Chess");
        await _app.WaitForTextAsync("against the computer");
        await _app.PressSequenceAsync("Up", "Enter", "Escape");
        await _app.WaitForTextGoneAsync("against the computer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task VoiceRecorder_RecordsFromTheSandboxMicrophone_AndEscDiscards()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Media", "Voice recorder");
        await _app.WaitForTextAsync("Enter starts recording.");
        await _app.TypeAsync("t");
        await _app.WaitForTextAsync("AI transcription: off");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Recording 00:0");
        await _app.PressAsync("Escape");
        await _app.WaitForTextAsync("Recording discarded.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Documents_SearchesTheText_AndShowsTheFilesFolder()
    {
        var library = _app.GetRequiredService<iTerminal.Application.Services.Documents.IDocumentLibraryService>();
        StringAssert.StartsWith(library.DocumentsFolder, _sandbox);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Alt+F3");
        await _app.WaitForTextAsync("garden.txt");
        await _app.TypeAsync("tomatoes");
        await _app.WaitForTextAsync("Water the");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Documents");
        await _app.WaitForTextAsync("documents");
    }

    /// <summary>Writes the file into the left panel's folder, lists it again and presses F3 on it.</summary>
    private async Task ViewNewFileAsync(string name, Action<string> write)
    {
        await _app.WaitForTextAsync("notes.txt");
        var folder = System.IO.Path.Combine(_root, "media");
        Directory.CreateDirectory(folder);
        write(System.IO.Path.Combine(folder, name));
        var screen = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        screen.ViewModel.OpenUrl(screen.ActiveSide, new iConsole.Data.Url(folder + System.IO.Path.DirectorySeparatorChar));
        await _app.WaitForTextAsync(name.Length > 10 ? name[..10] : name);
        await _app.PressSequenceAsync("Down", "F3");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Picture_IsDrawn_AndTellsAboutItself()
    {
        RequireFfmpegForPictures();
        await ViewNewFileAsync("dot.png", path =>
        {
            using var bitmap = new SkiaSharp.SKBitmap(8, 8);
            bitmap.Erase(SkiaSharp.SKColors.White);
            using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(path, data.ToArray());
        });
        // A white picture is drawn with the densest characters of the ramp.
        await _app.WaitForTextAsync("$$$$");
        await _app.WaitForTextAsync("dot.png  8×8");
        await _app.TypeAsync("i");
        await _app.WaitForTextGoneAsync("$$$$");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Esc close");
    }

    private static void WritePicture(string path, SkiaSharp.SKEncodedImageFormat format)
    {
        using var bitmap = new SkiaSharp.SKBitmap(8, 8);
        bitmap.Erase(SkiaSharp.SKColors.White);
        using var data = bitmap.Encode(format, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Picture_MetadataIsEdited_IntoTheFile()
    {
        RequireFfmpegForPictures();
        await ViewNewFileAsync("dot.jpg", path => WritePicture(path, SkiaSharp.SKEncodedImageFormat.Jpeg));
        await _app.WaitForTextAsync("dot.jpg  8×8");
        await _app.TypeAsync("e");
        await _app.WaitForTextAsync("Copyright");
        await _app.TypeAsync("a white square");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Copyright");
        var file = System.IO.Path.Combine(_root, "media", "dot.jpg");
        Assert.IsTrue(iTerminal.Application.Services.Images.ImageInfoReader.ReadFile(file).Any(field => field.Value.Contains("a white square")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Picture_IsASixelBitmap_OnATerminalThatDrawsThem()
    {
        RequireFfmpegForPictures();
        var before = iConsole.Graphics.TerminalGraphics.Current;
        iConsole.Graphics.TerminalGraphics.Current = new iConsole.Graphics.TerminalGraphics(isSixelSupported: true);
        try
        {
            var overlay = _app.GetRequiredService<iConsole.Graphics.SixelOverlay>();
            await ViewNewFileAsync("dot.png", path => WritePicture(path, SkiaSharp.SKEncodedImageFormat.Png));
            await _app.WaitUntilAsync(_ => overlay.Current is { Data.Length: > 0 }, "the bitmap is placed");
            await _app.PressAsync("Escape");
            await _app.WaitUntilAsync(_ => overlay.Current is null, "the bitmap is taken down");
        }
        finally
        {
            iConsole.Graphics.TerminalGraphics.Current = before;
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Music_ShowsTheFile_AndDoesNotStopWhatItIsNotPlaying()
    {
        await ViewNewFileAsync("tone.wav", path =>
        {
            using var writer = new BinaryWriter(File.Create(path));
            const int bytes = 8000 * 2;
            writer.Write("RIFF"u8);
            writer.Write(36 + bytes);
            writer.Write("WAVEfmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(8000);
            writer.Write(16000);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(bytes);
            writer.Write(new byte[bytes]);
        });
        // The status, then the progress line with the length of the file at its end.
        await _app.WaitForTextAsync("Stopped  volume");
        await _app.WaitForTextAsync(" 00:01");
        await _app.TypeAsync("s");
        await _app.WaitForTextAsync("This file is not playing.");
    }

    /// <summary>
    /// A PNG or JPEG is decoded through ffmpeg (only the SVG, icon, PSD and raw decoders are built in), so these tests need it on the PATH.
    /// Without it the viewer shows the picture area empty, which is a gap of its own, not what these tests check.
    /// </summary>
    private void RequireFfmpegForPictures()
    {
        if (!_app.GetRequiredService<iTerminal.Application.Media.Video.FfmpegVideoDecoderFactory>().IsAvailable)
        {
            Assert.Inconclusive("ffmpeg is not installed.");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Video_PlaysAFile()
    {
        if (!_app.GetRequiredService<iTerminal.Application.Media.Video.FfmpegVideoDecoderFactory>().IsAvailable)
        {
            Assert.Inconclusive("ffmpeg is not installed.");
        }
        await ViewNewFileAsync("clip.mp4", path =>
        {
            using var ffmpeg = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ffmpeg",
                ["-loglevel", "quiet", "-f", "lavfi", "-i", "color=white:size=32x32:duration=2", "-pix_fmt", "yuv420p", path]))!;
            ffmpeg.WaitForExit();
        });
        // The progress line is "elapsed bar total" when the window is wide enough (ProgressText.Line).
        await _app.WaitForTextAsync("00:02");
        // The buttons under the picture do what the keys do.
        await _app.ClickAsync("Stop");
        await _app.WaitForTextAsync("clip.mp4  Stopped");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Git_StagesCommitsAndBranches_AndDiscardsOnlyAfterAYes()
    {
        var folder = System.IO.Path.Combine(_root, "repository");
        Directory.CreateDirectory(folder);
        string Git(params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }
            using var process = System.Diagnostics.Process.Start(start)!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, process.StandardError.ReadToEnd());
            return output;
        }
        Git("init", "-b", "main");
        Git("config", "user.name", "t");
        Git("config", "user.email", "t@example.test");
        Git("config", "commit.gpgsign", "false");
        File.WriteAllText(System.IO.Path.Combine(folder, "new.txt"), "hello\n");

        await _app.WaitForTextAsync("notes.txt");
        var screen = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        screen.ViewModel.OpenUrl(screen.ActiveSide, new iConsole.Data.Url(folder + System.IO.Path.DirectorySeparatorChar));
        await _app.WaitForTextAsync("new.txt");

        await _app.PressAsync("Ctrl+G");
        await _app.WaitForTextAsync("Unstaged (1)");
        await _app.WaitForTextAsync("? new.txt");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Staged new.txt.");
        await _app.TypeAsync("c");
        await _app.TypeAsync("first commit");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Committed.");
        StringAssert.Contains(Git("log", "--oneline"), "first commit");

        await _app.TypeAsync("n");
        await _app.TypeAsync("side");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Created and checked out side.");

        File.AppendAllText(System.IO.Path.Combine(folder, "new.txt"), "more\n");
        await _app.TypeAsync("r");
        await _app.WaitForTextAsync("M new.txt");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Discard the changes of new.txt? (y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Cancelled.");
        StringAssert.Contains(File.ReadAllText(System.IO.Path.Combine(folder, "new.txt")), "more");
        await _app.TypeAsync("d");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("Discarded new.txt.");
        await _app.PressSequenceAsync("Tab", "Tab");
        await _app.WaitForTextAsync("upstream: (none)");
        Assert.IsFalse(File.ReadAllText(System.IO.Path.Combine(folder, "new.txt")).Contains("more", StringComparison.Ordinal));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Git_DetailPaneTakesTheFocus_AndTheHelpListsTheKeys()
    {
        var folder = System.IO.Path.Combine(_root, "repository");
        Directory.CreateDirectory(folder);
        void Git(params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo("git") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }
            using var process = System.Diagnostics.Process.Start(start)!;
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.AreEqual(0, process.ExitCode, process.StandardError.ReadToEnd());
        }
        Git("init", "-b", "main");
        Git("config", "user.name", "t");
        Git("config", "user.email", "t@example.test");
        Git("config", "commit.gpgsign", "false");
        File.WriteAllText(System.IO.Path.Combine(folder, "a.txt"), "one\n");
        Git("add", "a.txt");
        Git("commit", "-m", "first commit");
        File.WriteAllText(System.IO.Path.Combine(folder, "a.txt"), "two\n");

        await _app.WaitForTextAsync("notes.txt");
        var screen = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        screen.ViewModel.OpenUrl(screen.ActiveSide, new iConsole.Data.Url(folder + System.IO.Path.DirectorySeparatorChar));
        await _app.WaitForTextAsync("a.txt");

        await _app.PressAsync("Ctrl+G");
        await _app.WaitForTextAsync("Unstaged (1)");
        // Tab goes through the five lists and then the details pane, which takes the focus and its own footer.
        await _app.PressSequenceAsync("Tab", "Tab", "Tab", "Tab", "Tab");
        await _app.WaitForTextAsync("Up/Dn:scroll  Home/End:top/bottom");
        // The ? help is the Git key rows, not the framework's help. Esc closes the help and leaves the dialog open.
        await _app.TypeAsync("?");
        await _app.WaitForTextAsync("Git — keys");
        await _app.WaitForTextAsync("Any other key closes this help.");
        await _app.PressAsync("Esc");
        await _app.WaitForTextGoneAsync("Git — keys");
        await _app.WaitForTextAsync("Unstaged (1)");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Mail_SetsUpAnAccount_ReadsReplies_AndDeletesOnlyAfterAYes()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+W");
        await _app.WaitForTextAsync("Set up an account");
        await _app.WaitForTextAsync("Incoming (POP3)");
        await _app.TypeAsync("Work");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("pop.example.test");
        await _app.PressSequenceAsync("Tab", "Tab", "Tab");
        await _app.TypeAsync("smtp.example.test");
        await _app.PressAsync("Ctrl+S");

        // The sandbox's inbox: nothing leaves the machine.
        await _app.WaitForTextAsync("Welcome");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("R reply");
        await _app.TypeAsync("r");
        await _app.WaitForTextAsync("Re: Welcome");
        await _app.TypeAsync("Thank you.");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Sent to ");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Press D again to delete");
        var saved = _app.GetRequiredService<iTerminal.Application.Services.Mail.MailAccountStore>().Accounts.Single();
        Assert.AreEqual("smtp.example.test", saved.SmtpHost);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Browser_OpensAnAddress_FollowsALink_GoesBack_AndBookmarks()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+S");
        // The sandbox's web: every page is made up from the address asked for.
        await _app.WaitForTextAsync("Web Browser");
        await _app.PressAsync("Ctrl+L");
        await _app.PressSequenceAsync("Ctrl+A", "Delete");
        await _app.TypeAsync("https://example.test/start");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("You asked for https://example.test/start");
        await _app.PressSequenceAsync("Tab", "Enter");
        await _app.WaitForTextAsync("You asked for https://example.test/next");
        await _app.PressAsync("Backspace");
        await _app.WaitForTextAsync("You asked for https://example.test/start");
        await _app.PressAsync("Ctrl+D");
        await _app.WaitForTextAsync("Bookmarked.");
        Assert.AreEqual("https://example.test/start", _app.GetRequiredService<iTerminal.Application.Services.Web.WebBrowserStore>().Bookmarks.Single().Url);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Csv_ShowsColumns()
    {
        await ViewNewFileAsync("people.csv", path => File.WriteAllText(path, "name,city\nAda,London\nGrace,Arlington\n"));
        await _app.WaitForTextAsync("Ada   │ London");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Esc close");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Json_IsIndented_AndItsSourceIsASectionAway()
    {
        await ViewNewFileAsync("data.json", path => File.WriteAllText(path, "{\"answer\":[1,2]}"));
        await _app.WaitForTextAsync("Formatted  (1/2)");
        await _app.WaitForTextAsync("\"answer\": [");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("{\"answer\":[1,2]}");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Sqlite_HasASectionForEachTable()
    {
        await ViewNewFileAsync("shop.db", path =>
        {
            using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE fruit(name TEXT); INSERT INTO fruit VALUES ('quince'); CREATE TABLE tools(name TEXT); INSERT INTO tools VALUES ('spade');";
            command.ExecuteNonQuery();
        });
        await _app.WaitForTextAsync("fruit  (1/2)");
        await _app.WaitForTextAsync("quince");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("spade");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Viewer_Executable_IsSummarised()
    {
        await ViewNewFileAsync("library.dll", path => File.Copy(typeof(MainScreen).Assembly.Location, path));
        await _app.WaitForTextAsync("Summary  (1/4)");
        await _app.WaitForTextAsync(".NET:         yes");
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("example.csv")]
    [DataRow("example.tsv")]
    [DataRow("example.dbf")]
    [DataRow("example.db")]
    [DataRow("example.json")]
    [DataRow("example.yaml")]
    [DataRow("example.toml")]
    [DataRow("example.xml")]
    [DataRow("example.md")]
    [DataRow("example.har")]
    [DataRow("example.xps")]
    [DataRow("example.parquet")]
    [DataRow("example.h5")]
    [DataRow("example.dll")]
    public async Task Viewer_Format_ReadsTheSampleFile(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(System.IO.Path.Combine(directory.FullName, "iTerminal.slnx")))
        {
            directory = directory.Parent!;
        }
        await ViewNewFileAsync(name, path => File.Copy(System.IO.Path.Combine(directory.FullName, "Test", "FileTypes", name), path));
        // The first section's heading, once it has been read, and something under it.
        await _app.WaitUntilAsync(snapshot => _app.Screen.Contains("(1/") && !_app.Screen.Contains("reading…"), "the first section is shown");
        Assert.IsFalse(_app.Screen.Contains("could not be read"), name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FolderSelector_ServersPage_AddsAServer_AndNetworkPageOffersTheBrowser()
    {
        await _app.WaitForTextAsync("notes.txt");
        // The selector is 80% of the screen, and its strip of nine pages needs the rows of a taller one.
        await _app.ResizeAsync(100, 30);
        await _app.PressAsync("Ctrl+F1");
        await _app.WaitForTextAsync("< 0-Favourites");
        // Left of the first page are the last ones.
        await _app.PressAsync("Left");
        await _app.WaitForTextAsync("< 8-FTP/SFTP");
        await _app.PressAsync("Left");
        await _app.WaitForTextAsync("Browse the network…");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("< 8-FTP/SFTP");
        await _app.PressAsync("Insert");
        await _app.WaitForTextAsync("Protocol");
        await _app.TypeAsync("Backup");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("backup.example.test");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Backup  ");
        var saved = _app.GetRequiredService<iTerminal.Application.Services.Remote.IRemoteConnectionService>().GetAll();
        Assert.AreEqual("backup.example.test", saved.Single(each => each.Name == "Backup").Host);
        await _app.PressAsync("Left");
        await _app.WaitForTextAsync("Browse the network…");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SecurityPermissions_Owner_IsLeftAloneWhenUnchanged()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressSequenceAsync("Down", "Down");
        await RunCommandAsync("Permissions");
        await _app.WaitForTextAsync("SANDBOX\\Users");
        await _app.TypeAsync("o");
        await _app.WaitForTextAsync("Type the new owner.");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("The owner is unchanged.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AiBar_AppearsWithAModel_AndAnswersAQuestion()
    {
        await _app.WaitForTextAsync("notes.txt");
        Assert.IsFalse(_app.Screen.Contains("[test-model]"));
        var screen = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        screen.ViewModel.Chat.ModelInfo = "test-model";
        // The model's server comes up after the application: the bar asks again and appears.
        ((FakeChat)_app.GetRequiredService<iTerminal.Application.AI.IAiChatService>()).ServerRuns = true;
        await _app.WaitForTextAsync("AI  [test-model]>");
        await _app.ClickAsync("[test-model]");
        await _app.TypeAsync("why");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("You asked: why");
        await _app.PressAsync("Up");
        await _app.WaitUntilAsync(_ => screen.ViewModel.AiInput == "why", "the earlier question is back");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FormatViewer_FindsAText_AndTheNextOne()
    {
        await ViewNewFileAsync("towns.csv", path => File.WriteAllLines(path,
            ["town", .. Enumerable.Range(1, 40).Select(i => i is 25 or 35 ? $"needle{i}" : $"row{i}")]));
        await _app.WaitForTextAsync("row1");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Text");
        await _app.TypeAsync("needle");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("needle25");
        await _app.WaitForTextGoneAsync("row24");
        await _app.PressAsync("F3");
        await _app.WaitForTextGoneAsync("needle25");
        await _app.WaitForTextAsync("needle35");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FormatViewer_ExportsATable_ToANewFileOnly_AndFoldsATree()
    {
        await ViewNewFileAsync("people.csv", path => File.WriteAllText(path, "name,city\nAda,London\n"));
        await _app.WaitForTextAsync("Ada");
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("people-export.csv");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Written to people-export.csv.");
        var written = System.IO.Path.Combine(_root, "media", "people-export.csv");
        StringAssert.Contains(File.ReadAllText(written), "Ada,London");
        // The same name again: the file is left as it is.
        File.WriteAllText(written, "kept");
        await _app.PressAsync("F2");
        await _app.WaitForTextAsync("Export as");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(screen => screen.Contains("exists"), "the existing file is reported");
        Assert.AreEqual("kept", File.ReadAllText(written));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task FormatViewer_FoldsDeeperLevels()
    {
        await ViewNewFileAsync("tree.json", path => File.WriteAllText(path, "{\"outer\":{\"inner\":42}}"));
        await _app.WaitForTextAsync("\"inner\": 42");
        await _app.PressAsync("-");
        await _app.WaitForTextGoneAsync("\"inner\": 42");
        await _app.WaitForTextAsync("\"outer\"");
        await _app.PressAsync("+");
        await _app.WaitForTextAsync("\"inner\": 42");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_ResizesTheOutput_AndListsTheLanguageServersErrors()
    {
        var server = (iTerminal.Application.DevelopmentStudio.Workloads.Testing.FakeLanguageServer)
            _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.ILanguageServerLauncher>();
        server.Program = "/fake/csharp-ls";
        server.Diagnostics = (_, _) => [iTerminal.Application.DevelopmentStudio.Workloads.Testing.FakeLanguageServer.Diagnostic(0, 0, 1, "CS1002", "; expected")];
        await OpenStudioAsync();
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        await _app.TypeAsync("+");
        await _app.WaitUntilAsync(_ => settings.Get("DevelopmentStudio.Layout")?.Contains("Output") == true, "the size is kept");
        // F8 moves the output beside the lists: a line of the build then stands on a row of the lists.
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Build succeeded.");
        await _app.PressAsync("F8");
        await _app.WaitUntilAsync(screen => screen.Contains("Output:Right") || settings.Get("DevelopmentStudio.Layout")!.Contains("Output:Right"), "the move is kept");
        await _app.WaitUntilAsync(screen => screen.ToString()!.Split('\n').Any(line => line.Contains("Hello") && line.Contains("> dotnet")),
            "the output is beside the lists");
        // F9 puts the lists after the output: the build line then stands before the project's name.
        await _app.PressAsync("F9");
        await _app.WaitUntilAsync(screen => screen.ToString()!.Split('\n').Any(line =>
            line.Contains("> dotnet") && line.IndexOf("> dotnet", StringComparison.Ordinal) < line.LastIndexOf("Hello", StringComparison.Ordinal)),
            "the lists are after the output");
        await _app.PressAsync("F9");
        await _app.WaitUntilAsync(screen => screen.ToString()!.Split('\n').Any(line =>
            line.Contains("Hello") && line.IndexOf("Hello", StringComparison.Ordinal) < line.IndexOf("> dotnet", StringComparison.Ordinal)),
            "the lists are first again");
        // Over to the files, and down from the project file to the source.
        await _app.PressSequenceAsync("Enter", "Down");
        var diagnostics = _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp.CSharpLanguageServer>();
        await _app.WaitUntilAsync(_ => diagnostics.AllDiagnostics().Count > 0, "the server has read a file");
        await _app.TypeAsync("e");
        await _app.WaitForTextAsync("CS1002");
    }

    /// <summary>The studio's model with the real process runner, on a folder of its own inside the test's temporary folder.</summary>
    private iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel RealStudio(string folder) => new(
        _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentWorkspaceScanner>(),
        new iTerminal.Application.DevelopmentStudio.Workloads.Services.DevelopmentProcessRunner(),
        _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.DevelopmentWorkloads>(),
        _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>(),
        _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp.CSharpLanguageServer>(),
        folder, new iTerminal.Application.DevelopmentStudio.Workloads.Services.StartupProjectStore());

    private static async Task SettleAsync(iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel studio, Func<bool> done)
    {
        for (var i = 0; i < 1200; i++)
        {
            studio.Tick(200);
            if (done())
            {
                return;
            }
            await Task.Delay(100);
        }
        Assert.Fail($"Timed out: {studio.Status}\n{string.Join('\n', studio.Output)}");
    }

    [Timeout(180_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Studio_BuildsAndRunsADotNetProgram_AndShowsItsCompileError()
    {
        var folder = System.IO.Path.Combine(_sandbox, "real");
        Directory.CreateDirectory(folder);
        File.WriteAllText(System.IO.Path.Combine(folder, "Real.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>");
        var source = System.IO.Path.Combine(folder, "Program.cs");
        File.WriteAllText(source, "System.Console.WriteLine(\"real program\");");
        using var studio = RealStudio(folder);
        await SettleAsync(studio, () => studio.Project is not null);

        studio.RunProject();
        await SettleAsync(studio, () => !studio.IsBusy);
        Assert.AreEqual("Run succeeded.", studio.Status, string.Join('\n', studio.Output));
        Assert.IsTrue(studio.Output.Contains("real program"));

        File.WriteAllText(source, "int x = ;");
        studio.Build();
        await SettleAsync(studio, () => !studio.IsBusy);
        StringAssert.StartsWith(studio.Status, "Build failed");
        Assert.IsTrue(studio.Errors.Any(error => error.Diagnostic.IsError && WithoutPrivateLink(error.Path) == WithoutPrivateLink(source) && error.Diagnostic.Line == 1),
            string.Join('\n', studio.Output));
    }

    [Timeout(120_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Studio_ProfilesAPythonScript()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("The Python on a Windows path may be the Store's stub.");
        }
        var folder = System.IO.Path.Combine(_sandbox, "real");
        Directory.CreateDirectory(folder);
        File.WriteAllText(System.IO.Path.Combine(folder, "slow.py"), "def add(n):\n    return sum(range(n))\n\nprint(add(100000))\n");
        using var studio = RealStudio(folder);
        await SettleAsync(studio, () => studio.Project is not null);

        studio.Profile();
        await SettleAsync(studio, () => !studio.IsBusy);
        StringAssert.Contains(studio.Status, "functions; most time in", string.Join('\n', studio.Output));
    }

    [Timeout(120_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Worktrees_AreAddedAndRemovedByGit()
    {
        var repository = System.IO.Path.Combine(_sandbox, "repo");
        Directory.CreateDirectory(repository);
        var runner = new iTerminal.Application.DevelopmentStudio.Workloads.Services.DevelopmentProcessRunner();
        foreach (string[] arguments in new string[][]
        {
            ["init", "-q"],
            ["-c", "user.name=Test", "-c", "user.email=test@example.test", "-c", "commit.gpgsign=false", "commit", "-q", "--allow-empty", "-m", "first"],
        })
        {
            Assert.AreEqual(0, await runner.RunAsync(new("git", arguments, repository), _ => { }));
        }
        var model = new iTerminal.Application.DevelopmentStudio.Xaml.Models.WorktreesModel(
            new iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.GitWorktreeService(runner), repository);
        async Task RowsAsync(int count)
        {
            for (var i = 0; i < 600 && model.Rows.Count != count; i++)
            {
                await Task.Delay(100);
                model.Tick();
            }
            Assert.AreEqual(count, model.Rows.Count, model.Status);
        }

        await RowsAsync(1);
        model.Add("real-one");
        await RowsAsync(2);
        var added = model.Rows[1].Worktree.WorktreePath;
        Assert.IsTrue(Directory.Exists(added));
        model.Current = model.Rows[1];
        model.AskRemove();
        model.Answer(true);
        await RowsAsync(1);
        Assert.IsFalse(Directory.Exists(added));
    }

    /// <summary>
    /// A project folder whose .venv is the virtual environment named by ITERMINAL_TEST_PYTHON_VENV, which has debugpy, coverage and ruff.
    /// Without one the test is inconclusive: the suite installs nothing.
    /// </summary>
    private string PythonProject(string script)
    {
        var environment = Environment.GetEnvironmentVariable("ITERMINAL_TEST_PYTHON_VENV");
        if (string.IsNullOrEmpty(environment) || !Directory.Exists(environment))
        {
            Assert.Inconclusive("Set ITERMINAL_TEST_PYTHON_VENV to a virtual environment with debugpy, coverage and ruff.");
        }
        var folder = System.IO.Path.Combine(_sandbox, "python");
        Directory.CreateDirectory(folder);
        Directory.CreateSymbolicLink(System.IO.Path.Combine(folder, ".venv"), environment!);
        File.WriteAllText(System.IO.Path.Combine(folder, "sum.py"), script);
        return folder;
    }

    [Timeout(180_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Debugger_StopsAtABreakpoint_Steps_AndEnds()
    {
        var folder = PythonProject("a = 2\nb = 3\ntotal = a + b\nprint(total)\n");
        using var studio = RealStudio(folder);
        await SettleAsync(studio, () => studio.Project is not null && studio.File is not null);
        var project = studio.Project!.Project;
        var store = _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.BreakpointStore>();
        using var debugger = new iTerminal.Application.DevelopmentStudio.Xaml.Models.DebugModel(project, studio.ToolchainFor(project),
            new iTerminal.Application.DevelopmentStudio.Workloads.Services.DevelopmentProcessRunner(), store,
            new iTerminal.Application.DevelopmentStudio.Xaml.Models.ProcessDebugSessionStarter(), System.IO.Path.Combine(folder, "sum.py"));
        async Task UntilAsync(Func<bool> done)
        {
            for (var i = 0; i < 600; i++)
            {
                debugger.Tick(50);
                if (done())
                {
                    return;
                }
                await Task.Delay(100);
            }
            Assert.Fail($"Timed out: {debugger.Status}\n{string.Join('\n', debugger.Output)}\n{string.Join('\n', debugger.Variables)}");
        }

        await UntilAsync(() => debugger.Source.Count == 4);
        debugger.Current = debugger.Source[2];
        debugger.ToggleBreakpoint();
        debugger.Watch("a * 10 + b");
        debugger.Go();
        await UntilAsync(() => debugger.Status == "Stopped at line 3.");
        Assert.IsTrue(debugger.Variables.Any(line => line.Trim() == "a = 2"), string.Join('\n', debugger.Variables));
        Assert.IsTrue(debugger.Variables.Any(line => line.Trim() == "a * 10 + b = 23"), string.Join('\n', debugger.Variables));
        debugger.StepOver();
        await UntilAsync(() => debugger.Status == "Stopped at line 4.");
        debugger.Go();
        await UntilAsync(() => debugger.Output.Contains("5") && debugger.Status == "The program ended.");
    }

    [Timeout(180_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Studio_MeasuresCoverage_AndAnalyzes()
    {
        var folder = PythonProject("import os\n\n\ndef unused():\n    return 1\n\n\nprint(2)\n");
        using var studio = RealStudio(folder);
        await SettleAsync(studio, () => studio.Project is not null);

        studio.Coverage();
        await SettleAsync(studio, () => !studio.IsBusy);
        StringAssert.StartsWith(studio.Status, "Coverage ", string.Join('\n', studio.Output));
        StringAssert.Contains(studio.Status, "of 4 lines");

        studio.Analyze();
        await SettleAsync(studio, () => !studio.IsBusy);
        Assert.AreEqual("Analysis found problems.", studio.Status, string.Join('\n', studio.Output));
        Assert.IsTrue(studio.Errors.Any(error => error.Diagnostic.Line == 1 && error.Diagnostic.Message.Contains("F401")),
            string.Join('\n', studio.Output));
    }

    [Timeout(240_000)]
    [TestMethod]
    [TestCategory("RealTools")]
    public async Task RealTools_Studio_ShowsTheLanguageServersErrors()
    {
        var launcher = new iTerminal.Application.DevelopmentStudio.Workloads.Services.Lsp.LanguageServerLauncher();
        if (launcher.Locate() is null)
        {
            Assert.Inconclusive("csharp-ls is not on the PATH.");
        }
        var folder = System.IO.Path.Combine(_sandbox, "lsp");
        Directory.CreateDirectory(folder);
        File.WriteAllText(System.IO.Path.Combine(folder, "Real.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>");
        var source = System.IO.Path.Combine(folder, "Program.cs");
        File.WriteAllText(source, "int x = ;");
        await using var server = new iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp.CSharpLanguageServer(launcher);
        using var studio = new iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel(
            _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentWorkspaceScanner>(),
            new iTerminal.Application.DevelopmentStudio.Workloads.Services.DevelopmentProcessRunner(),
            _app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.DevelopmentWorkloads>(),
            _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>(), server, folder,
            new iTerminal.Application.DevelopmentStudio.Workloads.Services.StartupProjectStore());
        await SettleAsync(studio, () => studio.Project is not null);

        studio.Check(source, saved: false);
        await SettleAsync(studio, () => studio.Errors.Any(error => error.Path == source && error.Diagnostic.IsError));
    }

    [TestMethod]
    public async Task Panels_ClipboardPaste_UndoRename_AndCopyPath()
    {
        await PressOnNotesAsync();
        await _app.PressAsync("Ctrl+C");
        await _app.WaitForTextAsync("Copied notes.txt to the clipboard.");

        // Into the other panel, opened on the docs folder.
        await _app.PressAsync("Tab");
        await _app.PressAsync("Down");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Ctrl+V");
        await _app.WaitForTextAsync("Pasted 1 of 1.");
        Assert.AreEqual("root file", File.ReadAllText(System.IO.Path.Combine(_root, "docs", "notes.txt")));

        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+Shift+Insert");
        var clipboard = _app.GetRequiredService<iConsole.Services.ITextClipboardService>();
        await _app.WaitForTextAsync("Copied " + _sandbox);
        StringAssert.StartsWith(await clipboard.GetTextAsync(), _root);
    }

    /// <summary>
    /// The clipboard paste's copy goes through the XAML transfer: the file is copied into the folder the paste names, and the
    /// original stays. The paste runs on its own worker, and its progress window closes when the copy is done.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task Paste_CopiesAFile_IntoTheFolderItNames()
    {
        await _app.WaitForTextAsync("notes.txt");
        var runner = _app.GetRequiredService<iTerminal.Presentation.Services.Clipboard.IFilePasteRunner>();
        Assert.IsInstanceOfType<iTerminal.Presentation.Xaml.Application.XamlFilePasteRunner>(runner);

        var source = Path.Combine(_root, "notes.txt");
        var folder = Path.Combine(_root, "docs");
        // The XAML paste shows its own progress window, so the host control the runner is given is not used.
        await runner.StartAsync(cut: false, host: null!, [new iConsole.Data.Url(source)], [new iConsole.Data.Url(Path.Combine(folder, "notes.txt"))],
            new iConsole.Data.Url(folder));

        await _app.WaitForTextAsync("Pasted 1 of 1.");
        Assert.AreEqual("root file", File.ReadAllText(Path.Combine(folder, "notes.txt")), "The copy is in the folder the paste named.");
        Assert.AreEqual("root file", File.ReadAllText(source), "A copy leaves the original.");
    }

    /// <summary>A paste over an item already at its target asks as copy does: Ctrl+S skips it, and the original is kept.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task Paste_AnItemAlreadyThere_AsksAsCopyDoes_AndSkipKeepsIt()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "notes.txt"), "old");
        await _app.WaitForTextAsync("notes.txt");
        var runner = _app.GetRequiredService<iTerminal.Presentation.Services.Clipboard.IFilePasteRunner>();

        var folder = Path.Combine(_root, "docs");
        await runner.StartAsync(cut: false, host: null!, [new iConsole.Data.Url(Path.Combine(_root, "notes.txt"))],
            [new iConsole.Data.Url(Path.Combine(folder, "notes.txt"))], new iConsole.Data.Url(folder));

        await _app.WaitForTextAsync("File already exists");
        await AnswerConflictAsync("Ctrl+S");
        await _app.WaitForTextAsync("1 already there, skipped.");
        Assert.AreEqual("old", File.ReadAllText(Path.Combine(folder, "notes.txt")), "Skip keeps the file already there.");
    }

    /// <summary>A transfer started while an overwrite question is up opens its progress window later, so the question keeps the keys.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task Paste_WhileAQuestionIsUp_DoesNotCoverItWithItsProgress()
    {
        File.WriteAllText(Path.Combine(_root, "docs", "notes.txt"), "old");
        await _app.WaitForTextAsync("notes.txt");
        var prompts = _app.GetRequiredService<iConsole.Services.IConflictPromptService>();
        var runner = _app.GetRequiredService<iTerminal.Presentation.Services.Clipboard.IFilePasteRunner>();
        var first = prompts.ChooseAsync("Paste", "An earlier question.", CancellationToken.None);
        await _app.WaitForTextAsync("An earlier question.");

        var folder = Path.Combine(_root, "docs");
        await runner.StartAsync(cut: false, host: null!, [new iConsole.Data.Url(Path.Combine(_root, "notes.txt"))],
            [new iConsole.Data.Url(Path.Combine(folder, "notes.txt"))], new iConsole.Data.Url(folder));
        // Long enough for several idle passes, one of which would open the progress window.
        await Task.Delay(500);

        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextGoneAsync("An earlier question.");
        // The answer is handed over just after the question leaves the screen; the wait fails if the key did not answer it.
        await first.WaitAsync(TimeSpan.FromSeconds(10));
        await _app.WaitForTextAsync("File already exists");
        await AnswerConflictAsync("Ctrl+S");
        await _app.WaitForTextAsync("1 already there, skipped.");
    }

    [TestMethod]
    public async Task Panels_UndoRename_GivesTheOldNameBack()
    {
        await PressOnNotesAsync();
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("Rename");
        await _app.TypeAsync("x");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Renamed notes.txt to ");
        await _app.PressAsync("Ctrl+Z");
        await _app.WaitForTextAsync("back to notes.txt.");
        Assert.IsTrue(File.Exists(System.IO.Path.Combine(_root, "notes.txt")));
    }

    [TestMethod]
    public async Task Panels_FolderSize_HiddenFiles_SameFolder_AndZoom()
    {
        File.WriteAllText(System.IO.Path.Combine(_root, ".secret"), "s");
        await _app.PressAsync("Down");
        await _app.PressAsync("Ctrl+Space");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => line.StartsWith("║docs ", StringComparison.Ordinal) && line.Contains("9 B│", StringComparison.Ordinal)), "the folder's size is in its row");

        // Created after the panels listed the folder: off and on again lists it, off once more hides it.
        await _app.PressAsync("Ctrl+Shift+S");
        await _app.WaitForTextAsync("Hidden files are not shown.");
        await _app.PressAsync("Ctrl+Shift+S");
        await _app.WaitForTextAsync(".secret");
        await _app.PressAsync("Ctrl+Shift+S");
        await _app.WaitForTextAsync("Hidden files are not shown.");
        await _app.WaitForTextGoneAsync(".secret");

        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Ctrl+Shift+Z");
        await _app.WaitForTextGoneAsync("notes.txt");
        await _app.PressAsync("Tab");
        await _app.WaitForTextAsync("notes.txt");
        await _app.WaitForTextGoneAsync("inside.txt");
        await _app.PressAsync("Ctrl+Shift+Z");
        await _app.WaitForTextAsync("inside.txt");

        // The right panel has the focus, so the left one follows it to the start folder.
        await _app.PressAsync("Ctrl+Shift+D");
        await _app.WaitForTextGoneAsync("inside.txt");
    }

    [TestMethod]
    public async Task Drives_DockerContainer_IsStoppedStartedAndRestarted()
    {
        await GoToAsync("docker://");
        await _app.WaitForTextAsync("web");
        await _app.PressSequenceAsync("Home", "Down");
        await _app.PressAsync("Shift+F9");
        await _app.WaitForTextAsync("web stopped");
        await _app.PressAsync("Shift+F9");
        await _app.WaitForTextAsync("web started");
        await _app.PressAsync("Ctrl+Shift+F9");
        await _app.WaitForTextAsync("web restarted");
    }

    [TestMethod]
    public async Task Drives_RecycleBin_EnterRestoresTheItem()
    {
        var original = System.IO.Path.Combine(_root, "gone.txt");
        iTerminal.Test.TerminalApp.PutInRecycleBin(System.IO.Path.Combine(_sandbox, "bin"), "A1", original, "back again", DateTime.Now);
        await GoToAsync("recycle://");
        await _app.WaitForTextAsync("gone.txt");
        await _app.PressSequenceAsync("Home", "Down");
        await _app.PressAsync("Enter");
        await _app.WaitUntilAsync(() => File.Exists(original), "the item is restored");
        Assert.AreEqual("back again", File.ReadAllText(original));
    }

    [TestMethod]
    public async Task Drives_Music_TransportKeys_WorkOnTheMusicDrive()
    {
        await GoToAsync("musiccatalog://");
        await _app.PressAsync("Alt+Down");
        await _app.WaitForTextAsync("Shuffle on");
        await _app.PressAsync("Alt+Up");
        await _app.WaitForTextAsync("Repeat ");
    }

    private async Task GoToAsync(string url)
    {
        await _app.WaitForTextAsync("notes.txt");
        await RunCommandAsync("Location");
        await _app.WaitForTextAsync("Go to location");
        await _app.TypeAsync(url);
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync(url);
    }

    [TestMethod]
    public async Task Panels_QuickView_AndInfoListing_ShowTheEntryInTheOtherPanelsPlace()
    {
        await PressOnNotesAsync();
        await _app.PressAsync("Ctrl+F3");
        await _app.WaitForTextAsync("Quick view: notes.txt");
        await _app.WaitForTextAsync("root file");
        await _app.PressAsync("Up");
        await _app.WaitForTextAsync("Quick view: docs");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Quick view");

        await _app.PressAsync("Down");
        await RunCommandAsync("Info listing");
        await _app.WaitForTextAsync("Info: notes.txt");
        await _app.WaitForTextAsync("Size: 9 B");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Info: notes.txt");
    }

    [TestMethod]
    public async Task Panels_LongListing_ShowsSizeAndTimeBesideTheName()
    {
        await PressOnNotesAsync();
        // The long row has the attributes where the size was.
        static bool ShowsSize(ConsoleSnapshot screen) => screen.Lines.Any(line => line.StartsWith("║notes.txt", StringComparison.Ordinal) && Left(screen, 2 + 1).Contains("9  B", StringComparison.Ordinal));
        await RunCommandAsync("Long listing");
        await _app.WaitUntilAsync(snapshot => !ShowsSize(snapshot), "the long listing has no size column");
        await RunCommandAsync("Long listing");
        await _app.WaitUntilAsync(ShowsSize, "the size column is back");
    }

    [TestMethod]
    public async Task Panels_Evidence_AddsTheFileToTheNotebook_AndVerifiesIt()
    {
        var notebook = System.IO.Path.Combine(_sandbox, "case");
        await PressOnNotesAsync();
        await _app.PressAsync("Ctrl+Shift+Delete");
        await _app.WaitForTextAsync("Folder for the notebook");
        await _app.TypeAsync(notebook);
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Added notes.txt to the evidence");
        Assert.IsTrue(Directory.EnumerateFiles(notebook, "*", SearchOption.AllDirectories).Any(file => File.ReadAllText(file) == "root file"));

        await RunCommandAsync("Verify evidence");
        // The sandbox has no time stamp authority, and verifying says so.
        await _app.WaitForTextAsync("No RFC 3161 time stamp");
    }

    [TestMethod]
    public async Task Panels_Shell_RunsInTheFolderAndTheScreenComesBack()
    {
        var shell = _app.GetRequiredService<iTerminal.Test.SandboxServices.Shell>();
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+O");
        await _app.WaitForTextAsync(iTerminal.Test.SandboxServices.Shell.Prompt);
        Assert.AreEqual(_root, shell.LastLaunch!.WorkingDirectory);

        File.WriteAllText(System.IO.Path.Combine(_root, "made.txt"), "by the shell");
        shell.Exit();
        await _app.WaitForTextAsync("made.txt");
        await _app.WaitForTextAsync("The shell has ended.");
    }

    [TestMethod]
    public async Task Panels_EmbeddedTerminal_TakesTheKeys_AndHidesAgain()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+P");
        await _app.WaitForTextAsync("fake$ ");
        Assert.AreEqual(_root, _terminals.Started!.WorkingDirectory);

        // Typed into the shell, not onto the command line; F10 goes there too instead of quitting.
        await _app.TypeAsync("ls");
        await _app.WaitForTextAsync("fake$ ls");
        await _app.PressAsync("F10");
        await _app.PressAsync("Ctrl+Shift+P");
        await _app.WaitForTextGoneAsync("fake$ ");
        Assert.IsFalse(_app.Screen.Contains("$ ls"), "Nothing went to the command line.");
    }

    [TestMethod]
    public async Task Panels_Defender_ScansTheEntry_AndRunAsAdministratorRunsIt()
    {
        var scanner = _app.GetRequiredService<iTerminal.Test.SandboxServices.MalwareScanner>();
        await PressOnNotesAsync();
        await ChooseAsync("File", "Scan with Microsoft Defender");
        await _app.WaitForTextAsync("No threats found in notes.txt.");
        CollectionAssert.AreEqual(new[] { System.IO.Path.Combine(_root, "notes.txt") }, scanner.Scanned.ToList());

        await _app.PressAsync("Ctrl+Shift+R");
        await _app.WaitForTextAsync("Started notes.txt as administrator.");
        Assert.AreEqual(System.IO.Path.Combine(_root, "notes.txt"), _elevation.Ran);
    }

    /// <summary>Records what was asked to run elevated; nothing is elevated.</summary>
    private sealed class FakeElevation : iTerminal.Application.Services.Elevation.IElevationService
    {
        public string? Ran { get; private set; }

        public bool IsElevated => false;

        public bool IsSupported => true;

        public Task<iTerminal.Application.Services.Elevation.ElevationOutcome> RestartElevatedAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new iTerminal.Application.Services.Elevation.ElevationOutcome(iTerminal.Application.Services.Elevation.ElevationResult.Cancelled));

        public bool CanRunElevated(string filePath) => true;

        public Task<iTerminal.Application.Services.Elevation.ElevationOutcome> RunElevatedAsync(string filePath, CancellationToken cancellationToken = default)
        {
            Ran = filePath;
            return Task.FromResult(new iTerminal.Application.Services.Elevation.ElevationOutcome(iTerminal.Application.Services.Elevation.ElevationResult.Started));
        }
    }

    [TestMethod]
    public async Task Properties_ShowsTheDownloadMark_AndRemovesItWhenAsked()
    {
        var origins = _app.GetRequiredService<iTerminal.Test.SandboxServices.FileOrigins>();
        var path = System.IO.Path.Combine(_root, "notes.txt");
        origins.Mark(path, new iTerminal.Application.Services.Origin.FileOrigin(3, null, "https://example.test/notes.txt", null, null));
        await PressOnNotesAsync();
        await _app.PressAsync("Ctrl+F12");

        // The facts take what the screen leaves them, so the screen is made tall enough for all of them.
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("https://example.test/notes.txt");
        await _app.WaitForTextAsync("Created ");
        await _app.PressAsync("Ctrl+F");
        await _app.WaitForTextAsync("Remove the mark so the file is no longer flagged");
        await _app.PressAsync("y");
        await _app.WaitForTextGoneAsync("https://example.test/notes.txt");
        Assert.IsNull(await origins.ReadAsync(path));
    }

    [TestMethod]
    public async Task Checksums_CopyTheHash_AndAskVirusTotalOnRequestOnly()
    {
        // The dialog needs more than 14 rows for what it says under the compare box.
        await _app.ResizeAsync(100, 30);
        var reputation = _app.GetRequiredService<iTerminal.Test.SandboxServices.HashReputation>();
        var passwords = _app.GetRequiredService<iTerminal.Application.Services.IPasswordManager>();
        passwords.Unlock();
        passwords.Save(new iTerminal.Domain.Model.Passwords.PasswordEntry { Title = "VirusTotal", Password = "test-key" });
        await PressOnNotesAsync();
        await _app.PressAsync("Shift+F12");
        await _app.WaitForTextAsync("SHA-256");
        Assert.AreEqual(0, reputation.Hashes.Count, "Nothing is asked before F4.");

        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("Copied the SHA-256 to the clipboard.");
        var copied = await _app.GetRequiredService<iConsole.Services.ITextClipboardService>().GetTextAsync();
        await _app.PressAsync("F4");
        await _app.WaitForTextAsync("VirusTotal: 3/70 engines flag this file");
        CollectionAssert.AreEqual(new[] { copied }, reputation.Hashes.ToList());
        Assert.AreEqual("test-key", reputation.LastKey);
    }

    [TestMethod]
    public async Task DiskUsage_G_GoesToTheFolder()
    {
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Files", "Disk usage");
        await _app.WaitForTextAsync("g:go to panel");
        await _app.WaitForTextAsync("docs");
        await _app.PressAsync("s");
        await _app.PressAsync("Home");
        await _app.PressAsync("g");
        await _app.WaitForTextGoneAsync("g:go to panel");
        await _app.WaitForTextAsync("inside.txt");
    }

    [TestMethod]
    public async Task Watch_RunsTheStopwatch_AndAddsAndRemovesATimer()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+Shift+T");
        await _app.WaitForTextAsync("< World clock >");

        await _app.PressSequenceAsync("Right", "Right");
        await _app.WaitForTextAsync("< Stopwatch >");
        await _app.PressAsync("Space");
        await _app.WaitForTextAsync("Running");
        await _app.PressAsync("l");
        await _app.WaitForTextAsync("Laps");
        await _app.PressAsync("Space");
        await _app.PressAsync("r");
        await _app.WaitForTextAsync("No laps yet.");

        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("< Timers >");
        await _app.PressAsync("n");
        await _app.TypeAsync("05:00 Eggs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("  Eggs");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("(y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("No timers. Press N");
    }

    [TestMethod]
    public async Task FindFiles_CtrlP_SendsTheResultsToThePanel()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 4 in ");
        await _app.PressAsync("Ctrl+P");
        await _app.WaitForTextGoneAsync("Include subfolders");
        await _app.WaitForTextAsync("search: * in ");
        // Each hit shows where it is below the searched folder; a folder among them is not a blank row.
        await _app.WaitForTextAsync("║" + Path.Combine("docs", "deep") + " ");
        await _app.WaitForTextAsync("║" + Path.Combine("docs", "inside.txt"));

        // Find Files opens from the results, in the folder that was searched, and a result chosen there leaves them.
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("inside");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in ");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("search: * in ");
        await _app.WaitForTextAsync("║inside.txt");
    }

    [TestMethod]
    public async Task FindFiles_ANameCanBeARegularExpression()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("^no.*xt$");
        await _app.PressSequenceAsync("Tab", "Space", "Enter");

        await _app.WaitForTextAsync("Found 1 in ");
    }

    [TestMethod]
    public async Task FindFiles_EachSearchSentToAPanelKeepsItsOwnResults()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("notes");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in ");
        await _app.PressAsync("Ctrl+P");
        await _app.WaitForTextAsync("search: notes in ");

        await _app.PressAsync("Tab");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("docs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in ");
        await _app.PressAsync("Ctrl+P");

        await _app.WaitForTextAsync("search: docs in ");
        await _app.WaitForTextAsync("search: notes in ");

        // Back to the first search, from the menu of the kept ones.
        await _app.ClickAsync("File");
        await _app.ClickAsync("Search Results");
        await _app.ClickAsync("1: notes");
        await _app.WaitForTextGoneAsync("search: docs in ");
    }

    [TestMethod]
    public async Task FindFiles_ASavedSearchIsLoadedDeletedAndRunFromTheMenu()
    {
        // 80 columns: the submenu has no room on either side of the File menu and must still be on the screen.
        await _app.ResizeAsync(80, 30);
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("notes");
        await _app.PressAsync("Ctrl+S");
        await _app.WaitForTextAsync("Save search");
        await _app.TypeAsync("My notes");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Saved as My notes.");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Include subfolders");

        await _app.ClickAsync("File");
        await _app.ClickAsync("Saved Searches");
        await _app.ClickAsync("My notes");
        await _app.WaitForTextAsync("search: notes in ");

        // From the other panel, on the local folder.
        await _app.PressAsync("Tab");
        await _app.PressAsync("F7");
        await _app.WaitForTextAsync("Ctrl+P:results to panel");
        await _app.TypeAsync("docs");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in ");
        await _app.PressAsync("Ctrl+L");
        await _app.WaitForTextAsync("My notes  —  notes");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("My notes  —  notes");
        // With the old results gone, Enter runs what was loaded instead of going to an old hit.
        await _app.WaitForTextGoneAsync("Found 1 in ");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Found 1 in ");
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("Ctrl+L");
        await _app.WaitForTextAsync("My notes  —  notes");
        await _app.PressAsync("Delete");
        await _app.WaitForTextAsync("(y/n)");
        await _app.PressAsync("y");
        await _app.WaitForTextAsync("No saved searches.");
    }

    [TestMethod]
    public async Task Settings_SavesTheFoldersAudioAndOrder()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        var model = new iTerminal.Presentation.Xaml.Models.SettingsModel(settings, _ => { });
        iTerminal.Domain.Model.PanelSort? applied = null;
        model.UseDevices(null, null, new FakeMicrophones(), (_, sort) => applied = sort);

        model.MusicFolder = Path.Combine(_root, "docs");
        StringAssert.StartsWith(model.MusicHint, "Folder found");
        Assert.IsFalse(model.HasPlayer);
        model.DocumentsFolder = Path.Combine(_root, "nowhere");
        Assert.AreEqual("Folder does not exist yet.", model.DocumentsHint);
        model.LeftReversed = true;
        Assert.IsTrue(applied?.Descending);
        for (var pass = 0; pass < 200 && model.InputDevices.Count == 0; pass++)
        {
            await Task.Delay(10);
            model.Tick();
        }
        model.InputDevice = model.InputDevices[^1];
        Assert.AreEqual("usb", settings.Get(iTerminal.Domain.Data.Settings.MicrophoneInputDeviceId));
        model.UpdateCheckStart = new iTerminal.Presentation.Xaml.Models.StartChoice(iTerminal.Application.Services.BackgroundStart.BackgroundStartMode.OnDemand);
        Assert.AreEqual("OnDemand", settings.Get(iTerminal.Application.Services.BackgroundStart.BackgroundStartService.SettingKey("UpdateCheck")));
    }

    [TestMethod]
    public async Task Settings_ShowsEveryPage()
    {
        await _app.ResizeAsync(100, 30);
        await _app.WaitForTextAsync("notes.txt");
        await ChooseAsync("Tools", "Settings");
        await _app.WaitForTextAsync("1-Global");
        foreach (var shown in new[] { "Saved hosts", "Enable date", "Music folder:", "Documents folder:", "Left panel order", "Folder index", "Effect", "Input device" })
        {
            await _app.PressAsync("Ctrl+Down");
            await _app.WaitForTextAsync(shown);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NetworkBrowser_LogsInToAHost_AndForgetsTheLogin()
    {
        var passwords = _app.GetRequiredService<iTerminal.Application.Services.IPasswordManager>();
        var model = new iTerminal.Presentation.Xaml.Models.NetworkBrowserModel(
            new LoginOnlyDiscovery(), _app.GetRequiredService<iTerminal.Application.Services.INetworkProfileService>(), passwords);
        async Task UntilAsync(Func<bool> done)
        {
            for (var pass = 0; pass < 500 && !done(); pass++)
            {
                await Task.Delay(10);
                model.Tick();
            }
            Assert.IsTrue(done(), model.Status);
        }

        model.Scan();
        await UntilAsync(() => model.Rows.Any(row => row.Label.Contains("login required", StringComparison.Ordinal)));
        model.Current = model.Rows.First(row => row.IsSmb);
        Assert.IsTrue(model.AskLogin());
        model.UserName = "ann";
        model.Login("wrong");
        await UntilAsync(() => model.Status.Contains("failed", StringComparison.Ordinal));
        Assert.IsTrue(model.AskLogin());
        model.Login("secret");
        await UntilAsync(() => model.Rows.Any(row => row.Share == "private"));
        var id = iTerminal.Domain.Model.Network.SmbLoginKey.Id("192.0.2.7", "ann");
        Assert.IsTrue(passwords.List().Any(entry => entry.Id == id), model.Status);

        model.Current = model.Rows.First(row => row.Share == "private");
        model.AskLogout();
        model.Answer(true);
        Assert.IsFalse(model.Rows.Any(row => row.Share == "private"));
        Assert.IsFalse(passwords.List().Any(entry => entry.Id == id));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheOriginalsGlobalKeys_OpenTheSameThings()
    {
        await _app.WaitForTextAsync("notes.txt");
        var screen = _app.Desktop.Screens.AsArray().OfType<MainScreen>().First();
        foreach (var (key, title) in new[] { ("Ctrl+A", "Calculator"), ("Shift+F8", "Settings"), ("F9", "Task"), ("Alt+F6", "Theme") })
        {
            await _app.PressAsync(key);
            await _app.WaitForTextAsync(title);
            await _app.PressAsync("Escape");
            await _app.WaitUntilAsync(_ => screen.IsPanelFocused, $"{key}'s dialog closed");
        }

        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Ctrl+PageUp");
        await _app.WaitForTextGoneAsync("inside.txt");

        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("inside.txt");
        await _app.PressAsync("Ctrl+U");
        await _app.WaitUntilAsync(_ => screen.ViewModel.RightTitle.EndsWith("docs", StringComparison.Ordinal), "the panels swap");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheMenuBar_FollowsTheChosenLanguage()
    {
        await _app.WaitForTextAsync("notes.txt");
        var localizer = _app.GetRequiredService<iConsole.Localization.ILocalizer>();
        var before = localizer.LanguageCode;
        try
        {
            localizer.SetLanguage("de");
            await _app.WaitForTextAsync("Datei");
        }
        finally
        {
            localizer.SetLanguage(before);
        }
    }

    private sealed class LoginOnlyDiscovery : iTerminal.Application.Services.INetworkDiscoveryService
    {
        public async IAsyncEnumerable<iTerminal.Domain.Model.Network.DiscoveredHost> ScanAsync(CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield return new(System.Net.IPAddress.Parse("192.0.2.7"), SshAvailable: false, SmbAvailable: true, Shares: []);
        }

        public Task<iTerminal.Domain.Model.Network.SmbListing?> ListSharesWithLoginAsync(string host, string username, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult(password == "secret" ? new iTerminal.Domain.Model.Network.SmbListing(["private"], 3) : null);
    }

    private sealed class FakeMicrophones : iTerminal.Application.Services.Music.IAudioInputDeviceService
    {
        public IReadOnlyList<iTerminal.Application.Media.Audio.AudioDevice> GetDevices() =>
            [new("default", "Default", "fake"), new("usb", "USB microphone", "fake")];
    }

    /// <summary>A terminal that echoes what it is sent.</summary>
    private sealed class FakePseudoTerminals : iConsole.Pty.IPseudoTerminalService
    {
        public iConsole.Pty.PseudoTerminalStartInfo? Started { get; private set; }

        public bool IsSupported => true;

        public iConsole.Pty.IPseudoTerminal Start(iConsole.Pty.PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
        {
            Started = info;
            onOutput("fake$ "u8.ToArray());
            return new Echo(onOutput);
        }

        private sealed class Echo(Action<byte[]> onOutput) : iConsole.Pty.IPseudoTerminal
        {
            public int ProcessId => 0;

            public bool IsRunning { get; private set; } = true;

            public int? ExitCode => null;

            public void Write(ReadOnlySpan<byte> bytes)
            {
                // Only what is typed is echoed; a key's escape sequence would move the cursor.
                if (bytes.Length > 0 && bytes[0] >= 0x20)
                {
                    onOutput(bytes.ToArray());
                }
            }

            public void Resize(int columns, int rows)
            {
                // Nothing is laid out here.
            }

            public void Kill() => IsRunning = false;

            public void Dispose() => Kill();
        }
    }

    /// <summary>The cursor of the left panel on notes.txt: below the parent row and the docs folder.</summary>
    private async Task PressOnNotesAsync()
    {
        await _app.WaitForTextAsync("notes.txt");
        await _app.PressAsync("End");
        await _app.WaitForTextAsync("File: notes.txt");
    }

    /// <summary>A console project in the start folder, and the studio opened from the tools.</summary>
    private async Task<FakeProcessRunner> OpenStudioAsync()
    {
        var folder = System.IO.Path.Combine(_root, "app");
        Directory.CreateDirectory(folder);
        File.WriteAllText(System.IO.Path.Combine(folder, "Hello.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>");
        File.WriteAllText(System.IO.Path.Combine(folder, "Program.cs"), "System.Console.WriteLine(\"hi\");");
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("Program.cs");
        return (FakeProcessRunner)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner>();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_UnboundLetters_DoNotGoIntoTheFolderBox_AndTheHintsFit()
    {
        await OpenStudioAsync();
        foreach (var keys in new[]
        {
            iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel.Keys,
            iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel.AnalysisKeys,
            iTerminal.Application.DevelopmentStudio.Xaml.Models.StudioModel.MoreKeys,
        })
        {
            Assert.IsTrue(keys.Length <= 78, keys);
            await _app.WaitForTextAsync(keys);
        }
        await _app.WaitForTextAsync("[Debug] 1 solution or project.");

        var folderLine = _app.Screen.ToString().Split('\n').First(line => line.Contains("Folder:"));
        await _app.TypeAsync("qzj");
        await _app.PressSequenceAsync("Backspace", "Backspace", "Home", "Delete");
        // "g" is handled after them, so once it shows they have all been through.
        await _app.TypeAsync("g");
        await _app.WaitForTextAsync("[Release] Configuration: Release.");
        Assert.IsFalse(_app.Screen.Contains("qzj"), _app.Screen.ToString());
        StringAssert.Contains(_app.Screen.ToString(), folderLine);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_AFailedBuild_CountsTheProblems_ResolvedAgainstTheProjectThatRan()
    {
        var runner = await OpenStudioAsync();
        runner.Output.Add("Program.cs(1,5): error CS1002: ; expected [x.csproj]");
        runner.Output.Add("Program.cs(1,5): error CS1002: ; expected [x.csproj]");
        runner.Output.Add("Program.cs(1,9): warning CS0168: unused [x.csproj]");
        runner.ExitCode = 1;
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Build failed (exit code 1). 1 error, 1 warning: e lists them.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_AnErrorOfTheStartupProject_OpensItsFile_WithTheCursorElsewhere()
    {
        foreach (var name in new[] { "alpha", "beta" })
        {
            var folder = System.IO.Path.Combine(_root, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(System.IO.Path.Combine(folder, name + ".csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>");
            File.WriteAllText(System.IO.Path.Combine(folder, "Program.cs"), $"System.Console.WriteLine(\"{name} runs\");");
        }
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("alpha.csproj");
        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("alpha is the Startup project");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("beta.csproj");

        var runner = (FakeProcessRunner)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner>();
        runner.Output.Add("Program.cs(1,5): error CS1002: ; expected");
        runner.ExitCode = 1;
        await _app.PressAsync("Ctrl+F5");
        await _app.WaitForTextAsync("1 error: e lists it.");
        await _app.TypeAsync("e");
        await _app.WaitForTextAsync("Enter open the file");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("alpha runs");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_AnEmptyFolder_SaysWhyNothingIsBuilt()
    {
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("No solutions or projects here.");
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Build: select a project first.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_TheDebugger_OpensTheFileTheProgramStartsIn()
    {
        await OpenStudioAsync();
        // The project file is first in the list and under the cursor.
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("System.Console.WriteLine");
        await _app.WaitForTextAsync("F5 starts debugging.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_F5_OpensTheStartupProjectsEntryFile_WithTheCursorElsewhere()
    {
        // Two programs, so neither is the Startup project by itself.
        foreach (var name in new[] { "alpha", "beta" })
        {
            var folder = System.IO.Path.Combine(_root, name);
            Directory.CreateDirectory(folder);
            File.WriteAllText(System.IO.Path.Combine(folder, name + ".csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>");
            File.WriteAllText(System.IO.Path.Combine(folder, "Program.cs"), $"System.Console.WriteLine(\"{name} runs\");");
        }
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("alpha.csproj");
        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("alpha is the Startup project");
        await _app.PressAsync("Down");
        await _app.WaitForTextAsync("beta.csproj");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("alpha runs");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_StartupProject_IsSetForTheOnlyExecutable_AndMTogglesIt()
    {
        await OpenStudioAsync();
        // A single executable project is the Startup project by itself.
        await _app.WaitForTextAsync("[startup]");

        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("No Startup project");
        await _app.WaitUntilAsync(() => !_app.Screen.Contains("[startup]"), "the tag goes when the Startup project is cleared");

        await _app.TypeAsync("m");
        await _app.WaitForTextAsync("is the Startup project");
        await _app.WaitForTextAsync("[startup]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_CtrlF5_RunsTheStartupProject()
    {
        var runner = await OpenStudioAsync();
        await _app.WaitForTextAsync("[startup]");
        await _app.PressAsync("Ctrl+F5");
        await _app.WaitUntilAsync(() => runner.Commands.Any(command => command.Arguments.Contains("run")), "the startup project is run");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_ListsTheProject_BuildsIt_AndOpensAFile()
    {
        var runner = await OpenStudioAsync();
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Build succeeded.");
        await _app.WaitForTextAsync("fake output of build");
        Assert.IsTrue(runner.Commands.Any(command => command.Arguments.Contains("build")));
        runner.ExitCode = 1;
        await _app.TypeAsync("t");
        await _app.WaitForTextAsync("Test failed (exit code 1).");
        await _app.PressSequenceAsync("Enter", "Down", "Enter");
        await _app.WaitForTextAsync("System.Console.WriteLine");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_NuGet_RemovesOnlyAfterAYes_AndSdksInstallOnlyAfterAYes()
    {
        await OpenStudioAsync();
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Fake.Package");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("Remove Fake.Package? (y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Nothing was removed.");
        var nuget = (FakeNuGet)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.INuGetPackageService>();
        Assert.AreEqual(0, nuget.Removed.Count);
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Fake.Package");
        await _app.TypeAsync("k");
        await _app.WaitForTextAsync("download   99.0.100");
        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("install 99.0.100? (y/n)");
        await _app.TypeAsync("y");
        var sdks = (FakeSdks)_app.GetRequiredService<iTerminal.Application.Services.Sdk.ISdkManager>();
        await _app.WaitUntilAsync(_ => sdks.InstalledVersions.Contains("99.0.100"), "the SDK is installed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_Debugger_StopsAtTheBreakpoint_ShowsTheLocals_AndRunsToTheEnd()
    {
        var script = System.IO.Path.Combine(_root, "tool.py");
        File.WriteAllText(script, "a = 2\nb = 3\nprint(a + b)\n");
        var starter = (FakeDebugStarter)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Xaml.Models.IDebugSessionStarter>();
        starter.Program = script;
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("tool.py");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("print(a + b)");
        await _app.PressSequenceAsync("Down", "F9");
        await _app.WaitForTextAsync("●");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("Stopped at line 2.");
        // The source listing shows "a = 2" and "b = 3" as well, so wait for the locals' own rows: they are the last text of their line,
        // in the locals column at the right edge of the box, where the source rows end in the call stack's column.
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => System.Text.RegularExpressions.Regex.IsMatch(line, @"a = 2\s*║")),
            "the locals show a = 2");
        await _app.WaitUntilAsync(snapshot => snapshot.Lines.Any(line => System.Text.RegularExpressions.Regex.IsMatch(line, @"b = 3\s*║")),
            "the locals show b = 3");
        await _app.TypeAsync("w");
        await _app.WaitForTextAsync("Expression");
        await _app.TypeAsync("a * 10 + b");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("a * 10 + b = 23");
        await _app.PressAsync("F5");
        await _app.WaitForTextAsync("The program ended.");
        await _app.WaitForTextAsync("done 5");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_Settings_AreKept_AndOpenSolutionOpensOne()
    {
        var runner = await OpenStudioAsync();
        // Made after the studio has read the folder, so the project stays the one under the cursor.
        var sub = System.IO.Path.Combine(_root, "other");
        Directory.CreateDirectory(sub);
        File.WriteAllText(System.IO.Path.Combine(sub, "Other.slnx"), "<Solution />");
        await _app.TypeAsync("s");
        await _app.WaitForTextAsync("Build and test in the background");
        await _app.PressSequenceAsync("Tab", "Enter", "Down", "Enter");
        var settings = _app.GetRequiredService<iTerminal.Application.Services.ISettingsService>();
        await _app.WaitUntilAsync(_ => settings.Get("DevelopmentStudio.BuildConfiguration") == "Release", "Release is kept");
        await _app.PressAsync("F6");
        await _app.WaitForTextAsync("are forgotten");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("are forgotten");
        await _app.TypeAsync("b");
        await _app.WaitForTextAsync("Build succeeded.");
        Assert.IsTrue(runner.Commands.Any(command => command.Arguments.Contains("Release")));
        await _app.TypeAsync("o");
        await _app.WaitForTextAsync("other/");
        // app/, docs/, other/
        await _app.PressSequenceAsync("Down", "Down", "Enter");
        await _app.WaitForTextAsync("Other.slnx");
        await _app.PressAsync("Enter");
        await _app.WaitForTextGoneAsync("Backspace up");
        await _app.WaitForTextAsync("Other");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_Analyzes_ListsTheErrors_MeasuresCoverage_AndProfiles()
    {
        File.WriteAllText(System.IO.Path.Combine(_root, "tool.py"), "a = 2\nb = 3\n");
        await OpenToolAsync("Development studio");
        await _app.WaitForTextAsync("tool.py");
        var runner = (FakeProcessRunner)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner>();
        runner.Output.Add("tool.py:2:1: F841 unused variable b");
        runner.ExitCode = 1;
        await _app.TypeAsync("a");
        await _app.WaitForTextAsync("Analysis found problems.");
        await _app.TypeAsync("e");
        await _app.WaitForTextAsync("tool.py:2  F841 unused variable b");
        await _app.PressAsync("Enter");
        // The editor opens at the line of the error.
        await _app.WaitForTextAsync("b = 3");
        await _app.PressAsync("Escape");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Enter open the file");
        runner.Output.Clear();
        runner.ExitCode = 0;
        await _app.TypeAsync("v");
        await _app.WaitForTextAsync("Coverage 50.0% of 2 lines.");
        runner.Output.Add("7\t0.250000\t0.500000\ttool.py:1(add)");
        await _app.TypeAsync("p");
        await _app.WaitForTextAsync("most time in tool.py:1(add).");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_BuildsInTheBackground_WhenASourceChanges()
    {
        var runner = await OpenStudioAsync();
        // Long enough for the first look at the folder, which only remembers it.
        await Task.Delay(3000);
        Assert.AreEqual(0, runner.Commands.Count);
        File.WriteAllText(System.IO.Path.Combine(_root, "app", "Program.cs"), "System.Console.WriteLine(\"changed\");");
        await _app.WaitForTextAsync("Background build succeeded.");
        Assert.IsTrue(runner.Commands.Single().Arguments.Contains("build"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_ShowsSpecs_AndDocumentation()
    {
        File.WriteAllText(System.IO.Path.Combine(_root, "sum.feature"), "Feature: Adding\n  Scenario: two numbers\n    Given two and three\n");
        await OpenStudioAsync();
        await _app.TypeAsync("f");
        await _app.WaitForTextAsync("Scenario two numbers");
        await _app.PressSequenceAsync("Down", "Enter");
        await _app.WaitForTextAsync("Given two and three");
        await _app.PressAsync("Escape");
        await _app.PressAsync("Escape");
        await _app.WaitForTextGoneAsync("Scenario two numbers");
        await _app.TypeAsync("x");
        await _app.WaitForTextAsync("Documentation");
        await _app.WaitForTextAsync("Hello");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_Worktrees_AreRemovedOnlyAfterAYes()
    {
        await OpenStudioAsync();
        var trees = (FakeWorktrees)_app.GetRequiredService<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.IGitWorktreeService>();
        trees.Root = _root;
        await _app.TypeAsync("w");
        await _app.WaitForTextAsync("feature-one");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("cannot be removed");
        await _app.PressAsync("Down");
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("(y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Nothing was removed.");
        Assert.AreEqual(2, trees.Trees.Count);
        await _app.TypeAsync("d");
        await _app.WaitForTextAsync("(y/n)");
        await _app.TypeAsync("y");
        await _app.WaitForTextAsync("1 worktrees.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Studio_Copilot_Answers_AndAsksBeforeActing()
    {
        await OpenStudioAsync();
        await _app.TypeAsync("i");
        await _app.WaitForTextAsync("Ask Copilot");
        await _app.TypeAsync("hello");
        await _app.PressAsync("Enter");
        await _app.WaitForTextAsync("Allow shell: rm temp? (y/n)");
        await _app.TypeAsync("n");
        await _app.WaitForTextAsync("Assistant: refused");
        await _app.WaitForTextAsync("User: hello");
    }

    /// <summary>A sampler with a snapshot the test publishes, counting the watches held on it.</summary>
    private sealed class FakeSampler : iTerminal.Application.Services.SystemInfo.ISystemSampler
    {
        private int _watchers;

        public iTerminal.Application.Services.SystemInfo.SystemSnapshot? Current { get; private set; }

        public bool PassFailing => false;

        public int Watchers => Volatile.Read(ref _watchers);

        public void Publish()
        {
            static iTerminal.Application.Services.SystemInfo.Probed<T> Ok<T>(T value) => iTerminal.Application.Services.SystemInfo.Probed<T>.Ok(value);
            const ulong gb = 1024UL * 1024 * 1024;
            Current = new(Ok("Test OS"), Ok("X64"), Ok(".NET 11"), Ok("user"), Ok("domain"), Ok("/home"), Ok<IReadOnlyList<KeyValuePair<string, string>>>([]),
                Ok("Test Processor 9000"), Ok(8), Ok(42.0), Ok(16 * gb), Ok(4 * gb), Ok<IReadOnlyList<iTerminal.Application.Services.SystemInfo.GpuReading>>([]), Ok(0.0),
                Ok<IReadOnlyList<string>>([]), [], Ok<IReadOnlyList<iTerminal.Application.Services.SystemInfo.InterfaceReading>>([]),
                Ok<IReadOnlyList<string>>([]), [], Ok<IReadOnlyList<string>>([]), [], Ok<IReadOnlyList<string>>([]), []);
        }

        public IDisposable Watch()
        {
            Interlocked.Increment(ref _watchers);
            return new Release(() => Interlocked.Decrement(ref _watchers));
        }

        public void Dispose()
        {
        }

        private sealed class Release(Action release) : IDisposable
        {
            private Action? _release = release;

            public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
        }
    }

    /// <summary>Whether a timer row with the state and the label "Tea" is on screen.</summary>
    private static bool TimerRow(iConsole.Test.Core.Automation.ConsoleSnapshot snapshot, string state) =>
        snapshot.Lines.Any(line => line.Contains("║" + state, StringComparison.Ordinal) && line.Contains("Tea", StringComparison.Ordinal));

    /// <summary>Empties the focused text box: End, then Backspace over everything typed.</summary>
    private async Task ClearTextBoxAsync(int length = 40)
    {
        await _app.PressAsync("End");
        for (var i = 0; i < length; i++)
        {
            await _app.PressAsync("Backspace");
        }
    }
}

/// <summary>Two iOS devices on USB.</summary>
internal sealed class FakeIPhones : iTerminal.Application.Services.IIPhoneDeviceService
{
    public IReadOnlyList<iTerminal.Domain.Data.IPhoneDeviceInfo> GetDevices() =>
    [
        new("0000-TEST-UDID", "Test iPhone", "iPhone14,2"),
        new("0000-SECOND", "Test iPad", "iPad13,1"),
    ];
}

/// <summary>A service that does nothing: every call returns the default (an empty list, a finished task).</summary>
public class EmptyService<T> : System.Reflection.DispatchProxy
    where T : class
{
    public static T Create() => Create<T, EmptyService<T>>();

    protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args)
    {
        var type = targetMethod?.ReturnType;
        if (type is null || type == typeof(void))
        {
            return null;
        }
        if (type == typeof(Task))
        {
            return Task.CompletedTask;
        }
        if (type == typeof(string))
        {
            return string.Empty;
        }
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var inner = type.GetGenericArguments()[0];
            var value = inner.IsValueType ? Activator.CreateInstance(inner) : Empty(inner);
            return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(inner).Invoke(null, [value]);
        }
        return type.IsValueType ? Activator.CreateInstance(type) : Empty(type);
    }

    private static object? Empty(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? Array.CreateInstance(type.GetGenericArguments()[0], 0)
            : null;
}

/// <summary>Two pending updates until they are installed; counts the installs.</summary>
internal sealed class FakeSystemUpdates : iTerminal.Application.Services.SoftwareUpdates.ISoftwareUpdateService
{
    public int Installs { get; private set; }

    public string DisplayName => "Fake";

    public bool IsSupported => true;

    public bool InstallFinishesInline => true;

    public Task<iTerminal.Application.Services.SoftwareUpdates.SoftwareUpdateCheck> CheckAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new iTerminal.Application.Services.SoftwareUpdates.SoftwareUpdateCheck(true,
            Installs > 0 ? [] : [new("alpha", "1.0", "1.1", "main"), new("beta", "2.0", "2.1", "main")], string.Empty, false));

    public Task<iTerminal.Application.Services.SoftwareUpdates.SoftwareUpdateResult> InstallAsync(CancellationToken cancellationToken)
    {
        Installs++;
        return Task.FromResult(new iTerminal.Application.Services.SoftwareUpdates.SoftwareUpdateResult(true, "Installed."));
    }
}

/// <summary>A probe twice as fast as the reference.</summary>
internal sealed class FakeProbe : iTerminal.Application.Services.Benchmark.IBenchmarkProbe
{
    public string Id => "fake";

    public string Name => "Fake probe";

    public iTerminal.Application.Services.Benchmark.BenchmarkCategory Category => iTerminal.Application.Services.Benchmark.BenchmarkCategory.Cpu;

    public Task<iTerminal.Application.Services.Benchmark.BenchmarkMeasurement> MeasureAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new iTerminal.Application.Services.Benchmark.BenchmarkMeasurement(200, "ops/s", 100, true));
}

/// <summary>A share that opens no port.</summary>
internal sealed class FakeShare : iTerminal.Application.Services.Sharing.IFileShareService
{
    public IReadOnlyList<string> Shared { get; private set; } = [];

    public int Stops { get; private set; }

    public iTerminal.Application.Services.Sharing.FileShareState State { get; private set; } = iTerminal.Application.Services.Sharing.FileShareState.Stopped;

    public Task<iTerminal.Application.Services.Sharing.FileShareStartResult> StartAsync(IReadOnlyList<string> selectedPaths, CancellationToken cancellationToken = default)
    {
        Shared = selectedPaths;
        State = new(iTerminal.Application.Services.Sharing.FileShareStatus.Running, "http://192.0.2.1:8080/token/", null, 0, null);
        return Task.FromResult(new iTerminal.Application.Services.Sharing.FileShareStartResult(true, State.Url, null));
    }

    public Task StopAsync()
    {
        Stops++;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }
}

/// <summary>One printer with one job; records what it was asked to do.</summary>
internal sealed class FakePrinters : iTerminal.Application.Services.Printing.IPrintService
{
    public (string Printer, string File, int Copies) Printed { get; private set; }

    public int Cancelled { get; private set; }

    public Task<iTerminal.Application.Services.Printing.PrinterListing> ListPrintersAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new iTerminal.Application.Services.Printing.PrinterListing([new("Office", true, "idle")]));

    public Task<iTerminal.Application.Services.Printing.QueueListing> GetQueueAsync(string printer, CancellationToken cancellationToken = default) =>
        Task.FromResult(new iTerminal.Application.Services.Printing.QueueListing(Cancelled != 0
            ? []
            : [new(printer, 7, "report.pdf", "ann", 100, iTerminal.Application.Services.Printing.PrintJobState.Queued)]));

    public Task<iTerminal.Application.Services.Printing.PrintResult> PrintFileAsync(string printer, string filePath, int copies, CancellationToken cancellationToken = default)
    {
        Printed = (printer, filePath, copies);
        return Done("Sent.");
    }

    public Task<iTerminal.Application.Services.Printing.PrintResult> HoldJobAsync(string printer, int jobId, CancellationToken cancellationToken = default) => Done("Held.");

    public Task<iTerminal.Application.Services.Printing.PrintResult> ResumeJobAsync(string printer, int jobId, CancellationToken cancellationToken = default) => Done("Resumed.");

    public Task<iTerminal.Application.Services.Printing.PrintResult> CancelJobAsync(string printer, int jobId, CancellationToken cancellationToken = default)
    {
        Cancelled = jobId;
        return Done("Cancelled.");
    }

    private static Task<iTerminal.Application.Services.Printing.PrintResult> Done(string message) =>
        Task.FromResult(new iTerminal.Application.Services.Printing.PrintResult(true, message));
}

/// <summary>A model source that keeps its models in memory.</summary>
internal sealed class FakeModels : iTerminal.Application.AI.IAiModelSource
{
    private readonly List<string> _names = ["alpha"];

    public IReadOnlyList<string> Names
    {
        get
        {
            lock (_names)
            {
                return [.. _names];
            }
        }
    }

    public string Name => "Fake";

    public string Address => "memory";

    public string BaseUrl => "http://192.0.2.1/v1";

    public string ApiKeyEnvVar => string.Empty;

    public iTerminal.Application.AI.AiProvider Provider => iTerminal.Application.AI.AiProvider.Ollama;

    public bool CanManageModels => true;

    public IReadOnlyList<string> SuggestedModels => [];

    public Task<iTerminal.Application.AI.AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new iTerminal.Application.AI.AiModelSourceStatus(true, "1"));

    public Task<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<iTerminal.Application.AI.AiLocalModel>>([.. Names.Select(name => new iTerminal.Application.AI.AiLocalModel(name, 0, false))]);

    public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        lock (_names)
        {
            _names.Add(model);
        }
        return Task.CompletedTask;
    }

    public Task DeleteModelAsync(string model, CancellationToken cancellationToken)
    {
        lock (_names)
        {
            _names.Remove(model);
        }
        return Task.CompletedTask;
    }

    public Task LoadModelAsync(string model, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task UnloadModelAsync(string model, CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Points the folders the application reads on its own into the sandbox, before the desktop's jobs read the settings.</summary>
internal sealed class SeedMemoryFolder(iTerminal.Application.Services.ISettingsService settings, string sandbox) : Microsoft.Extensions.Hosting.IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        settings.Set(nameof(iTerminal.Presentation.Jobs.MemoryDriveSynchronizationJob) + "SyncPath", System.IO.Path.Combine(sandbox, "memory"));
        var documents = System.IO.Path.Combine(sandbox, "documents");
        var music = System.IO.Path.Combine(sandbox, "music");
        Directory.CreateDirectory(documents);
        Directory.CreateDirectory(music);
        File.WriteAllText(System.IO.Path.Combine(documents, "garden.txt"), "Water the tomatoes every morning.");
        settings.Set(iTerminal.Domain.Data.Settings.DocumentsFolder, documents);
        settings.Set(iTerminal.Domain.Data.Settings.MusicFolder, music);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>A torrent client that keeps its torrents in memory.</summary>
internal sealed class FakeSwarm : iTerminal.Application.Services.Torrents.ITorrentService
{
    private readonly List<iTerminal.Application.Services.Torrents.TorrentItem> _items = [];

    public bool DeletedData { get; private set; }

    public string DefaultDownloadDirectory => "/downloads";

    public IReadOnlyList<iTerminal.Application.Services.Torrents.TorrentItem> Snapshot()
    {
        lock (_items)
        {
            return [.. _items];
        }
    }

    public Task<string> AddAsync(string source, string? saveDirectory = null, CancellationToken cancellationToken = default)
    {
        lock (_items)
        {
            _items.Add(new("1", "debian.iso", iTerminal.Application.Services.Torrents.TorrentStatus.Downloading, 12.5, 1000, 2000, 100, 3, saveDirectory ?? DefaultDownloadDirectory, null));
        }
        return Task.FromResult("1");
    }

    public Task RestoreAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task PauseAsync(string id) => Set(iTerminal.Application.Services.Torrents.TorrentStatus.Paused);

    public Task ResumeAsync(string id) => Set(iTerminal.Application.Services.Torrents.TorrentStatus.Downloading);

    public Task RemoveAsync(string id, bool deleteData)
    {
        lock (_items)
        {
            DeletedData = deleteData;
            _items.RemoveAll(item => item.Id == id);
        }
        return Task.CompletedTask;
    }

    public Task ShutdownAsync() => Task.CompletedTask;

    public iTerminal.Application.Services.Torrents.TorrentSourceKind Classify(string? text) =>
        text?.StartsWith("magnet:", StringComparison.Ordinal) == true
            ? iTerminal.Application.Services.Torrents.TorrentSourceKind.Magnet
            : iTerminal.Application.Services.Torrents.TorrentSourceKind.Invalid;

    private Task Set(iTerminal.Application.Services.Torrents.TorrentStatus status)
    {
        lock (_items)
        {
            _items[0] = _items[0] with { Status = status };
        }
        return Task.CompletedTask;
    }
}

/// <summary>A chat that echoes the question; it never reports itself available, so the test does that.</summary>
internal sealed class FakeChat : iTerminal.Application.AI.IAiChatService
{
    public IReadOnlyList<Microsoft.Extensions.AI.AITool> BuiltInTools { get; } =
        [Microsoft.Extensions.AI.AIFunctionFactory.Create(() => "ok", "sample_tool", "A tool for the tests")];

    /// <summary>Set when a test starts the server.</summary>
    public bool ServerRuns { get; set; }

    public Task CheckAvailabilityAsync(iTerminal.Application.AI.AiChatModel model)
    {
        model.ModelInfo = ServerRuns ? "test-model" : "no server";
        model.IsAvailable = ServerRuns;
        return Task.CompletedTask;
    }

    public Task SendMessageAsync(iTerminal.Application.AI.AiChatModel model, CancellationToken ct = default)
    {
        model.LastResponse = $"You asked: {model.Input}";
        model.IsThinking = false;
        return Task.CompletedTask;
    }
}

/// <summary>Records the commands the studio would run and answers with a line of output.</summary>
internal sealed class FakeProcessRunner : iTerminal.Application.DevelopmentStudio.Workloads.Services.IDevelopmentProcessRunner
{
    public List<iTerminal.Application.DevelopmentStudio.Workloads.Model.ProcessCommand> Commands { get; } = [];

    public int ExitCode { get; set; }

    public List<string> Output { get; } = [];

    public Task<int> RunAsync(iTerminal.Application.DevelopmentStudio.Workloads.Model.ProcessCommand command, Action<string> onOutputLine, CancellationToken cancellationToken = default)
    {
        Commands.Add(command);
        onOutputLine($"fake output of {command.Arguments[0]}");
        foreach (var line in Output)
        {
            onOutputLine(line);
        }
        var arguments = command.Arguments;
        if (arguments.Contains("xml") && arguments.Contains("-o"))
        {
            // coverage.py's report step.
            File.WriteAllText(arguments[^1], "<coverage><packages><package><classes><class filename=\"tool.py\"><lines>"
                + "<line number=\"1\" hits=\"1\"/><line number=\"2\" hits=\"0\"/></lines></class></classes></package></packages></coverage>");
        }
        return Task.FromResult(ExitCode);
    }
}

internal sealed class FakeNuGet : iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.INuGetPackageService
{
    public List<string> Removed { get; } = [];

    public IReadOnlyList<string> ProjectsOf(string targetPath) => [targetPath];

    public Task<iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.NuGetListing> ListAsync(string targetPath, string dotnetHost, CancellationToken cancellationToken = default) =>
        Task.FromResult(new iTerminal.Application.DevelopmentStudio.Workloads.DotNet.NuGet.NuGetListing(
            [new(targetPath, "Fake.Package", "1.0.0", "1.0.0", null)], [], true));

    public Task<int> AddAsync(string projectPath, string packageId, string? version, string dotnetHost, Action<string> onOutputLine, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> RemoveAsync(string projectPath, string packageId, string dotnetHost, Action<string> onOutputLine, CancellationToken cancellationToken = default)
    {
        Removed.Add(packageId);
        return Task.FromResult(0);
    }
}

internal sealed class FakeSdks : iTerminal.Application.Services.Sdk.ISdkManager
{
    public List<string> InstalledVersions { get; } = [];

    public string? ActiveJavaHome => null;

    public IReadOnlyList<iTerminal.Domain.Model.Dotnet.DotnetSdk> InstalledDotNetSdks() => [new("11.0.100", "/fake/dotnet")];

    public IReadOnlyList<iTerminal.Application.Services.Sdk.InstalledJdk> InstalledJdks() => [];

    public void UseJavaHome(string? home)
    {
    }

    public Task<IReadOnlyList<iTerminal.Application.Services.Sdk.AvailableSdk>> ListAvailableAsync(iTerminal.Application.Services.Sdk.SdkKind kind, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<iTerminal.Application.Services.Sdk.AvailableSdk>>(
            [new(kind, "99.0.100", "STS", "https://example.test/sdk", "sdk.tar.gz", "00", System.Security.Cryptography.HashAlgorithmName.SHA512, null, true)]);

    public Task<string> InstallAsync(iTerminal.Application.Services.Sdk.AvailableSdk sdk, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        InstalledVersions.Add(sdk.Version);
        return Task.FromResult("/fake/sdk");
    }

    public void Uninstall(string versionFolder)
    {
    }
}

internal sealed class FakeDebugStarter : iTerminal.Application.DevelopmentStudio.Xaml.Models.IDebugSessionStarter
{
    public string Program { get; set; } = string.Empty;

    public iTerminal.Application.DevelopmentStudio.Workloads.Services.Dap.DebugSession Start(
        iTerminal.Application.DevelopmentStudio.Workloads.Services.DebugPlan plan, string workingDirectory,
        Action<iTerminal.Application.DevelopmentStudio.Workloads.Services.Dap.IDebugNotification> notify) =>
        iTerminal.Application.DevelopmentStudio.Workloads.Services.Dap.DebugSession.Attach(new FakeDebugger(Program), notify);
}

/// <summary>Stands in for debugpy: stops once after the launch and ends after the continue.</summary>
internal sealed class FakeDebugger : iTerminal.Application.DevelopmentStudio.Workloads.Services.Dap.IDebugAdapterProcess
{
    private readonly string _program;
    private readonly Wiring _wiring = new();
    private readonly FakeAdapter _adapter;
    private readonly Task _loop;

    public FakeDebugger(string program)
    {
        _program = program;
        _adapter = new FakeAdapter(_wiring.AdapterReads, _wiring.AdapterWrites);
        _loop = Task.Run(Serve);
    }

    public Stream StandardInput => _wiring.ClientWrites;

    public Stream StandardOutput => _wiring.ClientReads;

    public int ExitCode => 0;

    public bool HasExited { get; private set; }

    public event EventHandler? Exited;

    public event EventHandler<string>? ErrorLine
    {
        add { }
        remove { }
    }

    public void BeginReading()
    {
    }

    public void Kill()
    {
        if (HasExited) return;
        HasExited = true;
        Exited?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        Kill();
        _wiring.Dispose();
        _loop.Wait(TimeSpan.FromSeconds(5));
    }

    private void Serve()
    {
        try
        {
            while (true) Answer(_adapter.ReadRequest().AsObject());
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or OverflowException)
        {
            // The session disposed the pipes: the adapter is gone.
        }
    }

    private void Answer(JsonObject request)
    {
        string command = request["command"]!.GetValue<string>();
        switch (command)
        {
            case "initialize":
                Respond(request, new JsonObject { ["supportsConfigurationDoneRequest"] = true });
                break;
            case "launch":
                Respond(request);
                Event("initialized", new JsonObject());
                break;
            case "setBreakpoints":
                var breakpoints = new JsonArray();
                foreach (JsonNode? breakpoint in request["arguments"]!["breakpoints"]!.AsArray())
                {
                    breakpoints.Add(new JsonObject { ["line"] = breakpoint!["line"]!.GetValue<int>(), ["verified"] = true });
                }

                Respond(request, new JsonObject { ["breakpoints"] = breakpoints });
                break;
            case "configurationDone":
                Respond(request);
                Event("stopped", new JsonObject { ["threadId"] = 1, ["reason"] = "breakpoint" });
                break;
            case "stackTrace":
                Respond(request, new JsonObject
                {
                    ["stackFrames"] = new JsonArray(new JsonObject
                    {
                        ["id"] = 1,
                        ["name"] = "add",
                        ["line"] = 2,
                        ["source"] = new JsonObject { ["path"] = _program },
                    }),
                });
                break;
            case "scopes":
                Respond(request, new JsonObject
                {
                    ["scopes"] = new JsonArray(new JsonObject { ["name"] = "Locals", ["variablesReference"] = 2 }),
                });
                break;
            case "variables":
                Respond(request, new JsonObject
                {
                    ["variables"] = new JsonArray(
                        new JsonObject { ["name"] = "a", ["value"] = "2", ["type"] = "int", ["variablesReference"] = 0 },
                        new JsonObject { ["name"] = "b", ["value"] = "3", ["type"] = "int", ["variablesReference"] = 0 }),
                });
                break;
            case "evaluate":
                Respond(request, new JsonObject { ["result"] = "23", ["type"] = "int", ["variablesReference"] = 0 });
                break;
            case "continue":
                Respond(request, new JsonObject { ["allThreadsContinued"] = true });
                Event("output", new JsonObject { ["category"] = "stdout", ["output"] = "done 5\n" });
                Event("terminated", new JsonObject());
                break;
            case "disconnect":
                Respond(request);
                break;
            default:
                _adapter.Write(new JsonObject
                {
                    ["seq"] = 1,
                    ["type"] = "response",
                    ["request_seq"] = request["seq"]!.GetValue<int>(),
                    ["success"] = false,
                    ["command"] = command,
                    ["message"] = $"The fake debugger does not answer {command}.",
                });
                break;
        }
    }

    private void Respond(JsonObject request, JsonObject? body = null) => _adapter.Write(new JsonObject
    {
        ["seq"] = 1,
        ["type"] = "response",
        ["request_seq"] = request["seq"]!.GetValue<int>(),
        ["success"] = true,
        ["command"] = request["command"]!.GetValue<string>(),
        ["body"] = body ?? new JsonObject(),
    });

    private void Event(string name, JsonObject body) => _adapter.Write(new JsonObject
    {
        ["seq"] = 1,
        ["type"] = "event",
        ["event"] = name,
        ["body"] = body,
    });
}

/// <summary>An agent that asks to run one command and says whether it was allowed.</summary>
internal sealed class FakeCopilot : iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntime
{
    public Task<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotRuntimeStatus> GetStatusAsync(
        iTerminal.Application.DevelopmentStudio.Copilot.Settings.CopilotOptions options, CancellationToken cancellationToken = default) =>
        Task.FromResult(new iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotRuntimeStatus(true, "test", "ready", []));

    public Task<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntimeSession> StartSessionAsync(
        iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotSessionStart start, CancellationToken cancellationToken = default) =>
        Task.FromResult<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntimeSession>(new Session(start));

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private sealed class Session(iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotSessionStart start)
        : iTerminal.Application.DevelopmentStudio.Copilot.Runtime.ICopilotRuntimeSession
    {
        public async Task SendAsync(string prompt, Action<string> onMessage, Action<string> onActivity, CancellationToken cancellationToken = default)
        {
            var allowed = await start.Approve(new("shell", "rm temp"), cancellationToken);
            onMessage(allowed ? "allowed" : "refused");
        }

        public Task AbortAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotAgentInfo>> ListAgentsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<iTerminal.Application.DevelopmentStudio.Copilot.Runtime.CopilotAgentInfo>>([]);

        public Task SelectAgentAsync(string? name, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>A repository with one worktree beside its own folder, once a test names its root; until then no repository.</summary>
internal sealed class FakeWorktrees : iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.IGitWorktreeService
{
    public string? Root { get; set; }

    public List<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.GitWorktree> Trees { get; } =
    [
        new("/repo", "main", "1", false, false, false, false),
        new("/repo-one", "feature-one", "2", false, false, false, false),
    ];

    public Task<string?> FindRepositoryRootAsync(string folder, CancellationToken cancellationToken = default) => Task.FromResult(Root);

    public Task<IReadOnlyList<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.GitWorktree>> ListAsync(string repositoryRoot, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.GitWorktree>>([.. Trees]);

    public Task<iTerminal.Application.DevelopmentStudio.Copilot.Worktrees.GitWorktree> AddAsync(string repositoryRoot, string name, CancellationToken cancellationToken = default)
    {
        Trees.Add(new("/repo-" + name, name, "3", false, false, false, false));
        return Task.FromResult(Trees[^1]);
    }

    public Task RemoveAsync(string repositoryRoot, string worktreePath, CancellationToken cancellationToken = default)
    {
        Trees.RemoveAll(tree => tree.WorktreePath == worktreePath);
        return Task.CompletedTask;
    }
}

/// <summary>
/// The application's clock in the tests: the real one, moved on by the time a test advances it. An idle time of minutes passes at
/// once, and nothing else changes: the real clock still runs under it.
/// </summary>
internal sealed class IdleClock : iConsole.Services.ITimeProvider
{
    private readonly iConsole.Services.ITimeProvider _real = new iConsole.Services.SystemTimeProvider();
    private long _advancedMilliseconds;

    private long Advanced => Interlocked.Read(ref _advancedMilliseconds);

    public DateTime Now => _real.Now.AddMilliseconds(Advanced);

    public DateTime UtcNow => _real.UtcNow.AddMilliseconds(Advanced);

    public long MonotonicMilliseconds => _real.MonotonicMilliseconds + Advanced;

    /// <summary>Moves the clock on by <paramref name="duration"/>.</summary>
    public void Advance(TimeSpan duration) => Interlocked.Add(ref _advancedMilliseconds, (long)duration.TotalMilliseconds);

}
