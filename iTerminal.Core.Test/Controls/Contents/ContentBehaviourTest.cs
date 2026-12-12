using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Services.Shell;
using iTerminal.Application.Services;
using iTerminal.Application.Extensions;
using iTerminal.Application.AI;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Controls.Contents;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Pty;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Commands;
using iTerminal.Core.Services.Shell;
using iTerminal.Core.Controls.Terminals;
using iTerminal.Core.Model;
using iTerminal.Core.Services;
using Microsoft.Extensions.Options;
using Moq;
using Serilog;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Controls.Contents;

/// <summary>
/// The main area: two file panels over a bottom bar (the AI prompt or the terminal), or the terminal
/// full screen. What is pinned down is what is on screen, and where the cursor is, after each switch.
/// </summary>
[TestClass]
public class ContentBehaviourTest
{
    private sealed record Setup(Content Content, FilePanel Left, FilePanel Right, AiPromptBar AiBar, TerminalPanel Terminal);

    private const int BarHeight = 5;

    private static Setup Create(int width = 120, int height = 40, bool withBar = true)
    {
        var theme = TestTheme();
        var taskManager = new Mock<TaskManager>(MockBehavior.Loose).Object;
        var contentModelService = new Mock<IContentModelService>();
        var terminalModel = new TerminalModel(taskManager, contentModelService.Object);
        var settings = new Mock<ISettingsService>();
        settings.Setup(s => s.Get(It.IsAny<string>())).Returns((string?)null);
        var factory = new FilePanelFactory(LenientDialogCommands.Factory(), taskManager, contentModelService.Object, terminalModel, Mock.Of<IMemoryCacheService>(), settings.Object, Mock.Of<ILogger>(), theme);

        var aiModel = new AiChatModel();
        var aiBar = new AiPromptBar(aiModel, Mock.Of<IAiChatService>(), LenientDialogCommands.Factory(new iTerminal.Presentation.Dialogs.AiModelDialog(aiModel, new iTerminal.Core.Test.Helper.FakeAiModelSelection(), [], null, theme)), Mock.Of<IDateTimeProviderService>(), theme);
        var terminal = new TerminalPanel(terminalModel, contentModelService.Object, theme);
        var bottomBar = withBar ? new AiBottomBarContribution(aiBar, Options.Create(new AiOptions { BarHeight = BarHeight })) : null;
        var content = new Content(factory, terminal, contentModelService.Object, theme, bottomBar)
        {
            ViewSize = new Size(width, height),
        };
        content.OnInitializeLayout();

        var panels = content.Controls.AsSnapshot().OfType<FilePanel>().ToList();
        return new Setup(content, panels[0], panels[1], withBar ? aiBar : null!, terminal);
    }

