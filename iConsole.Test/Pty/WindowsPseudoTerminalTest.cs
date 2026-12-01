using System.Text;
using iConsole.Pty;

namespace iConsole.Test.Pty;

/// <summary>Runs real programs on a Windows pseudo-console, so these tests are Windows-only.</summary>
[TestClass]
public class WindowsPseudoTerminalTest
{
    private sealed class Capture
    {
        private readonly object _lock = new();
        private readonly StringBuilder _text = new();
        public bool Exited { get; private set; }

        public void Output(byte[] bytes)
        {
            lock (_lock) _text.Append(Encoding.UTF8.GetString(bytes));
        }

        public void Exit()
        {
            lock (_lock) Exited = true;
        }

        public string Text
        {
            get { lock (_lock) return _text.ToString(); }
        }

        public void WaitFor(Func<bool> condition, int milliseconds = 15_000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (!condition() && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(20);
            }
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Output_IsDeliveredAndTheExitCodeIsReported()
    {
        if (!OperatingSystem.IsWindows()) Assert.Inconclusive("Windows only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("cmd.exe", ["/d", "/c", "echo hello & exit 3"], null, 80, 24), capture.Output, capture.Exit);

        capture.WaitFor(() => capture.Exited);
        Assert.IsTrue(capture.Exited);
        StringAssert.Contains(capture.Text, "hello");
        Assert.AreEqual(3, terminal.ExitCode);
        Assert.IsFalse(terminal.IsRunning);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Input_ReachesTheProgram()
    {
        if (!OperatingSystem.IsWindows()) Assert.Inconclusive("Windows only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("cmd.exe", ["/d", "/q"], null, 80, 24), capture.Output, capture.Exit);

        Thread.Sleep(500);
        terminal.Write("echo PANE_OK_123\r\nexit\r\n"u8);
        capture.WaitFor(() => capture.Exited);
        StringAssert.Contains(capture.Text, "PANE_OK_123");
        Assert.AreEqual(0, terminal.ExitCode);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Diag_LongLivedChildOutput()
    {
        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("cmd.exe", ["/d", "/c", "echo hello & ping -n 6 127.0.0.1 >nul & echo after"], null, 80, 24), capture.Output, capture.Exit);
        Thread.Sleep(1000);
        terminal.Resize(81, 25);
        capture.WaitFor(() => capture.Text.Contains("hello"), 4_000);
        var early = capture.Text;
        capture.WaitFor(() => capture.Exited);
        Assert.Fail($"EARLY[{early.Length}]: {early.Replace("\u001b", "ESC")}\nFINAL[{capture.Text.Length}]: {capture.Text.Replace("\u001b", "ESC")}");
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Dispose_EndsTheProgram()
    {
        if (!OperatingSystem.IsWindows()) Assert.Inconclusive("Windows only.");

        var capture = new Capture();
        var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("ping.exe", ["-n", "60", "127.0.0.1"], null, 80, 24), capture.Output, capture.Exit);
        Thread.Sleep(300);
        terminal.Dispose();
        capture.WaitFor(() => capture.Exited);
        Assert.IsTrue(capture.Exited);
    }

    [TestMethod]
    public void CommandLine_QuotesArgumentsThatNeedIt()
    {
        Assert.AreEqual("cmd.exe /c echo hi", WindowsPseudoTerminal.CommandLine("cmd.exe", ["/c", "echo", "hi"]));
        Assert.AreEqual("\"C:\\Program Files\\x.exe\" \"a b\" \"say \\\"x\\\"\"", WindowsPseudoTerminal.CommandLine("C:\\Program Files\\x.exe", ["a b", "say \"x\""]));
    }
}
