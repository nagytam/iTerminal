using iTerminal.Infrastructure.Data;
using iTerminal.Domain.Model.Dotnet;
using ScreenBuffer = iConsole.Test.Core.ScreenBuffer;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet.Lsp;
using iTerminal.Application.DevelopmentStudio.Dialogs;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.Testing;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

namespace iTerminal.Application.DevelopmentStudio.Test.Dialogs;

[TestClass]
public class DevelopmentStudioDialogTest
{
    private static readonly DevelopmentProject Solution = new("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "/src/App.slnx");
    private static readonly DevelopmentProject App = new("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj", SolutionPath: "/src/App.slnx");
    private static readonly DevelopmentProject AppTest = new("App.Test", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App.Test/App.Test.csproj", IsTest: true, SolutionPath: "/src/App.slnx");
    private static readonly DevelopmentProject Script = new("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, "/src/tool.py");
    private static readonly DevelopmentProject Java = new("svc", DevelopmentLanguage.Java, DevelopmentProjectKind.JavaProject, "/src/svc/pom.xml");

    private static readonly SolutionInfo TwoProjects = new(
        "/src/App.slnx", "App", "/src",
        [
            new SolutionProject("App", "App/App.csproj", "/src/App/App.csproj"),
            new SolutionProject("App.Test", "App.Test/App.Test.csproj", "/src/App.Test/App.Test.csproj", IsTestProject: true),
        ]);

    private sealed record Harness(DevelopmentStudioDialog Dialog, FakeProcessRunner Runner, FakeDotnetSolutionService Dotnet, BreakpointStore Breakpoints);

    /// <summary>
    /// Opens the studio with the background build off unless the test passes its own settings: the forced command the test starts is then the
    /// only one its runner sees. A test of the background run saves its choice in the settings it passes.
    /// </summary>
    private static async Task<Harness> OpenAsync(IReadOnlyList<DevelopmentProject> items, FakeDotnetSolutionService? dotnet = null, string? solutionPath = null, FakeProcessRunner? runner = null, MainProgramStore? mainProgram = null, CSharpLanguageServer? server = null, FakeSettingsService? settings = null)
    {
        dotnet ??= new FakeDotnetSolutionService { Solution = TwoProjects, Sdks = [new DotnetSdk("9.0.100", "/sdk/9")] };
        runner ??= new FakeProcessRunner();
        var breakpoints = new BreakpointStore(new DevelopmentBreakpointRepository(new TestDatabase()));
        var dialog = new DevelopmentStudioDialog(new FakeWorkspaceScanner(items), runner, new DevelopmentWorkloads(), breakpoints, mainProgram ?? new MainProgramStore(), dotnet, TestTheme(), server ?? new CSharpLanguageServer(new FakeLanguageServer()), SyntaxHighlightingService.Default, new FakeSdkManager(), settings ?? SettingsWithAutoBuild(false), new FakeNuGetPackageService(), new FakePromptService(), new CopilotSessionManager(new SdkCopilotRuntime(), new GitWorktreeService(new FakeProcessRunner()), new FakeSettingsService()), new GitWorktreeService(new FakeProcessRunner()), new SdkCopilotRuntime(), new Moq.Mock<IBeepService>().Object, new DateTimeProviderService())
        {
            Folder = "/src",
        };
        if (solutionPath is not null) dialog.SolutionPath = solutionPath;
        await ShowAsync(dialog);
        return new Harness(dialog, runner, dotnet, breakpoints);
    }

    /// <summary>Waits for a forced command to finish. Each check runs one idle pass first, which applies the redraw the command asked for.</summary>
    private static async Task WaitIdleAsync(DevelopmentStudioDialog dialog) =>
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return !dialog.IsBusy;
        }, "the command to finish");

    /// <summary>
    /// Waits for a condition on the editor. A file read in the background is put in the editor on the UI thread's idle pass, so
    /// each check runs one idle pass first, as the application's loop does.
    /// </summary>
    private static async Task WaitUntilOpenAsync(DevelopmentStudioDialog dialog, Func<bool> condition, string because) =>
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return condition();
        }, because);

    private static async Task WaitForStatusAsync(DevelopmentStudioDialog dialog, string text) =>
        await WaitUntilAsync(() => dialog.Status.Contains(text, StringComparison.Ordinal), $"the status line to show '{text}'");

    [Timeout(60_000)]
    [TestMethod]
    public async Task ExplorerListsSolutionProjectsAndScriptsWithTestTags()
    {
        var harness = await OpenAsync([Solution, App, AppTest, Script, Java]);

        CollectionAssert.AreEqual(new[]
        {
            "▾ Solution  App",
            "  ▸ C#  App",
            "  ▸ C#  App.Test  [test]",
            "  Python  tool.py",
            "▸ Java  svc",
        }, harness.Dialog.ExplorerRows().ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpeningASolutionListsOnlyThatSolutionAndItsProjects()
    {
        var harness = await OpenAsync([Solution, App, AppTest, Script], solutionPath: "/src/App.slnx");

        CollectionAssert.AreEqual(new[] { "▾ Solution  App", "  ▸ C#  App", "  ▸ C#  App.Test  [test]" }, harness.Dialog.ExplorerRows().ToArray());
        Assert.AreEqual(Path.GetDirectoryName("/src/App.slnx"), harness.Dialog.Folder);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LeftAndRightCollapseAndExpandTheSolutionAndItsProjects()
    {
        var harness = await OpenAsync([Solution, App, AppTest, Script]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));
        CollectionAssert.AreEqual(new[] { "▸ Solution  App", "  Python  tool.py" }, harness.Dialog.ExplorerRows().ToArray(), "Left collapses the solution under the cursor");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        CollectionAssert.AreEqual(new[]
        {
            "▾ Solution  App",
            "  ▸ C#  App",
            "  ▸ C#  App.Test  [test]",
            "  Python  tool.py",
        }, harness.Dialog.ExplorerRows().ToArray(), "Right expands it again");

        // A script has nothing to expand: Right leaves the list as it is.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        Assert.AreEqual(4, harness.Dialog.ExplorerRows().Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAProjectListsItsFilesAndFoldersAndLeavesOutAnotherProjectsFolder()
    {
        string folder = NewProjectFolder();
        try
        {
            var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, Path.Combine(folder, "App.csproj"));
            var nested = new DevelopmentProject("Lib", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, Path.Combine(folder, "Lib", "Lib.csproj"));
            var harness = await OpenAsync([project, nested]);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter, '\r'));
            await WaitUntilAsync(() => !harness.Dialog.ExplorerRows().Any(row => row.Contains("reading the folder", StringComparison.Ordinal)), "the project folder to be read");

            CollectionAssert.AreEqual(new[]
            {
                "▾ C#  App",
                "  ▸ Properties",
                "    App.csproj",
                "    Program.cs",
                "▸ C#  Lib",
            }, harness.Dialog.ExplorerRows().ToArray(), "the Lib folder is drawn under its own project, not under App");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MMakesTheMainProgramAndCtrlF5RunsItWhateverTheCursorIs()
    {
        var runner = new FakeProcessRunner();
        var mainProgram = new MainProgramStore();
        var harness = await OpenAsync([Solution, App, AppTest], runner: runner, mainProgram: mainProgram);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.IsTrue(harness.Dialog.Status.Contains("cannot be the Main program", StringComparison.Ordinal), "a solution is not a Main program");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.AreEqual("/src/App/App.csproj", mainProgram.Path);
        Assert.AreEqual("  ▸ C#  App  [main]", harness.Dialog.ExplorerRows()[1]);

        // Ctrl+F5 runs the Main program, not the project under the cursor.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5, control: true));
        await WaitIdleAsync(harness.Dialog);
        Assert.IsTrue(runner.Commands.Single().Arguments.Contains("/src/App/App.csproj"));

        // The choice survives closing the studio: a new dialog on the same store shows it.
        var reopened = await OpenAsync([Solution, App, AppTest], mainProgram: mainProgram);
        Assert.AreEqual("  ▸ C#  App  [main]", reopened.Dialog.ExplorerRows()[1]);

        await reopened.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await reopened.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.AreEqual(string.Empty, mainProgram.Path, "a second M on the Main program clears it");
        Assert.AreEqual("  ▸ C#  App", reopened.Dialog.ExplorerRows()[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MRefusesALibraryButAcceptsAConsoleAndAWebProject()
    {
        var library = new DevelopmentProject("Lib", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/Lib/Lib.csproj", SolutionPath: "/src/App.slnx", Output: DotNetOutputKind.Library);
        var web = new DevelopmentProject("Site", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/Site/Site.csproj", SolutionPath: "/src/App.slnx", Output: DotNetOutputKind.Web);
        var mainProgram = new MainProgramStore();
        var harness = await OpenAsync([Solution, library, web, App], mainProgram: mainProgram);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.AreEqual(string.Empty, mainProgram.Path, "a library has no program to start");
        Assert.IsTrue(harness.Dialog.Status.Contains("no program to start", StringComparison.Ordinal));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.AreEqual("/src/Site/Site.csproj", mainProgram.Path, "a web project can be the Main program");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AKeyWithNothingUnderTheCursorSaysWhatToDoNext()
    {
        var harness = await OpenAsync([]);

        // An empty folder has no row under the cursor: M and Enter both need one, and the status says how to get one.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.M, 'm'));
        Assert.IsTrue(harness.Dialog.Status.Contains("Select an item first", StringComparison.Ordinal), harness.Dialog.Status);
        Assert.IsTrue(harness.Dialog.Status.Contains("move the cursor onto", StringComparison.Ordinal), "the status names the action that selects an item");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        Assert.IsTrue(harness.Dialog.Status.Contains("Move the cursor onto a project or a script", StringComparison.Ordinal), harness.Dialog.Status);
    }

    /// <summary>A folder with <c>App/App.csproj</c>, a <c>Program.cs</c>, a <c>Properties</c> folder and a nested <c>Lib</c> project.</summary>
    private static string NewProjectFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudioTree_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(folder, "Properties"));
        Directory.CreateDirectory(Path.Combine(folder, "Lib"));
        File.WriteAllText(Path.Combine(folder, "App.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(folder, "Program.cs"), "class Program {}");
        File.WriteAllText(Path.Combine(folder, "Properties", "launchSettings.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "Lib", "Lib.csproj"), "<Project />");
        return folder;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BuildOnTheSolutionRunsTheSelectedSdkHostAndWritesItsOutput()
    {
        var runner = new FakeProcessRunner { Output = ["Build succeeded."] };
        var harness = await OpenAsync([Solution, App, AppTest], runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        var command = runner.Commands.Single();
        Assert.AreEqual(new DotnetSdk("9.0.100", "/sdk/9").HostPath, command.FileName);
        CollectionAssert.AreEqual(new[] { "build", "/src/App.slnx", "-c", "Debug" }, command.Arguments.ToArray());
        CollectionAssert.Contains(harness.Dialog.OutputLines.ToList(), "Build succeeded.");
        await WaitForStatusAsync(harness.Dialog, "build succeeded");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BuildOfASolutionUnderAGlobalJsonRunsOnTheSdkItPins_NotTheChosenOne()
    {
        string root = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "global.json"), """{ "sdk": { "version": "8.0.400" } }""");
            var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, Path.Combine(root, "App.slnx"));
            var dotnet = new FakeDotnetSolutionService
            {
                Solution = TwoProjects,
                Sdks = [new DotnetSdk("9.0.100", "/sdk/9"), new DotnetSdk("8.0.400", "/sdk/8")],
            };
            var runner = new FakeProcessRunner();
            var harness = await OpenAsync([solution], dotnet: dotnet, runner: runner);
            Assert.AreEqual("9.0.100", harness.Dialog.SelectedSdk!.Version, "V's choice is the newest stable SDK");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
            await WaitIdleAsync(harness.Dialog);

            Assert.AreEqual(new DotnetSdk("8.0.400", "/sdk/8").HostPath, runner.Commands.Single().FileName);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BuildOfAProjectWhosePinnedSdkIsNotInstalledRunsNothingAndSaysWhy()
    {
        string root = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "global.json"), """{ "sdk": { "version": "7.0.100" } }""");
            var solution = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, Path.Combine(root, "App.slnx"));
            var runner = new FakeProcessRunner();
            var harness = await OpenAsync([solution], runner: runner);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
            await WaitIdleAsync(harness.Dialog);

            Assert.AreEqual(0, runner.Commands.Count);
            StringAssert.Contains(harness.Dialog.Status, "needs .NET SDK 7.0.100");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SWritesTheSbomAsXmlByDefaultAndAsJsonAfterF()
    {
        var dotnet = new FakeDotnetSolutionService { Solution = TwoProjects, Sdks = [] };
        var harness = await OpenAsync([Solution, App, AppTest], dotnet: dotnet);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.S, 's'));
        await WaitForStatusAsync(harness.Dialog, "Wrote an SBOM");
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F, 'f'));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.S, 's'));
        await WaitUntilAsync(() => dotnet.SbomRequests.Count == 2, "the second SBOM");

        CollectionAssert.AreEqual(new[] { SbomFormat.Xml, SbomFormat.Json }, dotnet.SbomRequests.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task VCyclesTheSdkAndTheNextCommandRunsOnIt()
    {
        var dotnet = new FakeDotnetSolutionService
        {
            Solution = TwoProjects,
            Sdks = [new DotnetSdk("9.0.100", "/sdk/9"), new DotnetSdk("8.0.400", "/sdk/8")],
        };
        var runner = new FakeProcessRunner();
        var harness = await OpenAsync([Solution, App, AppTest], dotnet: dotnet, runner: runner);
        Assert.AreEqual("9.0.100", harness.Dialog.SelectedSdk!.Version, "the newest stable SDK is the default");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.V, 'v'));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        Assert.AreEqual(Path.Combine("/sdk/8", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"), runner.Commands.Single().FileName);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SdksOfOneInstallRootAreEachChosenWithVAndSavedWithTheirVersion()
    {
        // Every SDK of one install shares its dotnet host, so the choice is kept by version as well as by host.
        var dotnet = new FakeDotnetSolutionService
        {
            Solution = TwoProjects,
            Sdks = [new DotnetSdk("11.0.100", "/usr/lib/dotnet"), new DotnetSdk("10.0.115", "/usr/lib/dotnet")],
        };
        var settings = new FakeSettingsService();
        var harness = await OpenAsync([Solution, App, AppTest], dotnet: dotnet, settings: settings);
        Assert.AreEqual("11.0.100", harness.Dialog.SelectedSdk!.Version, "both SDKs are listed, and the newest is the default");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.V, 'v'));

        Assert.AreEqual("10.0.115", harness.Dialog.SelectedSdk!.Version);
        Assert.AreEqual("10.0.115", settings.Get(StudioSettings.SdkVersionKey));
        Assert.AreEqual(Path.Combine("/usr/lib/dotnet", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"), settings.Get(StudioSettings.SdkHostKey));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATestRunSumsTheVsTestTotalsOfItsTargets()
    {
        var runner = new FakeProcessRunner
        {
            Output = ["Passed!  - Failed: 0, Passed: 4, Skipped: 1, Total: 5, Duration: 1 s - App.Test.dll"],
        };
        var harness = await OpenAsync([Solution, App, AppTest], runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.T, 't'));
        await WaitIdleAsync(harness.Dialog);

        StringAssert.StartsWith(harness.Dialog.Status, "Tests: 4 passed, 0 failed, 1 skipped. Elapsed ");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CleanOfAPythonScriptRemovesItsCacheFolders()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        string cache = Path.Combine(folder, "__pycache__");
        Directory.CreateDirectory(cache);
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, Path.Combine(folder, "tool.py"));
            var harness = await OpenAsync([script]);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.C, 'c'));

            await WaitForStatusAsync(harness.Dialog, "Removed 1 cache folders");
            Assert.IsFalse(Directory.Exists(cache));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BuildOfAJavaProjectRunsMaven()
    {
        var runner = new FakeProcessRunner();
        var harness = await OpenAsync([Java], runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        var command = runner.Commands.Single();
        Assert.AreEqual("mvn", command.FileName);
        CollectionAssert.AreEqual(new[] { "-B", "-q", "compile" }, command.Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ALiveErrorShowsInTheErrorListAndAsAGutterMarkOnItsLine()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "class P\n{\n    int x = \"ERROR\";\n}\n");
        try
        {
            var fake = new FakeLanguageServer
            {
                Diagnostics = (uri, text) => text.Contains("ERROR", StringComparison.Ordinal)
                    ? [FakeLanguageServer.Diagnostic(2, 12, 1, "CS0029", "Cannot implicitly convert")]
                    : [],
            };
            await using var server = new CSharpLanguageServer(fake);
            var script = new DevelopmentProject("Program.cs", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Script, path);
            // The background build is off, so only the language server's diagnostics reach the Error List.
            var harness = await OpenAsync([script], settings: SettingsWithAutoBuild(false), server: server);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            // The dialog reads the server on its idle pass, as it does in the application.
            await WaitUntilAsync(() =>
            {
                harness.Dialog.OnIdle();
                return harness.Dialog.ErrorLines.Any(line => line.Contains("error CS0029", StringComparison.Ordinal));
            }, "the live error to reach the Error List");

            // The marks are rebuilt on the idle pass that sees the server's new version, one pass after the Error List has the error.
            await WaitUntilAsync(() =>
            {
                harness.Dialog.OnIdle();
                return harness.Dialog.EditorMark(3) == "!";
            }, "the line with the error to get the error mark");
            Assert.AreEqual("!", harness.Dialog.EditorMark(3), "the line with the error has the error mark");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ABreakpointShowsBeforeALiveErrorOnTheSameLine()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "class P\n{\n    int x = \"ERROR\";\n}\n");
        try
        {
            var fake = new FakeLanguageServer
            {
                Diagnostics = (uri, text) => text.Contains("ERROR", StringComparison.Ordinal)
                    ? [FakeLanguageServer.Diagnostic(2, 12, 1, "CS0029", "Cannot implicitly convert")]
                    : [],
            };
            await using var server = new CSharpLanguageServer(fake);
            var script = new DevelopmentProject("Program.cs", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script], server: server);
            harness.Breakpoints.Toggle(path, 3);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            await WaitUntilAsync(() =>
            {
                harness.Dialog.OnIdle();
                return harness.Dialog.ErrorLines.Any(line => line.Contains("error CS0029", StringComparison.Ordinal));
            }, "the live error to reach the Error List");

            Assert.AreEqual("●", harness.Dialog.EditorMark(3), "the breakpoint wins over the error mark on its line");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F9SetsABreakpointOnTheCursorLineOfTheOpenFile()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "print('hi')\nprint('bye')\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Any(line => line.Contains("print('hi')", StringComparison.Ordinal)), "the file to open");
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F9));

            Assert.IsTrue(harness.Breakpoints.Contains(path, 1));
            Assert.AreEqual("●", harness.Dialog.EditorMark(1));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DSwitchesToReleaseWhereF5RefusesToDebugAndBuildsInRelease()
    {
        var app = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/App/App.csproj");
        var runner = new FakeProcessRunner();
        var harness = await OpenAsync([app], runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.D, 'd'));
        await WaitForStatusAsync(harness.Dialog, "Build configuration: Release");
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));
        await WaitForStatusAsync(harness.Dialog, "Debugging is disabled");

        Assert.IsFalse(harness.Dialog.IsDebugging);
        Assert.AreEqual(0, runner.Commands.Count, "a refused debug starts no build");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        CollectionAssert.AreEqual(new[] { "build", "/src/App/App.csproj", "-c", "Release" }, runner.Commands.Single().Arguments.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task DebuggingPowerShellSaysItIsNotOffered()
    {
        var script = new DevelopmentProject("tool.ps1", DevelopmentLanguage.PowerShell, DevelopmentProjectKind.Script, "/src/tool.ps1");
        var harness = await OpenAsync([script]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));
        await WaitForStatusAsync(harness.Dialog, "is not available");

        StringAssert.Contains(harness.Dialog.Status, "PowerShell");
        Assert.IsFalse(harness.Dialog.IsDebugging);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheHintsNameTheDebuggerKeysOfVisualStudio()
    {
        var harness = await OpenAsync([Solution]);
        var keys = harness.Dialog.GetKeyHints().Select(hint => hint.Key).ToList();

        CollectionAssert.IsSubsetOf(new[] { "F5", "Ctrl+F5", "Shift+F5", "F9", "F10 / F11", "Shift+F11", "Shift+Left / Right", "V", "S / F" }, keys);
    }

    /// <summary>The row and column of the first screen line that holds <paramref name="text"/>.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task TheEditorColoursTheKeywordsStringsAndCommentsOfTheOpenSource()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "def greet():\n    return 'hi'  # note\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Any(line => line.Contains("return", StringComparison.Ordinal)), "the file to open");

            // The cursor starts on line 1 and the selected row is drawn in the selection colours, so the test reads line 2.
            var screen = Render(harness.Dialog);
            var keyword = Locate(screen, "return");
            var text = Locate(screen, "'hi'");
            var comment = Locate(screen, "# note");
            Assert.AreEqual(SyntaxPalette.Default.Keyword, screen.ForegroundAt(keyword.Column, keyword.Row), "the keyword is coloured as one");
            Assert.AreEqual(SyntaxPalette.Default.String, screen.ForegroundAt(text.Column, text.Row), "the string is coloured as one");
            Assert.AreEqual(SyntaxPalette.Default.Comment, screen.ForegroundAt(comment.Column, comment.Row), "the comment is coloured as one");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Whether the text is on the screen anywhere, without failing when it is not.</summary>
    private static bool Shows(ScreenBuffer screen, string text) =>
        Enumerable.Range(0, (int)iTerminal.Core.Test.Helper.UiTestHelper.ScreenSize.Height).Any(row => screen.Line(row).Contains(text, StringComparison.Ordinal));

    private static (int Row, int Column) Locate(ScreenBuffer screen, string text)
    {
        for (int row = 0; row < iTerminal.Core.Test.Helper.UiTestHelper.ScreenSize.Height; row++)
        {
            int column = screen.Line(row).IndexOf(text, StringComparison.Ordinal);
            if (column >= 0) return (row, column);
        }

        Assert.Fail($"'{text}' is not on the screen");
        return (-1, -1);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSolutionExplorerIsOnTheLeftTheEditorInTheCentreAndTheOutputPanelAtTheBottom()
    {
        var harness = await OpenAsync([Solution, App]);

        var screen = Render(harness.Dialog);

        var source = Locate(screen, " Copilot chat");
        var explorer = Locate(screen, " Solution Explorer");
        var output = Locate(screen, " Output ");
        Assert.AreEqual(source.Row, explorer.Row, "the Source panel and the explorer share the top band");
        Assert.IsTrue(explorer.Column < iTerminal.Core.Test.Helper.UiTestHelper.ScreenSize.Width / 2, "the Solution Explorer is the left column");
        Assert.IsTrue(source.Column > explorer.Column + 10, "the Copilot chat is in the centre, to the right of the Explorer");
        Assert.IsTrue(output.Row > explorer.Row + 5, "the output panel sits below the panes");
        Assert.AreEqual(1, output.Column, "the output tabs start at the left edge of the dialog, inside the frame");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSourcePanelShowsTheCopilotChatByDefaultAndTheEditorOnE()
    {
        var harness = await OpenAsync([Solution, App]);
        Assert.IsTrue(Shows(Render(harness.Dialog), " Copilot chat"), "the Copilot chat is the default view");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.E));

        Assert.IsTrue(Shows(Render(harness.Dialog), " Source"), "E shows the editor, which has no file open yet");
        Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "E puts the focus on the Source panel");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileOpenedFromTheExplorerReplacesTheCopilotChatInTheSourcePanel()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "def greet():\n    return 'hi'\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);
            Assert.IsTrue(Shows(Render(harness.Dialog), " Copilot chat"), "the Copilot chat is shown before a file opens");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Any(line => line.Contains("return", StringComparison.Ordinal)), "the file to open");

            var screen = Render(harness.Dialog);
            Assert.IsFalse(Shows(screen, " Copilot chat"), "the file replaces the chat in the Source panel");
            Assert.IsTrue(Shows(screen, "Ln 1, Col 1"), "the editor's band shows the file's cursor");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7CyclesTheOutputPanelTabsAndLeavesTheEditorOnTheSource()
    {
        var harness = await OpenAsync([Solution]);
        var editorBefore = harness.Dialog.EditorLines.ToList();

        // Output, Errors, Analysis, then Debug: the Errors and Analysis tabs sit between Output and Debug.
        for (int i = 0; i < 3; i++) await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));

        CollectionAssert.Contains(harness.Dialog.OutputLines.ToList(), "Watch", "F7 three times moves the output panel to the debug tab");
        CollectionAssert.AreEqual(editorBefore, harness.Dialog.EditorLines.ToList(), "the editor keeps the source");

        // Debug, Coverage, Profile, then back to Output.
        for (int i = 0; i < 3; i++) await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));

        CollectionAssert.AreEqual(editorBefore, harness.Dialog.EditorLines.ToList(), "the editor keeps the source through the whole cycle");
        CollectionAssert.DoesNotContain(harness.Dialog.OutputLines.ToList(), "Watch", "six presses come back to the output log");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NRunsTheCodeAnalysisAndListsItsFindingsOnTheAnalysisTab()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "one\ntwo\nthree\nfour\n");
        try
        {
            // The analyzers report the same warning once per target framework: it is listed once.
            var runner = new FakeProcessRunner
            {
                Output =
                [
                    $"{path}(3,5): warning CA1822: Member 'Run' does not access instance data [App.csproj]",
                    $"{path}(3,5): warning CA1822: Member 'Run' does not access instance data [App.csproj]",
                    $"{path}(4,1): error CS1002: ; expected [App.csproj]",
                ],
            };
            var settings = new FakeSettingsService();
            var harness = await OpenAsync([Solution, App], runner: runner, settings: settings);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.N, 'n'));
            await WaitIdleAsync(harness.Dialog);

            Assert.IsTrue(harness.Runner.Commands.Single().Arguments.Contains("--no-incremental"), "the analysis builds without the incremental cache, so the analyzers run");
            Assert.AreEqual(StudioPanelKind.Output, harness.Dialog.FocusedPanel, "the Analysis tab takes the focus");

            var lines = harness.Dialog.OutputLines.ToList();
            Assert.AreEqual(3, lines.Count, "the summary, then one row per finding");
            StringAssert.Contains(lines[0], "1 error(s), 1 warning(s)", "the summary counts the findings");
            CollectionAssert.Contains(lines, $"{path}(3,5): warning CA1822: Member 'Run' does not access instance data [App.csproj]");
            Assert.IsTrue(StudioSettings.DecodeDurations(settings.Get(StudioSettings.AnalysisDurationsKey)).ContainsKey(Solution.Path), "the time it took is kept as the next estimate");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAnAnalysisFindingOpensItsFileAtItsLine()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "one\ntwo\nthree\nfour\n");
        try
        {
            var runner = new FakeProcessRunner { Output = [$"{path}(3,5): warning CA1822: Member 'Run' does not access instance data [App.csproj]"] };
            var harness = await OpenAsync([Solution, App], runner: runner);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.N, 'n'));
            await WaitIdleAsync(harness.Dialog);

            // Row 0 is the summary, so the finding is one Down away.
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.CursorLineNumber == 3, $"the editor to open the file at line 3 (opened: {harness.Dialog.CursorLineNumber}, status: {harness.Dialog.Status})");
            StringAssert.Contains(harness.Dialog.EditorLines[2], "three");
            Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "the opened file takes the focus");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static DockSide SideOf(DevelopmentStudioDialog dialog, StudioPanelKind kind) =>
        dialog.Panels.Single(panel => panel.Kind == kind).Side;

    private static int PercentOf(DevelopmentStudioDialog dialog, StudioPanelKind kind) =>
        dialog.Panels.Single(panel => panel.Kind == kind).Percent;

    /// <summary>Tab (the Tab command's own move) until the focus is on the panel, or fails after the four panels.</summary>
    private static void FocusPanel(DevelopmentStudioDialog dialog, StudioPanelKind kind)
    {
        for (int i = 0; i < 4 && dialog.FocusedPanel != kind; i++)
        {
            dialog.OnHandleTabForward();
        }

        Assert.AreEqual(kind, dialog.FocusedPanel, $"Tab reaches the {kind} panel");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheSolutionExplorerHasTheFocusWhenTheStudioOpens()
    {
        var harness = await OpenAsync([Solution, App]);

        Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheStudioOpensOnTheSolutionExplorerEvenAfterF6ChangedTheViewLastTime()
    {
        var settings = new FakeSettingsService();
        var first = await OpenAsync([Solution, App], settings: settings);
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        Assert.IsFalse(first.Dialog.ExplorerRows().Any(row => row.Contains("Solution", StringComparison.Ordinal)), "F6 moved the view to the Test Explorer");
        Assert.IsNull(settings.Get(StudioSettings.ExplorerModeKey), "F6 does not save the view as the start-up one");

        var second = await OpenAsync([Solution, App], settings: settings);

        Assert.IsTrue(second.Dialog.ExplorerRows()[0].Contains("Solution", StringComparison.Ordinal), "the studio opens on the Solution Explorer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F6AfterTheSolutionExplorerOpensTheTestAndFileExplorersInTurn()
    {
        var harness = await OpenAsync([Solution, App]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        Assert.IsTrue(harness.Dialog.Status.StartsWith("Test Explorer:", StringComparison.Ordinal), "the first F6 shows the Test Explorer");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        Assert.IsTrue(harness.Dialog.Status.StartsWith("File Explorer:", StringComparison.Ordinal), "the second F6 shows the File Explorer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheLayoutSbomFormatAndOutputTabAreKeptForTheNextOpening()
    {
        var settings = new FakeSettingsService();
        var first = await OpenAsync([Solution, App], settings: settings);

        // F8 and Left move the focused Explorer to the empty left edge; F8 ends the layout mode.
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F, 'f'));

        var second = await OpenAsync([Solution, App], settings: settings);

        Assert.AreEqual(DockSide.Left, SideOf(second.Dialog, StudioPanelKind.Explorer), "the Explorer keeps the edge it was moved to");
        Assert.AreEqual(DockSide.Fill, SideOf(second.Dialog, StudioPanelKind.Editor), "the centre is still the editor");
        Assert.AreEqual("Errors", settings.Get(StudioSettings.OutputTabKey), "the output tab is saved");

        // The SBOM format was saved as JSON, so the next F switches it back to XML.
        Assert.AreEqual("Json", settings.Get(StudioSettings.SbomFormatKey));
        await second.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F, 'f'));
        Assert.AreEqual("Xml", settings.Get(StudioSettings.SbomFormatKey), "the SBOM format is restored on opening");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheExplorerExpansionAndCursorRowAreKeptForTheNextOpening()
    {
        // The background build is off: the only command the second studio runs is the one B starts.
        var settings = new FakeSettingsService();
        settings.Set(StudioSettings.AutoBuildTestKey, "false");
        var firstRunner = new FakeProcessRunner();
        var first = await OpenAsync([Solution, App, AppTest, Script, Java], runner: firstRunner, settings: settings);

        // Left collapses the solution under the cursor; Down moves onto the script below it.
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));
        await first.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        first.Dialog.OnIdle();

        Assert.AreEqual("/src/tool.py", settings.Get(StudioSettings.SelectedPathKey), "the cursor row is saved");
        Assert.AreEqual(0, StudioSettings.DecodeList(settings.Get(StudioSettings.ExpandedFoldersKey)).Count, "the collapsed solution is saved as collapsed");

        var secondRunner = new FakeProcessRunner();
        var second = await OpenAsync([Solution, App, AppTest, Script, Java], runner: secondRunner, settings: settings);

        CollectionAssert.Contains(second.Dialog.ExplorerRows().ToList(), "▸ Solution  App", "the solution stays collapsed");
        Assert.IsFalse(second.Dialog.ExplorerRows().Any(row => row.Contains("App.Test", StringComparison.Ordinal)), "its projects stay hidden");

        // B builds the item under the cursor, so the saved row is the one it builds.
        await second.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(second.Dialog);
        CollectionAssert.Contains(secondRunner.Commands.Single().Arguments.ToList(), "/src/tool.py", "the cursor is back on the script");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACommandsElapsedTimeIsWrittenToTheOutputAndTheStatus()
    {
        var runner = new FakeProcessRunner { Output = ["Build succeeded."] };
        // The background build is off: its own outcome would replace the forced build's status line after it.
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(false), runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        string elapsed = harness.Dialog.OutputLines.Single(line => line.StartsWith("Elapsed ", StringComparison.Ordinal));
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(elapsed, @"^Elapsed \d+:\d{2}$"), $"'{elapsed}' is the elapsed time");
        Assert.IsTrue(harness.Dialog.Status.EndsWith(elapsed, StringComparison.Ordinal), "the status line ends with the same elapsed time");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheErrorListCollectsTheErrorsAndWarningsOfACommandOnce()
    {
        var runner = new FakeProcessRunner
        {
            Output =
            [
                "/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]",
                "/src/App/Program.cs(5,9): warning CS0168: The variable 'x' is declared but never used [/src/App/App.csproj]",
                "Build FAILED.",
                "/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]",
                "    1 Error(s)",
            ],
        };
        // The background build is off: its run would add its own copy of the output to the same list.
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        CollectionAssert.AreEqual(new[]
        {
            "/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]",
            "/src/App/Program.cs(5,9): warning CS0168: The variable 'x' is declared but never used [/src/App/App.csproj]",
        }, harness.Dialog.ErrorLines.ToList(), "MSBuild prints the error again in its summary, and the list shows it once");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheErrorListStartsOverWithTheNextCommand()
    {
        var runner = new FakeProcessRunner { Output = ["/src/App/Program.cs(3,5): error CS1002: ; expected"] };
        // The background build is off, so the Error List holds the forced builds' errors alone.
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);
        Assert.AreEqual(1, harness.Dialog.ErrorLines.Count);

        runner.Output = ["Build succeeded."];
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        CollectionAssert.AreEqual(Array.Empty<string>(), harness.Dialog.ErrorLines.ToList());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAnErrorOpensItsFileAtTheLine()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "one\ntwo\nthree\nfour\n");
        try
        {
            var runner = new FakeProcessRunner { Output = [$"{path}(3,5): error CS1002: ; expected"] };
            var harness = await OpenAsync([Solution, App], runner: runner);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
            await WaitIdleAsync(harness.Dialog);

            // The Errors tab of the output panel: focus the panel, then F7 from Output to Errors.
            FocusPanel(harness.Dialog, StudioPanelKind.Output);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
            Assert.AreEqual(1, harness.Dialog.ErrorLines.Count, "the build's error is listed for the Errors tab");
            CollectionAssert.Contains(harness.Dialog.OutputLines.ToList(), $"{path}(3,5): error CS1002: ; expected", "F7 shows the Errors tab in the output panel");
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.CursorLineNumber == 3, $"the editor to open the file at line 3 (opened: {harness.Dialog.CursorLineNumber}, focus: {harness.Dialog.FocusedPanel}, status: {harness.Dialog.Status})");
            StringAssert.Contains(harness.Dialog.EditorLines[2], "three");
            Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "the opened file takes the focus");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileOpenedFromTheErrorListHasTheFocusAndTakesTyping()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "one\ntwo\nthree\nfour\n");
        try
        {
            var runner = new FakeProcessRunner { Output = [$"{path}(3,5): error CS1002: ; expected"] };
            var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
            await WaitIdleAsync(harness.Dialog);
            FocusPanel(harness.Dialog, StudioPanelKind.Output);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.CursorLineNumber == 3, "the editor to open the file at line 3");

            // No FocusPanel here: the file the user just opened has the focus without another key.
            Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "the opened file has the focus without another key");
            var before = harness.Dialog.EditorLines.ToList();
            await harness.Dialog.HandleKeyEventAsync(Char('X'));
            // The editor is read-only: a key pressed there does not change the file.
            CollectionAssert.AreEqual(before, harness.Dialog.EditorLines.ToList(), "a key pressed in the read-only editor does not change the file");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F8StartsThePanelLayoutAndArrowsMoveTheFocusedPanelToAnEmptyEdge()
    {
        var harness = await OpenAsync([Solution, App]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));
        Assert.IsTrue(harness.Dialog.IsLayoutMode);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));

        Assert.AreEqual(DockSide.Left, SideOf(harness.Dialog, StudioPanelKind.Explorer));
        Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel, "the panel keeps the focus when it moves");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnArrowMovesThePanelOntoAnEmptyEdge()
    {
        var harness = await OpenAsync([Solution, App]);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.UpArrow));

        Assert.AreEqual(DockSide.Top, SideOf(harness.Dialog, StudioPanelKind.Explorer));
        Assert.AreEqual(DockSide.Bottom, SideOf(harness.Dialog, StudioPanelKind.Output), "the output panel keeps its edge");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheCentrePanelCannotLeaveTheCentreForAnEmptyEdge()
    {
        var harness = await OpenAsync([Solution, App]);
        FocusPanel(harness.Dialog, StudioPanelKind.Editor);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        // The Explorer holds the left edge, so the right edge is the empty one the centre cannot move to.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));

        Assert.AreEqual(DockSide.Fill, SideOf(harness.Dialog, StudioPanelKind.Editor));
        StringAssert.Contains(harness.Dialog.Status, "swap places");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftArrowsMoveTheInnerBorderOfAnEdgePanel()
    {
        var harness = await OpenAsync([Solution, App]);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow, shift: true));
        Assert.AreEqual(39, PercentOf(harness.Dialog, StudioPanelKind.Explorer), "the Explorer is on the left, so Shift+Right grows it");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow, shift: true));
        Assert.AreEqual(39, PercentOf(harness.Dialog, StudioPanelKind.Explorer), "the arrow along the panel's edge does nothing");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftArrowsDoNotResizeTheCentrePanel()
    {
        var harness = await OpenAsync([Solution, App]);
        FocusPanel(harness.Dialog, StudioPanelKind.Editor);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow, shift: true));

        StringAssert.Contains(harness.Dialog.Status, "fills what the edges leave");
        Assert.AreEqual(DockSide.Fill, SideOf(harness.Dialog, StudioPanelKind.Editor));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscEndsThePanelLayoutWithoutClosingTheDialog()
    {
        var harness = await OpenAsync([Solution, App]);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(harness.Dialog.IsLayoutMode);
        Assert.IsTrue(harness.Dialog.IsVisible, "Esc ends the layout mode, and the studio stays open");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscDoesNotCloseTheStudio()
    {
        var harness = await OpenAsync([Solution, App]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsTrue(harness.Dialog.IsVisible, "Esc does not close the studio");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlWClosesTheStudio()
    {
        var harness = await OpenAsync([Solution, App]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.W, 'w', control: true));

        Assert.IsFalse(harness.Dialog.IsVisible, "Ctrl+W closes the studio");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClosingTheStudioCancelsTheBackgroundRunSoReopeningDoesNotBuildTwice()
    {
        var runner = new FakeProcessRunner { HoldUntilCancelled = true };
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => runner.Commands.Count == 1, "the background build to start");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.W, 'w', control: true));

        await WaitUntilAsync(() => runner.CancelledCommands == 1, "the background build to be cancelled when the studio closes");
        Assert.AreEqual(1, runner.Commands.Count, "no run starts after the studio has closed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheHotKeyBarListsTheCommandsOfThePanelThatHasTheFocus()
    {
        var harness = await OpenAsync([Solution, App]);

        // The explorer has the focus when the studio opens: its commands include the ones only it takes. The row shows the
        // keys of the held modifier, as the main bar does, so Ctrl+, is not in the plain row.
        var explorer = harness.Dialog.HotKeyCommands;
        CollectionAssert.Contains(explorer.ToList(), "Enter-Open");
        CollectionAssert.Contains(explorer.ToList(), "U-NuGet");
        CollectionAssert.DoesNotContain(explorer.ToList(), "Ctrl-,-Settings", "the Ctrl keys show only while Ctrl is held");

        // The Debug tab of the output panel lists the debugger's keys, and the explorer's do not appear there.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);
        for (int press = 0; press < 3; press++) await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));

        Assert.AreEqual(StudioPanelKind.Output, harness.Dialog.FocusedPanel, "the output panel has the focus after a command");
        var debug = harness.Dialog.HotKeyCommands.ToList();
        CollectionAssert.Contains(debug, "Del-Remove");
        CollectionAssert.Contains(debug, "F5-Start");
        CollectionAssert.DoesNotContain(debug, "Enter-Open");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F2F3AndF4FocusTheSolutionExplorerTheEditorAndTheOutputPanel()
    {
        var harness = await OpenAsync([Solution, App]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F4));
        Assert.AreEqual(StudioPanelKind.Output, harness.Dialog.FocusedPanel, "F4 focuses the output panel");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F3));
        Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "F3 focuses the editor");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F2));
        Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel, "F2 focuses the Solution Explorer");
        CollectionAssert.Contains(harness.Dialog.HotKeyCommands.ToList(), "U-NuGet", "the explorer's bar is back");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TabIndentsInTheEditorAndF2LeavesIt()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "one\ntwo\nthree\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Contains("three"), "the file to open");
            var before = harness.Dialog.EditorLines.ToList();

            // The editor is read-only, so Tab does not indent; it is not an editing key any more.
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Tab));
            CollectionAssert.AreEqual(before, harness.Dialog.EditorLines.ToList(), "Tab does not change a read-only file");
            Assert.IsFalse(harness.Dialog.HotKeyCommands.Any(command => command.Contains("indent", StringComparison.Ordinal)), "the editor's bar offers no indent");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F2));
            Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel, "F2 leaves the editor for the Solution Explorer");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ShiftF7CyclesTheOutputTabsBackwards()
    {
        var harness = await OpenAsync([Solution]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F4));
        await harness.Dialog.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.F7, true, false, false));
        Assert.AreEqual(DevelopmentStudioDialog.OutputTab.Profile, harness.Dialog.ActiveOutputTab, "Shift+F7 from Output goes back to the last tab, Profile");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
        Assert.AreEqual(DevelopmentStudioDialog.OutputTab.Output, harness.Dialog.ActiveOutputTab, "F7 wraps forward to Output again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheHotKeyBarOfEachExplorerModeListsOnlyTheKeysItsRowsUse()
    {
        var harness = await OpenAsync([Solution, App]);
        CollectionAssert.Contains(harness.Dialog.HotKeyCommands.ToList(), "B-Build", "the Solution Explorer builds the selected item");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        var tests = harness.Dialog.HotKeyCommands.ToList();
        CollectionAssert.Contains(tests, "Enter-Run");
        CollectionAssert.DoesNotContain(tests, "Enter-Open");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        var files = harness.Dialog.HotKeyCommands.ToList();
        CollectionAssert.Contains(files, "Enter-Open");
        CollectionAssert.Contains(files, "F3-Editor", "the focus keys are listed in every mode");
        CollectionAssert.DoesNotContain(files, "B-Build", "the File Explorer has no item to build");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheHintsNameTheFocusKeysAndTab()
    {
        var harness = await OpenAsync([Solution, App]);
        var keys = harness.Dialog.GetKeyHints().Select(hint => hint.Key).ToList();
        CollectionAssert.Contains(keys, "Tab / Shift+Tab");
        CollectionAssert.Contains(keys, "F2 / F3 / F4");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheHotKeyBarIsDrawnBelowThePanels()
    {
        var harness = await OpenAsync([Solution, App]);

        var screen = Render(harness.Dialog);

        AssertScreenContains(screen, "U-NuGet", "the explorer's commands are drawn in the hot key bar");
        AssertScreenContains(screen, "F5-Debug");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheErrorsAreAnOutputTabNextToOutput()
    {
        var runner = new FakeProcessRunner { Output = ["/src/App/Program.cs(3,5): error CS1002: ; expected"] };
        // The background build is off, so the Errors tab lists the forced build's error alone.
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));

        var screen = Render(harness.Dialog);
        AssertScreenContains(screen, "Errors");
        AssertScreenContains(screen, "Program.cs(3,5): error CS1002");
        Assert.AreEqual(1, harness.Dialog.ErrorLines.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TypingInTheReadOnlyEditorLeavesTheFileAlone()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Program.cs");
        File.WriteAllText(path, "one\ntwo\nthree\nfour\n");
        try
        {
            var runner = new FakeProcessRunner { Output = [$"{path}(3,5): error CS1002: ; expected"] };
            // The background build is off, so the errors on the Errors tab are the forced build's alone.
            var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
            await WaitIdleAsync(harness.Dialog);
            FocusPanel(harness.Dialog, StudioPanelKind.Output);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.CursorLineNumber == 3, "the editor to open the file at line 3");

            FocusPanel(harness.Dialog, StudioPanelKind.Editor);
            var before = harness.Dialog.EditorLines.ToList();
            await harness.Dialog.HandleKeyEventAsync(Char('X'));
            CollectionAssert.AreEqual(before, harness.Dialog.EditorLines.ToList(), "a typed letter does not change the editor");
            Assert.AreEqual("one\ntwo\nthree\nfour\n", File.ReadAllText(path), "the file on disk is unchanged");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFooterNamesTheKeysOfThePanelThatHasTheFocus()
    {
        var harness = await OpenAsync([Solution, App]);

        FocusPanel(harness.Dialog, StudioPanelKind.Output);
        AssertScreenContains(Render(harness.Dialog), "F7-Tabs");

        FocusPanel(harness.Dialog, StudioPanelKind.Explorer);
        AssertScreenContains(Render(harness.Dialog), "Enter-Open");
    }
    [Timeout(60_000)]
    [TestMethod]
    public async Task OpeningAFileMovesTheFocusToTheEditor()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "print('hi')\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);
            Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel);

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            Assert.AreEqual(StudioPanelKind.Editor, harness.Dialog.FocusedPanel, "the editor has the focus as soon as the file is opened");
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Contains("print('hi')"), "the file to open");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheReadOnlyEditorTakesTheCursorKeysButNoPunctuationOrUndo()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tool.py");
        File.WriteAllText(path, "one\ntwo\nthree\n");
        try
        {
            var script = new DevelopmentProject("tool.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, path);
            var harness = await OpenAsync([script]);
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.EditorLines.Contains("three"), "the file to open");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            Assert.AreEqual(3, harness.Dialog.CursorLineNumber, "the arrows move the cursor through the file");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.End));
            await harness.Dialog.HandleKeyEventAsync(Char('('));
            Assert.AreEqual("three", harness.Dialog.EditorLines[2], "a punctuation mark does not change a read-only file");

            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Z, 'z', control: true));
            Assert.AreEqual("three", harness.Dialog.EditorLines[2], "there is no edit for Ctrl+Z to take back");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ARunSelectsTheOutputTabWithTheBuildResultsAndTakesTheFocus()
    {
        var runner = new FakeProcessRunner { Output = ["Build succeeded."] };
        var harness = await OpenAsync([Solution, App], runner: runner);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        await WaitIdleAsync(harness.Dialog);

        Assert.AreEqual(StudioPanelKind.Output, harness.Dialog.FocusedPanel, "the output panel has the focus after a build");
        Assert.IsTrue(harness.Dialog.OutputLines.Any(line => line.StartsWith("$ ", StringComparison.Ordinal)), "the Output tab lists the command that built");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheExplorerScrollsWithTheCursorAndShowsAScrollbar()
    {
        var scripts = Enumerable.Range(0, 60)
            .Select(i => new DevelopmentProject($"tool{i:00}.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, $"/src/tool{i:00}.py"))
            .ToList();
        var harness = await OpenAsync(scripts);

        for (int i = 0; i < 45; i++)
        {
            await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        }

        var screen = Render(harness.Dialog);
        AssertScreenContains(screen, "tool45.py", "the cursor row is scrolled into view");
        var rowsOnScreen = Enumerable.Range(0, (int)iTerminal.Core.Test.Helper.UiTestHelper.ScreenSize.Height).Select(row => screen.Line(row));
        Assert.IsFalse(rowsOnScreen.Any(line => line.Contains("tool00.py", StringComparison.Ordinal)), "the rows above the cursor have scrolled out of the list");
        AssertScreenContains(screen, Border.ArrowUp.ToString(), "the explorer draws its scrollbar");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheMenuBarTitlesLeadTheMenusInOrder()
    {
        var harness = await OpenAsync([Solution, App]);

        CollectionAssert.AreEqual(new[] { "File", "Build", "Debug", "View", "Tools" }, DevelopmentStudioDialog.MenuTitles.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EveryHotKeyOfTheStudioIsListedInAMenu()
    {
        var harness = await OpenAsync([Solution, App]);
        var listed = Enum.GetValues<DevelopmentStudioDialog.MenuBarTitle>()
            .SelectMany(title => harness.Dialog.MenuItemsOf(title))
            .Select(item => item.Shortcut)
            .ToHashSet();

        string[] hotKeys =
        [
            "Enter", "Ctrl+S", "Ctrl+R", "Ctrl+,", "Ctrl+W", "Ctrl+F5", "B", "R", "T", "C", "X", "D", "V", "K", "U",
            "F5", "Shift+F5", "F9", "F10", "F11", "Shift+F11", "W", "Delete", "M", "F6", "F7", "F8", "Shift+F7", "F2", "F3", "F4", "Right", "Left", "G", "N", "O", "P", "S", "F",
        ];
        CollectionAssert.IsSubsetOf(hotKeys, listed.ToArray(), "every key the studio handles is also an entry of a menu");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlLetterOpensEachMenuTitle()
    {
        var harness = await OpenAsync([Solution, App]);

        (ConsoleKey Key, char Letter)[] titles = [(ConsoleKey.F, 'f'), (ConsoleKey.B, 'b'), (ConsoleKey.G, 'g'), (ConsoleKey.E, 'e'), (ConsoleKey.T, 't')];
        foreach ((ConsoleKey key, char letter) in titles)
        {
            bool handled = await harness.Dialog.HandleKeyEventAsync(Key(key, letter, control: true));

            Assert.IsTrue(handled, $"Ctrl+{char.ToUpperInvariant(letter)} is the studio's menu hot key");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AMenuEntryRunsTheCommandItsHotKeyRuns()
    {
        // The background build is off, so the only command is the one the menu entry starts.
        var runner = new FakeProcessRunner();
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);
        var build = harness.Dialog.MenuItemsOf(DevelopmentStudioDialog.MenuBarTitle.Build).Single(item => item.Shortcut == "B");

        await build.Execute!();
        await WaitIdleAsync(harness.Dialog);

        Assert.AreEqual(1, runner.Commands.Count, "the Build entry starts the build, as B does");
    }

    /// <summary>A runner whose test listing names two tests, so the Test Explorer has names to expand.</summary>
    private static FakeProcessRunner ListingTestsRunner() => new()
    {
        OutputFor = command => command.Arguments.Contains("--list-tests")
            ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts"]
            : [],
    };

    /// <summary>The output of a test listing for one test project, which names its own assembly and two tests.</summary>
    private static string[] ListingOf(string project) =>
    [
        $"Test run for /src/{project}/bin/Debug/net11.0/{project}.dll (.NETCoreApp,Version=v11.0)",
        "The following Tests are available:",
        $"    {project}.SumTests.Adds",
        $"    {project}.SumTests.Subtracts",
    ];

    private static FakeSettingsService SettingsWithAutoBuild(bool enabled)
    {
        var settings = new FakeSettingsService();
        settings.Set(StudioSettings.AutoBuildTestKey, enabled.ToString());
        return settings;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBackgroundDoesNotListAMicrosoftTestingPlatformProjectBecauseTheListingRunsItsTests()
    {
        // dotnet test --list-tests runs the tests of a Microsoft Testing Platform project, so the discovery must not ask for it.
        string folder = Path.Combine(Path.GetTempPath(), "DiscoveryMtpTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            string path = Path.Combine(folder, "App.Test.csproj");
            File.WriteAllText(path, "<Project><PropertyGroup><TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport></PropertyGroup></Project>");
            var mtpTest = new DevelopmentProject("App.Test", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, path, IsTest: true, SolutionPath: "/src/App.slnx");
            var runner = new FakeProcessRunner();
            var harness = await OpenAsync([Solution, App, mtpTest], settings: SettingsWithAutoBuild(true), runner: runner);

            await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 3, "the background restore, build and test to finish");
            Assert.IsFalse(runner.Commands.Any(command => command.Arguments.Contains("--list-tests")), "no listing is run for the Microsoft Testing Platform project");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AutoBuildTestIsOnByDefault()
    {
        // A store with no choice saved: the default is on.
        var harness = await OpenAsync([Solution, App], settings: new FakeSettingsService());

        Assert.IsTrue(harness.Dialog.AutoBuildTest, "the background build and test is on until the user turns it off");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBackgroundBuildsTheSolutionThenTestsIt()
    {
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true));

        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 3, "the background restore, build and test to finish");
        Assert.IsTrue(harness.Runner.Commands[0].Arguments.Contains("restore") && harness.Runner.Commands[0].Arguments.Contains("/src/App.slnx"), "the solution's packages are restored first");
        Assert.IsTrue(harness.Runner.Commands[1].Arguments.Contains("build") && harness.Runner.Commands[1].Arguments.Contains("/src/App.slnx"), "then the solution is built");
        Assert.IsTrue(harness.Runner.Commands[2].Arguments.Contains("test") && harness.Runner.Commands[2].Arguments.Contains("/src/App.slnx"), "then the solution is tested");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATriggerDuringARunWaitsForItInsteadOfCancellingIt()
    {
        var runner = new FakeProcessRunner { HoldUntilCancelled = true };
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => runner.Commands.Count == 1, "the background restore to start");

        // A refresh asks for a run while the restore is running: the restore keeps its progress, and the new run starts after it.
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.R, 'r', control: true));
        await WaitIdleAsync(harness.Dialog);
        Assert.AreEqual(0, runner.CancelledCommands, "the running restore is not cancelled by the trigger");
        Assert.AreEqual(1, runner.Commands.Count, "the new run has not started while the old one runs");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.W, 'w', control: true));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnUnchangedTestBuildIsNotListedAgain()
    {
        var runner = ListingTestsRunner();
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the first background run to finish");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.R, 'r', control: true));
        // The restore has no output in this fake, so it runs again; the unchanged build and its tests do not.
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 5, "the second background run to finish");

        Assert.AreEqual(1, runner.Commands.Count(command => command.Arguments.Contains("--list-tests")), "the names of the unchanged build are reused, not listed again");
        Assert.AreEqual(1, runner.Commands.Count(command => command.Arguments.Contains("build")), "the unchanged sources are not built again");
        Assert.AreEqual(1, runner.Commands.Count(command => command.Arguments.Contains("test") && !command.Arguments.Contains("--list-tests")), "the last passing test output is replayed, not run again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBackgroundListsTheTestNamesUnderTheirTestProjectOnceItIsExpanded()
    {
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts"]
                : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the background restore, build, listing and test to finish");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));
        Assert.IsFalse(harness.Dialog.ExplorerRows().Contains("        App.Test.SumTests.Adds"), "a collapsed test project does not list its tests");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));

        // The names form a tree: the namespace is listed first, and each level opens on its own.
        CollectionAssert.Contains(harness.Dialog.ExplorerRows().ToList(), "        ▸ App", "the namespace is listed under the project once it is expanded");
        Assert.IsFalse(harness.Dialog.ExplorerRows().Any(row => row.Contains("Adds", StringComparison.Ordinal)), "the tests stay under their collapsed namespace");

        await DownAndExpandAsync(harness.Dialog);
        await DownAndExpandAsync(harness.Dialog);
        await DownAndExpandAsync(harness.Dialog);

        var rows = harness.Dialog.ExplorerRows().ToList();
        CollectionAssert.Contains(rows, "          ▾ Test", "the namespace's next segment is nested under it, and open");
        CollectionAssert.Contains(rows, "            ▾ SumTests", "the class is nested under its namespace");
        CollectionAssert.Contains(rows, "                Adds", "the tests are listed under their class");
        CollectionAssert.Contains(rows, "                Subtracts");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheTestProjectsStayCollapsedAndTheExpansionIsKeptAcrossTheBackgroundRun()
    {
        var settings = SettingsWithAutoBuild(true);
        var harness = await OpenAsync([Solution, App, AppTest], settings: settings, runner: ListingTestsRunner());
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));

        Assert.IsTrue(harness.Dialog.ExplorerRows().Any(row => row.Contains('▸') && row.Contains("  App.Test", StringComparison.Ordinal)), "a test project the background run has listed starts collapsed");
        Assert.IsFalse(harness.Dialog.ExplorerRows().Any(row => row.Contains("Adds", StringComparison.Ordinal)), "the background run does not expand the project");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));
        Assert.IsFalse(harness.Dialog.ExplorerRows().Any(row => row.Contains("Adds", StringComparison.Ordinal)), "Left collapses the project again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATestProjectExpandedBeforeTheRunStaysExpandedAfterIt()
    {
        var settings = SettingsWithAutoBuild(true);
        settings.Set(StudioSettings.ExpandedFoldersKey, StudioSettings.EncodeList(["tests:" + AppTest.Path]));
        var harness = await OpenAsync([Solution, App, AppTest], settings: settings, runner: ListingTestsRunner());
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));

        CollectionAssert.Contains(harness.Dialog.ExplorerRows().ToList(), "        ▸ App", "the saved expansion is read, and the run keeps it");
        Assert.IsTrue(harness.Dialog.ExplorerRows().Any(row => row.Contains('▾') && row.Contains("  App.Test", StringComparison.Ordinal)), "the project is drawn expanded after the run");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheProgressAndTheTestCountsMoveWhenATestProjectFinishesNotWhenTheRunEnds()
    {
        // The test run prints its summary (one test project, two passed) and then holds, as a run that has not ended does.
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--logger")
                ? ["Passed!  - Failed: 0, Passed: 2, Skipped: 0, Total: 2, Duration: 1 s - App.Test.dll"]
                : [],
            HoldAfterOutputFor = command => command.Arguments.Contains("--logger"),
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Activities.Totals.Total == 2, "the test project's summary to arrive while its run is still going");
        await WaitIdleAsync(harness.Dialog);

        Assert.AreEqual(DevelopmentStudioDialog.BackgroundPhase.Testing, harness.Dialog.Background, "the run has not ended");
        StringAssert.Contains(harness.Dialog.ExplorerHeaderLines().First(), "5/5", "the test project's step is counted as it finishes");
        AssertScreenContains(Render(harness.Dialog), "2 passed, 0 failed", "the Tests indicator counts the passes while the run goes");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATestNameIsGreenWhenItPassedAndRedWhenItFailed()
    {
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts"]
                : command.Arguments.Contains("test")
                    ? ["  Passed App.Test.SumTests.Adds [1 ms]", "  Failed App.Test.SumTests.Subtracts [2 ms]"]
                    : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the background restore, build, listing and test to finish");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
        await DownAndExpandAsync(harness.Dialog);
        await DownAndExpandAsync(harness.Dialog);
        await DownAndExpandAsync(harness.Dialog);

        var rows = harness.Dialog.ExplorerRows().ToList();
        var tints = harness.Dialog.ExplorerTints().ToList();
        Assert.AreEqual(Color.Green, tints[rows.IndexOf("                Adds")], "a passing test is green");
        Assert.AreEqual(Color.Red, tints[rows.IndexOf("                Subtracts")], "a failing test is red");
        Assert.AreEqual(Color.Red, tints[rows.IndexOf("            ▾ SumTests")], "a class with a failing test is red");
    }

    /// <summary>Moves the cursor down one row and expands the row it lands on, as the user does to open a level of the test tree.</summary>
    private static async Task DownAndExpandAsync(DevelopmentStudioDialog dialog)
    {
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASolutionRowCountsItsPassedAndIgnoredTestsOutOfAllListed()
    {
        // Three tests are listed: one passes, one is ignored (a skipped line), one fails. X/Y is (passed + ignored) / listed.
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts", "    App.Test.SumTests.Divides"]
                : command.Arguments.Contains("test")
                    ? ["  Passed App.Test.SumTests.Adds [1 ms]", "  Failed App.Test.SumTests.Subtracts [2 ms]", "  Skipped App.Test.SumTests.Divides", "Failed!  - Failed: 1, Passed: 1, Skipped: 1, Total: 3, Duration: 1 s - App.Test.dll"]
                    : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await WaitIdleAsync(harness.Dialog);

        Assert.IsTrue(harness.Dialog.ExplorerRows().Any(row => row.Contains("Solution  App  tests 2/3", StringComparison.Ordinal)), "the solution row says how many of its tests passed or were ignored");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheTestExplorerEndsTheSolutionsTestProjectsWithItsPassedAndIgnoredSummary()
    {
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts", "    App.Test.SumTests.Divides"]
                : command.Arguments.Contains("test")
                    ? ["  Passed App.Test.SumTests.Adds [1 ms]", "  Failed App.Test.SumTests.Subtracts [2 ms]", "  Skipped App.Test.SumTests.Divides", "Failed!  - Failed: 1, Passed: 1, Skipped: 1, Total: 3, Duration: 1 s - App.Test.dll"]
                    : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await WaitIdleAsync(harness.Dialog);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));

        // One solution holds every test, so its summary is the last row and there is no second total for all the tests.
        var rows = harness.Dialog.ExplorerRows().ToList();
        Assert.AreEqual("  Solution  App  tests 2/3", rows[^1], "the solution's summary follows its test projects");
        Assert.AreEqual(1, rows.Count(row => row.Contains("tests ", StringComparison.Ordinal)), "a single solution is summed once");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheTestExplorerTotalsAllTheTestsWhenTwoSolutionsHoldTests()
    {
        var otherSolution = new DevelopmentProject("Other", DevelopmentLanguage.DotNet, DevelopmentProjectKind.Solution, "/src/Other.slnx");
        var otherTest = new DevelopmentProject("Other.Test", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, "/src/Other.Test/Other.Test.csproj", IsTest: true, SolutionPath: "/src/Other.slnx");
        // Each solution is listed on its own, and its listing names the assembly of its test project, which is how the names reach it.
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ListingOf(command.Arguments.Contains("/src/Other.slnx") ? "Other.Test" : "App.Test")
                : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest, otherSolution, otherTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle
            && runner.Commands.Any(command => command.Arguments.Contains("--list-tests") && command.Arguments.Contains("/src/Other.slnx")), "the background run to list both solutions' tests");
        await WaitIdleAsync(harness.Dialog);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6, '\0'));

        // Each solution ends its own test projects with its summary, and the last row totals both: no test has passed yet.
        var rows = harness.Dialog.ExplorerRows().ToList();
        Assert.AreEqual("  Solution  App  tests 0/2", rows[^4], "the first solution's summary follows its test project");
        Assert.AreEqual("  Solution  Other  tests 0/2", rows[^2], "the second solution's summary follows its own test project");
        Assert.AreEqual("  All tests 0/4", rows[^1], "the summary of all the tests comes after both solutions");
    }

    [TestMethod]
    public async Task TheFileMenuOpensASolutionWithL()
    {
        var harness = await OpenAsync([Solution, App, AppTest]);

        var open = harness.Dialog.MenuItemsOf(DevelopmentStudioDialog.MenuBarTitle.File).Single(item => item.Shortcut == "L");
        Assert.AreEqual("Open solution...", open.Title);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheProgressBarSitsUnderTheExplorersBandNotBelowItsList()
    {
        var runner = new FakeProcessRunner { HoldUntilCancelled = true };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => runner.Commands.Count == 1, "the background restore to start");
        await WaitIdleAsync(harness.Dialog);

        var screen = Render(harness.Dialog);
        int band = Locate(screen, "Solution Explorer").Row;
        int bar = Locate(screen, "░").Row;
        int solution = Locate(screen, "Solution  App").Row;
        Assert.AreEqual(band + 1, bar, "the progress bar is the first line under the Explorer's band");
        Assert.IsTrue(bar < solution, "the progress bar is above the list of the Explorer");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ABackgroundRunsOutcomeIsShownUnderTheExplorerNotAmongItsRows()
    {
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true));
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await WaitIdleAsync(harness.Dialog);

        var footer = harness.Dialog.ExplorerHeaderLines().ToList();
        Assert.AreEqual(1, footer.Count, "the finished run leaves its outcome on one line");
        StringAssert.Contains(footer[0], "Background tests:", "the outcome names the run");
        Assert.IsFalse(harness.Dialog.ExplorerRows().Any(row => row.Contains('█') || row.Contains('░')), "the progress is not one of the rows that scroll");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedBackgroundRunSaysSoUnderTheExplorer()
    {
        // Every command fails, so the restore is the step that fails and the run stops there.
        var runner = new FakeProcessRunner { ExitCode = 1 };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 1, "the background restore to fail");
        await WaitIdleAsync(harness.Dialog);

        StringAssert.Contains(harness.Dialog.ExplorerHeaderLines().Single(), "Background restore failed", "the failure is said where the progress was");
        AssertScreenContains(Render(harness.Dialog), "✗ Restore", "the failed step is marked in the header");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASolutionThatPassedIsGreenWithAGlyphInItsRow()
    {
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true));
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await WaitIdleAsync(harness.Dialog);

        int solution = harness.Dialog.ExplorerRows().ToList().FindIndex(row => row.Contains("Solution  App", StringComparison.Ordinal));
        Assert.AreEqual(Color.Green, harness.Dialog.ExplorerTints()[solution], "a built solution is green");
        AssertScreenContains(Render(harness.Dialog), "✓ ▾ Solution  App");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ATestProjectShowsItsPassedAndSkippedCountOutOfItsTotalAfterItsName()
    {
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("--list-tests")
                ? ["Test run for /src/App.Test/bin/Debug/net11.0/App.Test.dll (.NETCoreApp,Version=v11.0)", "The following Tests are available:", "    App.Test.SumTests.Adds", "    App.Test.SumTests.Subtracts", "    App.Test.SumTests.Skips"]
                : command.Arguments.Contains("test")
                    ? ["  Passed App.Test.SumTests.Adds [1 ms]", "  Failed App.Test.SumTests.Subtracts [2 ms]", "  Skipped App.Test.SumTests.Skips", "Failed!  - Failed: 1, Passed: 1, Skipped: 1, Total: 3, Duration: 1 s - App.Test.dll"]
                    : [],
        };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 4, "the background restore, build, listing and test to finish");
        await WaitIdleAsync(harness.Dialog);

        var rows = harness.Dialog.ExplorerRows().ToList();
        int row = rows.FindIndex(text => text.Contains("App.Test", StringComparison.Ordinal));
        StringAssert.EndsWith(rows[row], " (2/3)", "the passed and skipped tests out of the total, after the project's name");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AForcedBuildPausesTheBackgroundAndItStartsAgainAfterIt()
    {
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true));
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 3, "the background restore, build and test to finish");

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.B, 'b'));
        Assert.AreEqual(DevelopmentStudioDialog.BackgroundPhase.Paused, harness.Dialog.Background, "a forced build pauses the background");

        await WaitIdleAsync(harness.Dialog);
        // The restore runs again (the fake writes no restore output); the unchanged sources are not built again, and the tests run,
        // since a forced command clears the replay of the last run.
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 6,
            "the background starts again, restore then tests, once the forced build has finished");
        Assert.AreEqual(2, harness.Runner.Commands.Count(command => command.Arguments.Contains("build")), "the forced build and the first background build; the unchanged sources are not built again");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBackgroundIndicatorsShowEachStepInTheMenuRow()
    {
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true));
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");

        Assert.AreEqual(BackgroundStep.Passed, harness.Dialog.Activities.Restore);
        Assert.AreEqual(BackgroundStep.Passed, harness.Dialog.Activities.Build);
        Assert.AreEqual(BackgroundStep.Passed, harness.Dialog.Activities.Discover);
        Assert.AreEqual(BackgroundStep.Passed, harness.Dialog.Activities.Tests);
        var screen = Render(harness.Dialog);
        AssertScreenContains(screen, "✓ Restore", "the restore's indicator is drawn in the menu row");
        AssertScreenContains(screen, "✓ Build", "the build's indicator is drawn in the menu row");
        AssertScreenContains(screen, "✓ Discover (1)", "the discovery shows the test projects it listed");
        AssertScreenContains(screen, "✓ Tests");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InANarrowHeaderTheIndicatorsKeepTheirStepsWithoutTheCounts()
    {
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true));
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && harness.Runner.Commands.Count == 4, "the background restore, build, listing and test to finish");

        // At 80 columns the full indicators (with the counts) do not fit beside the menu titles; the compact form still shows every step.
        harness.Dialog.ViewSize = new Size(80, 40);
        var screen = Render(harness.Dialog, new Size(80, 40));
        AssertScreenContains(screen, "✓ Restore", "the restore's indicator stays in the narrow header");
        AssertScreenContains(screen, "✓ Build");
        AssertScreenContains(screen, "✓ Discover", "the discovery's indicator stays in the narrow header");
        AssertScreenContains(screen, "✓ Tests", "the tests' indicator stays in the narrow header");
        int headerRow = Locate(screen, "✓ Restore").Row;
        Assert.IsFalse(screen.Line(headerRow).Contains("passed", StringComparison.Ordinal), "the counts are left out of the header when the full indicators do not fit");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ARunningStepNamesItsProjectInTheMenuRowAndTheExplorerHasNoBracketedMarkers()
    {
        var runner = new FakeProcessRunner { HoldUntilCancelled = true };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => runner.Commands.Count == 1, "the background restore to start");

        // The restore of the solution is held: its indicator names the project and the count of the run's five steps.
        AssertScreenContains(Render(harness.Dialog), "▶ Restore (App) 0/5", "the running step names its project and counts the steps done");

        // The test rows carry no "[    ]" or "[pass]" marker; a result shows as the row's glyph and colour.
        Assert.IsFalse(harness.Dialog.ExplorerRows().Any(row => row.Contains("[    ]") || row.Contains("[pass]") || row.Contains("[fail]")), "no test row carries a bracketed result marker");
        Assert.IsFalse(harness.Dialog.ExplorerHeaderLines().Any(line => line.Contains('[') || line.Contains(']')), "the progress bar has no brackets");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedBackgroundBuildMarksTheDiscoveryAndTheTestsSkipped()
    {
        var runner = new FakeProcessRunner { ExitCodeFor = command => command.Arguments.Contains("build") ? 1 : 0 };
        var harness = await OpenAsync([Solution, App, AppTest], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 2, "the background restore and build to fail");

        Assert.AreEqual(BackgroundStep.Passed, harness.Dialog.Activities.Restore, "the packages restored");
        Assert.AreEqual(BackgroundStep.Failed, harness.Dialog.Activities.Build);
        Assert.AreEqual(BackgroundStep.Skipped, harness.Dialog.Activities.Discover);
        Assert.AreEqual(BackgroundStep.Skipped, harness.Dialog.Activities.Tests);
        AssertScreenContains(Render(harness.Dialog), "✗ Build");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedRestoreStopsTheBackgroundBeforeItsBuild()
    {
        var runner = new FakeProcessRunner { ExitCode = 1 };
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 1, "the background restore to fail");

        Assert.IsTrue(runner.Commands[0].Arguments.Contains("restore"), "the first command is the restore");
        Assert.AreEqual(BackgroundStep.Failed, harness.Dialog.Activities.Restore);
        Assert.AreEqual(BackgroundStep.Skipped, harness.Dialog.Activities.Build, "no build runs on packages that did not restore");
        AssertScreenContains(Render(harness.Dialog), "✗ Restore", "the restore's indicator is drawn in the menu row");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ABackgroundBuildWithErrorsOpensTheErrorsTabAndLeavesTheFocusInTheExplorer()
    {
        var runner = new FakeProcessRunner
        {
            OutputFor = command => command.Arguments.Contains("build")
                ? ["/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]", "  App -> /src/App/bin/Debug/net11.0/App.dll"]
                : [],
        };
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(true), runner: runner);
        await WaitUntilOpenAsync(harness.Dialog, () => harness.Dialog.Background == DevelopmentStudioDialog.BackgroundPhase.Idle && runner.Commands.Count == 3, "the background restore, build and test to finish");
        await WaitIdleAsync(harness.Dialog);

        CollectionAssert.Contains(harness.Dialog.ErrorLines.ToList(), "/src/App/Program.cs(3,5): error CS1002: ; expected [/src/App/App.csproj]", "the background build's error is listed");
        Assert.AreEqual(DevelopmentStudioDialog.OutputTab.Errors, harness.Dialog.ActiveOutputTab, "the background build brings the Errors tab to the front");
        Assert.AreEqual(StudioPanelKind.Explorer, harness.Dialog.FocusedPanel, "the Solution Explorer keeps the focus");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TurnedOffTheBackgroundDoesNotRun()
    {
        var runner = new FakeProcessRunner();
        var harness = await OpenAsync([Solution, App], settings: SettingsWithAutoBuild(false), runner: runner);

        for (int i = 0; i < 5; i++) harness.Dialog.OnIdle();

        Assert.IsFalse(harness.Dialog.AutoBuildTest);
        Assert.AreEqual(DevelopmentStudioDialog.BackgroundPhase.Idle, harness.Dialog.Background);
        Assert.AreEqual(0, runner.Commands.Count, "with the setting off, nothing is built in the background");
    }
}