    /// <summary>
    /// Behaviour pin, not a new behaviour: with no bottom bar contributed (the Core-only hosts), the content lays out its two
    /// panels and holds no bar control. Without a bar it still reserves the default five rows, as it did before the contribution.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public void WithoutABottomBarTheContentHoldsTwoPanelsAndNoBarControl()
    {
        var s = Create(withBar: false);

        Assert.AreEqual(2, s.Content.Controls.AsSnapshot().OfType<FilePanel>().Count());
        Assert.AreEqual(0, s.Content.Controls.AsSnapshot().OfType<IBottomBar>().Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AtAnOddWidthThePanelsStillCoverEveryColumn()
    {
        // Two halves of 121 left column 120 to nobody, and nothing repainted it.
        var s = Create(width: 121);

        Assert.AreEqual(60, (int)s.Left.ViewSize.Width);
        Assert.AreEqual(61, (int)s.Right.ViewSize.Width);
        Assert.AreEqual(60, (int)s.Right.Position.X);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePanelsSitAboveTheBottomBar()
    {
        var s = Create(height: 40);

        Assert.AreEqual(40 - BarHeight, (int)s.Left.ViewSize.Height);
        Assert.AreEqual(40 - BarHeight, (int)s.AiBar.Position.Y);
        Assert.IsTrue(s.AiBar.IsVisible);
        Assert.IsFalse(s.Terminal.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheFullScreenTerminalHidesEverythingElseAndTakesTheWholeArea()
    {
        var s = Create();

        s.Content.ToggleTerminalPanel();

        Assert.IsTrue(s.Terminal.IsVisible);
        Assert.IsTrue(s.Terminal.IsFocused);
        Assert.IsFalse(s.Left.IsVisible || s.Right.IsVisible || s.AiBar.IsVisible);
        Assert.AreEqual(s.Content.ViewSize, s.Terminal.ViewSize);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ClosingTheTerminalReturnsToThePanelThatHadTheCursor()
    {
        // It always went back to the left panel.
        var s = Create();
        s.Right.SetFocus();

        s.Content.ToggleTerminalPanel();
        s.Content.ToggleTerminalPanel();

        Assert.IsTrue(s.Right.IsFocused);
        Assert.IsTrue(s.Left.IsVisible && s.Right.IsVisible && s.AiBar.IsVisible);
        Assert.IsFalse(s.Terminal.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CyclingTheBottomBarSwapsTheAiPromptForTheTerminalAndBack()
    {
        var s = Create();

        s.Content.CycleBottomBarMode();

        Assert.IsTrue(s.Terminal.IsVisible && s.Terminal.IsFocused);
        Assert.IsFalse(s.AiBar.IsVisible);
        Assert.AreEqual(new Size(120, BarHeight), s.Terminal.ViewSize, "a bar, not the whole screen");
        Assert.AreEqual(40 - BarHeight, (int)s.Terminal.Position.Y);

        s.Content.CycleBottomBarMode();

        Assert.IsTrue(s.AiBar.IsVisible && s.AiBar.IsFocused);
        Assert.IsFalse(s.Terminal.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CyclingIsIgnoredWhileTheTerminalIsFullScreen()
    {
        var s = Create();
        s.Content.ToggleTerminalPanel();

        s.Content.CycleBottomBarMode();

        Assert.IsTrue(s.Terminal.IsVisible);
        Assert.IsFalse(s.Left.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheShowMethodsPutTheScreenInEachState()
    {
        var s = Create();

        s.Content.ShowFullTerminal();
        Assert.IsTrue(s.Terminal.IsVisible && !s.Left.IsVisible);

        s.Content.ShowTerminalBar();
        Assert.IsTrue(s.Terminal.IsVisible && s.Left.IsVisible && !s.AiBar.IsVisible);

        s.Content.ShowAiBar();
        Assert.IsTrue(s.AiBar.IsVisible && s.AiBar.IsFocused && !s.Terminal.IsVisible);

        s.Content.ShowFilePanels();
        Assert.IsTrue(s.Left.IsVisible && s.Left.IsFocused && s.AiBar.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheFocusMethodsMoveTheCursor()
    {
        var s = Create();

        s.Content.FocusRightPanel();
        Assert.IsTrue(s.Right.IsFocused);

        s.Content.FocusAiBar();
        Assert.IsTrue(s.AiBar.IsFocused);

        s.Content.FocusLeftPanel();
        Assert.IsTrue(s.Left.IsFocused);

        s.Content.ShowTerminalBar();
        s.Content.FocusTerminalBar();
        Assert.IsTrue(s.Terminal.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ControlShiftOTogglesTheCommandLog()
    {
        // Ctrl+O is the interactive shell now; the full-screen command log moved to Ctrl+Shift+O.
        // (It was once bound to Alt+O — which the focused file panel takes for its type-to-search,
        // so the key never reached the command.)
        var s = Create();

        var handled = await s.Content.HandleKeyEventAsync(Key(ConsoleKey.O, '\x0f', shift: true, control: true));

        Assert.IsTrue(handled);
        Assert.IsTrue(s.Terminal.IsVisible && !s.Left.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TabCyclesThroughThePanelsAndTheBottomBarAndShiftTabGoesBack()
    {
        // Driven through the browsers' own Tab handlers: the key binding itself needs a loaded
        // content model, which this harness does not build.
        var s = Create();
        s.Content.FocusLeftPanel();
        ContentBrowser Browser(FilePanel panel) => panel.Controls.AsSnapshot().OfType<ContentBrowser>().Single();

        Browser(s.Left).OnHandleTabForward();
        Assert.IsTrue(s.Right.IsFocused, "left to right");

        Browser(s.Right).OnHandleTabForward();
        Assert.IsTrue(s.AiBar.IsFocused, "right to the AI prompt");

        s.AiBar.OnHandleTabBackward();
        Assert.IsTrue(s.Right.IsFocused, "and back");

        Browser(s.Left).OnHandleTabBackward();
        Assert.IsTrue(s.AiBar.IsFocused, "back from the left panel wraps round to the bottom bar");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FromTheTerminalBarTabGoesBackToThePanels()
    {
        var s = Create();
        s.Content.ShowTerminalBar();
        Assert.IsTrue(s.Terminal.IsFocused);

        s.Terminal.OnHandleTabForward();
        Assert.IsTrue(s.Left.IsFocused, "on round to the left panel");

        s.Content.ShowTerminalBar();
        s.Terminal.OnHandleTabBackward();
        Assert.IsTrue(s.Right.IsFocused, "back to the right panel");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void InTheFullScreenTerminalTabStaysInTheTerminal()
    {
        var s = Create();
        s.Content.ShowFullTerminal();

        s.Terminal.OnHandleTabForward();

        Assert.IsTrue(s.Terminal.IsFocused, "nothing else is on screen to go to");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ResizingLaysTheAreaOutAgain()
    {
        var s = Create();

        s.Content.OnWindowSizeChanged(this, new Size(80, 20));

        Assert.AreEqual(40, (int)s.Left.ViewSize.Width);
        Assert.AreEqual(20 - BarHeight, (int)s.Left.ViewSize.Height);
    }
    /// <summary>The content with a shell pane in its bottom slot, as the application builds it, over a fake pseudo-terminal.</summary>
    private static (Content Content, FilePanel Left, AiPromptBar AiBar, TerminalPanel Terminal, EmbeddedTerminalPane Shell) CreateWithShell(int width = 120, int height = 40)
    {
        var theme = TestTheme();
        var taskManager = new Mock<TaskManager>(MockBehavior.Loose).Object;
        var contentModelService = new Mock<IContentModelService>();
        var terminalModel = new TerminalModel(taskManager, contentModelService.Object);
        var settings = new Mock<ISettingsService>();
        settings.Setup(s => s.Get(It.IsAny<string>())).Returns((string?)null);
        var factory = new FilePanelFactory(LenientDialogCommands.Factory(), taskManager, contentModelService.Object, terminalModel, Mock.Of<IMemoryCacheService>(), settings.Object, Mock.Of<ILogger>(), theme);

        var aiModel = new AiChatModel();
        var aiBar = new AiPromptBar(aiModel, Mock.Of<IAiChatService>(), LenientDialogCommands.Factory(new iTerminal.Presentation.Dialogs.AiModelDialog(aiModel, new iTerminal.Core.Test.Helper.FakeAiModelSelection(), [], null, theme)), Mock.Of<IDateTimeProviderService>(), theme);
        var terminal = new TerminalPanel(terminalModel, contentModelService.Object, theme);
        var bottomBar = new AiBottomBarContribution(aiBar, Options.Create(new AiOptions { BarHeight = BarHeight }));

        var pseudoTerminals = new Mock<IPseudoTerminalService>();
        pseudoTerminals.Setup(p => p.IsSupported).Returns(true);
        pseudoTerminals.Setup(p => p.Start(It.IsAny<PseudoTerminalStartInfo>(), It.IsAny<Action<byte[]>>(), It.IsAny<Action>()))
            .Returns(() => Mock.Of<IPseudoTerminal>(t => t.IsRunning == true));
        var shell = new EmbeddedTerminalPane(
            pseudoTerminals.Object,
            new InteractiveShellCommand(Mock.Of<IContentModelService>(), Mock.Of<IInteractiveShellService>()),
            theme);

        var content = new Content(factory, terminal, contentModelService.Object, theme, bottomBar, embeddedTerminal: shell)
        {
            ViewSize = new Size(width, height),
        };
        content.OnInitializeLayout();

        var left = content.Controls.AsSnapshot().OfType<FilePanel>().First();
        return (content, left, aiBar, terminal, shell);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CyclingVisitsTheAiPromptTheCommandLineAndTheShellInTurn()
    {
        var s = CreateWithShell();

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Terminal.IsVisible && s.Terminal.IsFocused);
        Assert.IsFalse(s.Shell.IsVisible);

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused, "the shell takes the bottom slot and the focus");
        Assert.IsFalse(s.Terminal.IsVisible);
        Assert.IsFalse(s.AiBar.IsVisible);
        Assert.IsTrue(s.Shell.IsSessionRunning, "the shell starts when it is first shown");
        Assert.AreEqual(40 * 2 / 5, (int)s.Shell.ViewSize.Height, "two fifths of the screen");
        Assert.AreEqual(40 - 40 * 2 / 5, (int)s.Shell.Position.Y, "the panels keep the rest, above it");

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.AiBar.IsVisible && s.AiBar.IsFocused, "the shell cycles back to the AI prompt");
        Assert.IsFalse(s.Shell.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlBCyclesTheBarFromTheAiPromptTheCommandLineAndTheFocusedShell()
    {
        var s = CreateWithShell();

        Assert.IsTrue(await s.Content.HandleKeyEventAsync(Key(ConsoleKey.B, '\x02', control: true)));
        Assert.IsTrue(s.Terminal.IsVisible && s.Terminal.IsFocused, "from the AI prompt to the command line");

        Assert.IsTrue(await s.Content.HandleKeyEventAsync(Key(ConsoleKey.B, '\x02', control: true)));
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused, "from the command line to the shell");

        // The shell has the focus and a program running in it: the key must still cycle, not reach the program.
        Assert.IsTrue(await s.Content.HandleKeyEventAsync(Key(ConsoleKey.B, '\x02', control: true)));
        Assert.IsTrue(s.AiBar.IsVisible && s.AiBar.IsFocused, "from the focused shell back to the AI prompt");
        Assert.IsFalse(s.Shell.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheShellKeepsItsSessionAcrossASwitchAway()
    {
        var s = CreateWithShell();
        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Shell.IsSessionRunning);

        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();

        Assert.IsTrue(s.Shell.IsSessionRunning, "switching away hides the shell; it does not end it");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CyclingSkipsThePowerShellStopWhileTheShellIsShowingPowerShell()
    {
        var s = CreateWithShell();
        s.Shell.NewSession(new ShellChoice("PowerShell", "/usr/bin/pwsh", ["-NoLogo"]));
        Assert.IsTrue(s.Shell.ActiveSessionMatches(ShellLaunch.IsPowerShell));

        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused, "the shell pane is the second stop");

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.AiBar.IsVisible, "PowerShell is already the shown session, so the next stop is the AI prompt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CyclingReachesPowerShellAfterTheShellAndReturnsToTheAiPrompt()
    {
        var s = CreateWithShell();
        // The first session is named explicitly: the default shell is whatever the machine has, and on a runner with pwsh it is PowerShell.
        s.Shell.NewSession(new ShellChoice("bash", "/bin/bash", []));
        Assert.IsFalse(s.Shell.ActiveSessionMatches(ShellLaunch.IsPowerShell), "the first session is the explicit bash, not the machine's default");
        s.Shell.NewSession(new ShellChoice("PowerShell", "/usr/bin/pwsh", ["-NoLogo"]));
        s.Shell.ActivateSession(0);
        Assert.IsFalse(s.Shell.ActiveSessionMatches(ShellLaunch.IsPowerShell));

        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused);
        Assert.IsFalse(s.Shell.ActiveSessionMatches(ShellLaunch.IsPowerShell), "the shell stop shows the session that was active");

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused, "the PowerShell stop shows the pane on its session");
        Assert.IsTrue(s.Shell.ActiveSessionMatches(ShellLaunch.IsPowerShell));
        Assert.IsFalse(s.Terminal.IsVisible);
        Assert.IsFalse(s.AiBar.IsVisible);

        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.AiBar.IsVisible && s.AiBar.IsFocused);
        Assert.IsFalse(s.Shell.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CtrlShiftPLeavesTheShellForTheBarItCameFromAndBack()
    {
        var s = CreateWithShell();
        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.Terminal.IsVisible);

        s.Content.ToggleEmbeddedTerminal();
        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused);

        s.Content.ToggleEmbeddedTerminal();
        Assert.IsFalse(s.Shell.IsVisible);
        Assert.IsTrue(s.Terminal.IsVisible, "back to the command line it came from, not the AI prompt");
        Assert.IsFalse(s.AiBar.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheShellIsNotShownOverTheFullScreenCommandLogAndComesBackAfter()
    {
        var s = CreateWithShell();
        s.Content.ToggleEmbeddedTerminal();

        s.Content.ToggleTerminalPanel();
        Assert.IsFalse(s.Shell.IsVisible);

        s.Content.ToggleTerminalPanel();
        Assert.IsTrue(s.Shell.IsVisible, "the shell is still the bottom slot's mode");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheSwitcher_ListsEveryBarAndMarksTheOneShown()
    {
        var s = CreateWithShell();

        var items = SwitchBottomBarCommand.BuildItems(s.Content);

        var texts = items.Where(i => !i.IsSeparator).Select(i => i.Text.Trim('•', ' ')).ToList();
        CollectionAssert.Contains(texts, "AI bar");
        CollectionAssert.Contains(texts, "Command line");
        CollectionAssert.Contains(texts, "Full-screen command log");
        StringAssert.Contains(items.Single(i => i.Text.Contains("AI bar")).Title, "•", "the bar shown is marked");
        Assert.IsFalse(items.Single(i => i.Text.Contains("Command line")).Title.Contains('•'));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheSwitcher_ChoosingAShellShowsItAndFocusesIt()
    {
        var s = CreateWithShell();
        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        Assert.IsTrue(s.AiBar.IsVisible, "back at the AI bar after three presses");

        var items = SwitchBottomBarCommand.BuildItems(s.Content);
        items.Single(i => i.Text.Contains("Shell 1:")).Execute!().Wait();

        Assert.IsTrue(s.Shell.IsVisible && s.Shell.IsFocused, "the shell is shown and focused");
        Assert.IsFalse(s.AiBar.IsVisible);

        items = SwitchBottomBarCommand.BuildItems(s.Content);
        items.Single(i => i.Text.Contains("New shell")).Execute!().Wait();

        Assert.AreEqual(2, s.Content.ShellSessions.Count, "New shell adds a second shell and shows it");
        Assert.IsTrue(s.Shell.IsFocused);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheSwitcher_CloseOffersOnlyEndedShells()
    {
        var s = CreateWithShell();
        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();
        s.Content.CycleBottomBarMode();

        var items = SwitchBottomBarCommand.BuildItems(s.Content);

        Assert.IsFalse(items.Any(i => i.Text.StartsWith("Close shell")), "a running shell is not offered for closing");
    }
}
