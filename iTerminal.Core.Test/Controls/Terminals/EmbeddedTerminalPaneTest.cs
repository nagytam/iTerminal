using System.Text;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Pty;
using iConsole.Test.Core;
using StringAssert = Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert;
using iTerminal.Core.Commands;
using iTerminal.Core.Controls.Terminals;
using iTerminal.Core.Services.Shell;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Controls.Terminals.Test;

[TestClass]
public class EmbeddedTerminalPaneTest
{
    private sealed class FakeTerminal : IPseudoTerminal
    {
        public List<string> Written { get; } = [];
        public List<(int Columns, int Rows)> Resizes { get; } = [];
        public int ProcessId => 1;
        public bool IsRunning { get; set; } = true;
        public int? ExitCode { get; set; }
        public bool Disposed { get; private set; }

        public void Write(ReadOnlySpan<byte> bytes) => Written.Add(Encoding.UTF8.GetString(bytes));
        public void Resize(int columns, int rows) => Resizes.Add((columns, rows));
        public void Kill() { }
        public void Dispose() => Disposed = true;
    }

    private sealed class FakeService : IPseudoTerminalService
    {
        public bool IsSupported { get; set; } = true;
        public List<PseudoTerminalStartInfo> Starts { get; } = [];
        public List<FakeTerminal> Terminals { get; } = [];
        public Action<byte[]>? Output { get; private set; }
        public Action? Exit { get; private set; }

        /// <summary>Runs inside <see cref="Start"/>, before it returns, as a program that talks at once would.</summary>
        public Action? OnStart { get; set; }

        public IPseudoTerminal Start(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
        {
            Starts.Add(info);
            Output = onOutput;
            Exit = onExit;
            var terminal = new FakeTerminal();
            Terminals.Add(terminal);
            OnStart?.Invoke();
            return terminal;
        }
    }

    private static (EmbeddedTerminalPane Pane, FakeService Service) Create(int width = 22, int height = 6)
    {
        var service = new FakeService();
        var shell = new InteractiveShellCommand(Mock.Of<IContentModelService>(), Mock.Of<IInteractiveShellService>());
        var pane = new EmbeddedTerminalPane(service, shell, new TestThemeService())
        {
            ViewSize = new Size(width, height),
        };
        return (pane, service);
    }

    private static ScreenBuffer Render(EmbeddedTerminalPane pane)
    {
        var buffer = new ScreenBuffer((int)pane.ViewSize.Width, (int)pane.ViewSize.Height);
        pane.Draw(buffer);
        return buffer;
    }

    /// <summary>The content of row <paramref name="y"/> inside the frame.</summary>
    private static string Row(ScreenBuffer screen, int y) => screen.Line(y + 1).Substring(1, screen.Line(y + 1).Length - 2).TrimEnd();

    [TestMethod]
    public void Start_UsesTheSizeInsideTheFrame()
    {
        var (pane, service) = Create(22, 6);
        pane.EnsureStarted();
        Assert.AreEqual(1, service.Starts.Count);
        Assert.AreEqual((20, 4), (service.Starts[0].Columns, service.Starts[0].Rows));
    }

    [TestMethod]
    public void Output_IsDrawnFromTheEmulator()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        service.Output!(Encoding.UTF8.GetBytes("hello\r\nworld"));

        var screen = Render(pane);
        Assert.AreEqual("hello", Row(screen, 0));
        Assert.AreEqual("world", Row(screen, 1));
    }

    [TestMethod]
    public void Output_SplitAUtf8CharacterAcrossReads_DecodesIt()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        var bytes = Encoding.UTF8.GetBytes("é");
        service.Output!(bytes[..1]);
        service.Output!(bytes[1..]);

