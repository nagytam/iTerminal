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

/// <summary>The Document Explorer: a .NET project's XML documentation as a tree, read by a background task and refreshed with Ctrl+R.</summary>
[TestClass]
public class DevelopmentStudioDocumentExplorerTest
{
    private const string Documentation =
        "<doc><assembly><name>App</name></assembly><members>" +
        "<member name=\"T:Shop.Util\"><summary>Helpers.</summary></member>" +
        "<member name=\"M:Shop.Util.Run(System.String)\"><summary>Runs it.</summary></member>" +
        "</members></doc>";

    private static async Task<DevelopmentStudioDialog> OpenAsync(string folder)
    {
        var project = new DevelopmentProject("App", DevelopmentLanguage.DotNet, DevelopmentProjectKind.DotNetProject, Path.Combine(folder, "App", "App.csproj"));
        var dialog = new DevelopmentStudioDialog(new FakeWorkspaceScanner([project]), new FakeProcessRunner(), new DevelopmentWorkloads(), new BreakpointStore(new DevelopmentBreakpointRepository(new TestDatabase())),
            new MainProgramStore(), new FakeDotnetSolutionService { Sdks = [] }, TestTheme(), new CSharpLanguageServer(new FakeLanguageServer()), iConsole.Services.SyntaxHighlightingService.Default, new FakeSdkManager(), new FakeSettingsService(), new FakeNuGetPackageService(), new FakePromptService(), new CopilotSessionManager(new SdkCopilotRuntime(), new GitWorktreeService(new FakeProcessRunner()), new FakeSettingsService()), new GitWorktreeService(new FakeProcessRunner()), new SdkCopilotRuntime(), new Moq.Mock<IBeepService>().Object, new DateTimeProviderService())
        {
            Folder = folder,
        };
        await ShowAsync(dialog);
        return dialog;
    }

    /// <summary>A folder holding a project; its documentation file is written under bin when <paramref name="withDocumentation"/> is set.</summary>
    private static string NewFolder(bool withDocumentation)
    {
        string folder = Path.Combine(Path.GetTempPath(), $"DevStudioDocs_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(folder, "App"));
        File.WriteAllText(Path.Combine(folder, "App", "App.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>");
        if (withDocumentation) WriteDocumentation(folder);
        return folder;
    }

    private static void WriteDocumentation(string folder)
    {
        string bin = Path.Combine(folder, "App", "bin", "Debug", "net11.0");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "App.xml"), Documentation);
    }

    /// <summary>F6 five times: from the Solution Explorer to the Document Explorer, and the documentation read.</summary>
    private static async Task OpenDocumentExplorerAsync(DevelopmentStudioDialog dialog)
    {
        for (int press = 0; press < 5; press++) await dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        await WaitUntilAsync(() => !dialog.ExplorerRows().Any(row => row.Contains("reading the documentation", StringComparison.Ordinal)), "the documentation to be read");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F6ShowsEachProjectCollapsedWithItsDocumentationOnTheHotKeyBar()
    {
        string folder = NewFolder(withDocumentation: true);
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenDocumentExplorerAsync(dialog);

            CollectionAssert.AreEqual(new[] { "▸ App" }, dialog.ExplorerRows().ToArray());
            Assert.IsTrue(dialog.Status.StartsWith("Document Explorer:", StringComparison.Ordinal), "the first F6 to the explorer says what it does");
            CollectionAssert.Contains(dialog.HotKeyCommands.ToList(), "Enter-Expand", "the hot key bar lists what Enter does here");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RightExpandsTheProjectIntoItsNamespacesTypesAndMembers()
    {
        string folder = NewFolder(withDocumentation: true);
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenDocumentExplorerAsync(dialog);

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            CollectionAssert.AreEqual(new[] { "▾ App", "  ▸ Shop" }, dialog.ExplorerRows().ToArray());

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            CollectionAssert.AreEqual(
                new[] { "▾ App", "  ▾ Shop", "    ▸ Util  Helpers." },
                dialog.ExplorerRows().ToArray(),
                "a type shows its summary, and its members are listed under it when it is expanded");

            await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.RightArrow));
            CollectionAssert.AreEqual(
                new[] { "▾ App", "  ▾ Shop", "    ▾ Util  Helpers.", "        Run(String)  Runs it." },
                dialog.ExplorerRows().ToArray());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AProjectWithoutDocumentationSaysHowToGetIt()
    {
        string folder = NewFolder(withDocumentation: false);
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenDocumentExplorerAsync(dialog);

            string row = dialog.ExplorerRows().Single();
            Assert.IsTrue(row.Contains("App", StringComparison.Ordinal), row);
            Assert.IsTrue(row.Contains("GenerateDocumentationFile", StringComparison.Ordinal), row);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlRReadsTheDocumentationAgainOnceABuildHasWritten()
    {
        string folder = NewFolder(withDocumentation: false);
        try
        {
            var dialog = await OpenAsync(folder);
            await OpenDocumentExplorerAsync(dialog);
            Assert.IsFalse(dialog.ExplorerRows().Any(row => row.Contains("▸", StringComparison.Ordinal)), "no documentation yet");

            WriteDocumentation(folder);
            await dialog.HandleKeyEventAsync(Key(ConsoleKey.R, control: true));

            await WaitUntilAsync(() => dialog.ExplorerRows().Any(row => row == "▸ App"), "the documentation written by a build to be listed");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
