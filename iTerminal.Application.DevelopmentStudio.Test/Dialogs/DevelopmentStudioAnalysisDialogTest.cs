using iTerminal.Infrastructure.Data;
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
using iConsole.Services;
using Moq;

namespace iTerminal.Application.DevelopmentStudio.Test.Dialogs;

/// <summary>The File Explorer, the coverage view and the profile view. The fake runner writes the files the real tools would.</summary>
[TestClass]
public class DevelopmentStudioAnalysisDialogTest
{
    private static async Task<DevelopmentStudioDialog> OpenAsync(string folder, IReadOnlyList<DevelopmentProject> items, FakeProcessRunner runner)
    {
        var dialog = new DevelopmentStudioDialog(new FakeWorkspaceScanner(items), runner, new DevelopmentWorkloads(), new BreakpointStore(new DevelopmentBreakpointRepository(new TestDatabase())),
            new MainProgramStore(), new FakeDotnetSolutionService { Sdks = [] }, TestTheme(), new CSharpLanguageServer(new FakeLanguageServer()), iConsole.Services.SyntaxHighlightingService.Default, new FakeSdkManager(), new FakeSettingsService(), new FakeNuGetPackageService(), new FakePromptService(), new CopilotSessionManager(new SdkCopilotRuntime(), new GitWorktreeService(new FakeProcessRunner()), new FakeSettingsService()), new GitWorktreeService(new FakeProcessRunner()), new SdkCopilotRuntime(), new Moq.Mock<IBeepService>().Object, new DateTimeProviderService())
        {
            Folder = folder,
        };
        await ShowAsync(dialog);
        return dialog;
    }

    private static string NewFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudioAnalysis_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(folder, "src"));
        File.WriteAllText(Path.Combine(folder, "src", "inner.txt"), "inner");
        File.WriteAllText(Path.Combine(folder, "root.txt"), "root");
        return folder;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFileExplorerListsFoldersFirstAndEnterExpandsAFolder()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder, [], new FakeProcessRunner());
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
            await WaitUntilAsync(() => dialog.ExplorerRows().Contains("▸ src"), "the folder tree to be read");

            CollectionAssert.AreEqual(new[] { "▸ src", "  root.txt" }, dialog.ExplorerRows().ToArray());

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            CollectionAssert.AreEqual(new[] { "▾ src", "    inner.txt", "  root.txt" }, dialog.ExplorerRows().ToArray());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAFileOpensItInTheSourceView()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder, [], new FakeProcessRunner());
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
            await WaitUntilAsync(() => dialog.ExplorerRows().Contains("  root.txt"), "the folder tree to be read");
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            // The file is put in the editor on the idle pass, as the application's loop does.
            await WaitUntilAsync(() =>
            {
                dialog.OnIdle();
                return dialog.EditorLines.Any(line => line.Contains("root", StringComparison.Ordinal));
            }, "the file to open");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CoverageOfAPythonScriptFillsTheCoverageViewAndTheGutter()
    {
        string folder = NewFolder();
        string script = Path.Combine(folder, "prog.py");
        File.WriteAllText(script, "x = 1\ny = 2\n");
        var item = new DevelopmentProject("prog.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, script);
        var runner = new FakeProcessRunner
        {
            OnRun = command =>
            {
                // "coverage xml -o <report>" writes the Cobertura report: line 1 ran, line 2 did not.
                int output = command.Arguments.ToList().IndexOf("-o");
                if (output < 0) return;
                File.WriteAllText(command.Arguments[output + 1], $"""
                    <coverage><sources><source>{folder}</source></sources><packages><package><classes>
                      <class filename="prog.py"><lines><line number="1" hits="1"/><line number="2" hits="0"/></lines></class>
                    </classes></package></packages></coverage>
                    """);
            },
        };
        try
        {
            var dialog = await OpenAsync(folder, [item], runner);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.O, 'o'));
            await WaitUntilAsync(() => !dialog.IsBusy, "the coverage run to finish");

            StringAssert.StartsWith(dialog.Status, "Coverage 50.0%: 1 of 2 lines in 1 files.");
            CollectionAssert.Contains(dialog.OutputLines.ToList(), "Coverage 50.0%: 1 of 2 lines in 1 files.");
            Assert.AreEqual(2, runner.Commands.Count, "coverage run, then the report");
            StringAssert.Contains(runner.Commands[0].Arguments.Last(), "prog.py");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ProfileOfAPythonScriptFillsTheProfileView()
    {
        string folder = NewFolder();
        string script = Path.Combine(folder, "prog.py");
        File.WriteAllText(script, "print(1)\n");
        var item = new DevelopmentProject("prog.py", DevelopmentLanguage.Python, DevelopmentProjectKind.Script, script);
        var runner = new FakeProcessRunner
        {
            OnRun = command =>
            {
                int output = command.Arguments.ToList().IndexOf("-o");
                if (output >= 0) File.WriteAllText(command.Arguments[output + 1], "stats");
            },
            OutputFor = command => command.Arguments.Contains("-c")
                ? ["12\t0.001000\t0.050000\tprog.py:2(add)", "1\t0.000100\t0.060000\tprog.py:5(<module>)"]
                : [],
        };
        try
        {
            var dialog = await OpenAsync(folder, [item], runner);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.P, 'p'));
            await WaitUntilAsync(() => !dialog.IsBusy, "the profile to finish");

            Assert.AreEqual("Profiled prog.py: 2 functions. Most time: prog.py:5(<module>).", dialog.Status);
            StringAssert.Contains(string.Join("\n", dialog.OutputLines), "prog.py:2(add)");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ProfileOfAJavaScriptFillsTheProfileViewThroughTheRecording()
    {
        string folder = NewFolder();
        string program = Path.Combine(folder, "Main.java");
        File.WriteAllText(program, "class Main { public static void main(String[] args) { } }\n");
        var item = new DevelopmentProject("Main.java", DevelopmentLanguage.Java, DevelopmentProjectKind.Script, program);
        var runner = new FakeProcessRunner
        {
            OnRun = command =>
            {
                // The recorder writes its file when the JVM exits: the path is the one the option names.
                string? option = command.Arguments.FirstOrDefault(argument => argument.StartsWith("-XX:StartFlightRecording:", StringComparison.Ordinal));
                if (option is not null) File.WriteAllText(option.Split("filename=")[1].Split(',')[0], "recording");
            },
            OutputFor = command => command.FileName == "jfr"
                ? ["""{"recording": {"events": [{"type": "jdk.ExecutionSample", "values": {"stackTrace": {"frames": [{"method": {"type": {"name": "Main"}, "name": "main"}}]}}}]}}"""]
                : [],
        };
        try
        {
            var dialog = await OpenAsync(folder, [item], runner);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.P, 'p'));
            await WaitUntilAsync(() => !dialog.IsBusy, "the profile to finish");

            Assert.AreEqual("Profiled Main.java: 1 functions. Most time: Main.main.", dialog.Status);
            Assert.AreEqual(DevelopmentStudioDialog.OutputTab.Profile, dialog.ActiveOutputTab);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACleanRunWithNoCoverageSaysSoAndRunsNothing()
    {
        var item = new DevelopmentProject("Main.java", DevelopmentLanguage.Java, DevelopmentProjectKind.Script, "/src/Main.java");
        var runner = new FakeProcessRunner();
        var dialog = await OpenAsync(Path.GetTempPath(), [item], runner);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.O, 'o'));

        Assert.AreEqual("Java has no coverage measurement here.", dialog.Status);
        Assert.AreEqual(0, runner.Commands.Count);
    }
}
