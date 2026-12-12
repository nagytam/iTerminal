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

/// <summary>The Spec Explorer: the feature files and their steps as a tree, and Enter going to the feature line or the step definition.</summary>
[TestClass]
public class DevelopmentStudioSpecExplorerTest
{
    private const string Feature = "Feature: Login\n  Scenario: Opens the page\n    Given the login page is open\n    Then the page is blank\n";
    private const string StepDefinitions = "[Binding]\npublic class LoginSteps\n{\n    [Given(\"the login page is open\")]\n    public void Open() { }\n}\n";

    private static async Task<DevelopmentStudioDialog> OpenAsync(string folder)
    {
        var dialog = new DevelopmentStudioDialog(new FakeWorkspaceScanner([]), new FakeProcessRunner(), new DevelopmentWorkloads(), new BreakpointStore(new DevelopmentBreakpointRepository(new TestDatabase())),
            new MainProgramStore(), new FakeDotnetSolutionService { Sdks = [] }, TestTheme(), new CSharpLanguageServer(new FakeLanguageServer()), iConsole.Services.SyntaxHighlightingService.Default, new FakeSdkManager(), new FakeSettingsService(), new FakeNuGetPackageService(), new FakePromptService(), new CopilotSessionManager(new SdkCopilotRuntime(), new GitWorktreeService(new FakeProcessRunner()), new FakeSettingsService()), new GitWorktreeService(new FakeProcessRunner()), new SdkCopilotRuntime(), new Moq.Mock<IBeepService>().Object, new DateTimeProviderService())
        {
            Folder = folder,
        };
        await ShowAsync(dialog);
        return dialog;
    }

    /// <summary>A folder with a feature file whose first step has a step definition beside it and whose second step has none.</summary>
    private static string NewFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudioSpecs_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(folder, "Features"));
        File.WriteAllText(Path.Combine(folder, "Features", "login.feature"), Feature);
        File.WriteAllText(Path.Combine(folder, "Features", "LoginSteps.cs"), StepDefinitions);
        return folder;
    }

    private static string FeatureRow(string marker) => $"{marker}Feature: Login  ({Path.Combine("Features", "login.feature")})";

    private static async Task WaitUntilOpenAsync(DevelopmentStudioDialog dialog, Func<bool> condition, string because) =>
        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return condition();
        }, because);

    /// <summary>F6 three times: from the Solution Explorer to the Spec Explorer, and the feature files read.</summary>
    private static async Task OpenSpecExplorerAsync(DevelopmentStudioDialog dialog)
    {
        for (int press = 0; press < 3; press++) await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        await WaitUntilAsync(() => dialog.ExplorerRows().Any(row => row.Contains("Feature: Login")), "the feature files to be read");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F6ShowsTheSpecExplorerWithTheFeatureFilesCollapsed()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenSpecExplorerAsync(dialog);

            CollectionAssert.AreEqual(new[] { FeatureRow("▸ ") }, dialog.ExplorerRows().ToArray());
            CollectionAssert.Contains(dialog.HotKeyCommands.ToList(), "Enter-Open", "the hot key bar lists what Enter does here");
            CollectionAssert.DoesNotContain(dialog.HotKeyCommands.ToList(), "B-Build", "the Spec Explorer has no item to build");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RightExpandsAFeatureIntoItsScenariosAndEachScenarioIntoItsSteps()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenSpecExplorerAsync(dialog);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            CollectionAssert.AreEqual(new[] { FeatureRow("▾ "), "  ▸ Scenario: Opens the page" }, dialog.ExplorerRows().ToArray());

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            CollectionAssert.AreEqual(
                new[]
                {
                    FeatureRow("▾ "),
                    "  ▾ Scenario: Opens the page",
                    "      Given the login page is open",
                    "      Then the page is blank  (no step definition)",
                },
                dialog.ExplorerRows().ToArray(),
                "a step with a definition shows its text; an undefined one says so");

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.LeftArrow));
            CollectionAssert.AreEqual(new[] { FeatureRow("▾ "), "  ▸ Scenario: Opens the page" }, dialog.ExplorerRows().ToArray(), "Left collapses the scenario under the cursor");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAScenarioOpensTheFeatureFileAtItsLine()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenSpecExplorerAsync(dialog);
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            await WaitUntilOpenAsync(dialog, () => dialog.CursorLineNumber == 2 && dialog.EditorLines.Any(line => line.Contains("Scenario: Opens the page")),
                $"the editor to open the feature at the scenario (opened: {dialog.CursorLineNumber}, status: {dialog.Status})");
            Assert.AreEqual(StudioPanelKind.Editor, dialog.FocusedPanel, "the opened file takes the focus");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnABoundStepOpensItsStepDefinition()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenSpecExplorerAsync(dialog);
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            await WaitUntilOpenAsync(dialog, () => dialog.CursorLineNumber == 4 && dialog.EditorLines.Any(line => line.Contains("[Given(\"the login page is open\")]")),
                $"the editor to open the step definition at its attribute (opened: {dialog.CursorLineNumber}, status: {dialog.Status})");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAnUndefinedStepSaysThereIsNothingToOpen()
    {
        string folder = NewFolder();
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenSpecExplorerAsync(dialog);
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

            StringAssert.Contains(dialog.Status, "Nothing to open", "an undefined step has no file to open");
            Assert.AreEqual(0, dialog.EditorLines.Count(line => line.Contains("Feature: Login")), "the feature file is not opened by it");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