        Assert.AreEqual("é", Row(Render(pane), 0));
    }

    [TestMethod]
    public async Task Keys_AreWrittenToTheProgram()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();

        var handled = await pane.HandleKeyEventAsync(new KeyEvent('a', ConsoleKey.A, false, false, false));

        Assert.IsTrue(handled);
        Assert.AreEqual("a", service.Terminals[0].Written.Single());
    }

    [TestMethod]
    public async Task TheToggleKey_IsNotSentToTheProgram()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();

        var handled = await pane.HandleKeyEventAsync(new KeyEvent('\u0010', ConsoleKey.P, true, false, true));

        Assert.IsFalse(handled, "the content hides the pane on this key");
        Assert.AreEqual(0, service.Terminals[0].Written.Count);
    }

    [TestMethod]
    public async Task ShiftPageUp_ScrollsTheHistory_AndTheNextKeyReturnsToTheLiveScreen()
    {
        var (pane, service) = Create(22, 4);
        pane.EnsureStarted();
        var lines = string.Concat(Enumerable.Range(1, 12).Select(i => $"line{i:00}\r\n"));
        service.Output!(Encoding.UTF8.GetBytes(lines));

        await pane.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.PageUp, true, false, false));
        var scrolled = Row(Render(pane), 0);
        Assert.AreNotEqual("line09", scrolled, "the view moved back into the scrollback");
        Assert.AreEqual(0, service.Terminals[0].Written.Count, "scrolling is not sent to the program");

        await pane.HandleKeyEventAsync(new KeyEvent('x', ConsoleKey.X, false, false, false));
        Assert.AreEqual("x", service.Terminals[0].Written.Single());
    }

    [TestMethod]
    public void Exit_ShowsTheExitCodeOnTheLastRow()
    {
        var (pane, service) = Create(60, 5);
        pane.EnsureStarted();
        service.Terminals[0].ExitCode = 3;
        service.Terminals[0].IsRunning = false;
        service.Exit!();
        pane.OnIdle();

        StringAssert.Contains(Row(Render(pane), 2), "exited with code 3");
        Assert.IsFalse(pane.IsSessionRunning);
    }

    [TestMethod]
    public async Task EnterAfterExit_StartsANewShell()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        service.Terminals[0].IsRunning = false;
        service.Exit!();

        var handled = await pane.HandleKeyEventAsync(new KeyEvent('\r', ConsoleKey.Enter, false, false, false));

        Assert.IsTrue(handled);
        Assert.AreEqual(2, service.Starts.Count);
        Assert.IsTrue(pane.IsSessionRunning);
    }

    [TestMethod]
    public void WithoutAPseudoTerminal_TheLineSaysSo()
    {
        var (pane, service) = Create(60, 5);
        service.IsSupported = false;
        pane.EnsureStarted();

        StringAssert.Contains(Row(Render(pane), 2), "not available on this platform", "the status is on the last row");
        Assert.AreEqual(0, service.Starts.Count);
    }

    [TestMethod]
    public void Resize_ResizesTheEmulatorAndTheProgram()
    {
        var (pane, service) = Create(22, 6);
        pane.EnsureStarted();

        pane.ViewSize = new Size(32, 8);
        pane.OnInitializeLayout();

        Assert.AreEqual((30, 6), service.Terminals[0].Resizes.Last());
    }

    [TestMethod]
    public void Dispose_EndsTheProgram()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        pane.Dispose();

        Assert.IsTrue(service.Terminals[0].Disposed);
    }

    [TestMethod]
    public void ToggleKey_IsCtrlShiftY()
    {
        Assert.IsTrue(ToggleEmbeddedTerminalCommand.IsToggleKey(new KeyEvent('\u0010', ConsoleKey.P, true, false, true)));
        Assert.IsFalse(ToggleEmbeddedTerminalCommand.IsToggleKey(new KeyEvent('\u0010', ConsoleKey.P, false, false, true)));
    }

    [TestMethod]
    public void TheProgramsQuestions_AreAnsweredOnTheTerminal()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        service.Output!("\u001b[6n\u001b[5n"u8.ToArray());

        Assert.AreEqual("\u001b[1;1R\u001b[0n", string.Concat(service.Terminals[0].Written));
    }

    [TestMethod]
    public void AQuestionAskedBeforeTheTerminalIsAssigned_IsAnsweredAfterStart()
    {
        var service = new FakeService();
        var shell = new InteractiveShellCommand(Mock.Of<IContentModelService>(), Mock.Of<IInteractiveShellService>());
        var pane = new EmbeddedTerminalPane(service, shell, new TestThemeService()) { ViewSize = new Size(22, 6) };
        service.OnStart = () => service.Output!("\u001b[6n"u8.ToArray());

        pane.EnsureStarted();

        Assert.AreEqual("\u001b[1;1R", string.Concat(service.Terminals[0].Written));
    }

    [TestMethod]
    public async Task ArrowKeys_FollowTheProgramsCursorKeyMode()
    {
        var (pane, service) = Create();
        pane.EnsureStarted();
        service.Output!("\u001b[?1h"u8.ToArray());

        await pane.HandleKeyEventAsync(new KeyEvent('\0', ConsoleKey.UpArrow, false, false, false));

        Assert.AreEqual("\u001bOA", service.Terminals[0].Written.Single());
    }
}
