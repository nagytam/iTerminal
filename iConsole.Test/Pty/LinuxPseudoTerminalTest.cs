using System.Text;
using iConsole.Emulation;
using iConsole.Pty;

namespace iConsole.Test.Pty;

/// <summary>
/// Runs real programs on a pseudo-terminal, so these tests are Linux-only. Each starts a short-lived program of its own.
/// </summary>
[TestClass]
public class LinuxPseudoTerminalTest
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

        public void WaitFor(Func<bool> condition, int milliseconds = 10_000)
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (!condition() && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(20);
            }
        }
    }

    private static PseudoTerminalStartInfo Shell(string script, int columns = 80, int rows = 24) =>
        new("/bin/sh", ["-c", script], null, columns, rows);

    [TestMethod]
    [Timeout(60_000)]
    public void Output_IsDeliveredAndTheExitCodeIsReported()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(Shell("printf hello; exit 3"), capture.Output, capture.Exit);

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
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(Shell("read line; printf '[%s]' \"$line\""), capture.Output, capture.Exit);

        terminal.Write("abc\r"u8);
        capture.WaitFor(() => capture.Exited);
        StringAssert.Contains(capture.Text, "[abc]");
        Assert.AreEqual(0, terminal.ExitCode);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void CtrlC_InterruptsTheProgram_BecauseItHasAControllingTerminal()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("/bin/sleep", ["30"], null, 80, 24), capture.Output, capture.Exit);

        Thread.Sleep(300);
        terminal.Write(new byte[] { 0x03 });
        capture.WaitFor(() => capture.Exited);

        Assert.IsTrue(capture.Exited, "Ctrl+C should end sleep");
        Assert.AreEqual(128 + 2, terminal.ExitCode, "sleep was killed by SIGINT");
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Resize_SetsTheWindowSizeOfTheProgramsTerminal()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        var capture = new Capture();
        using var terminal = new PseudoTerminalService().Start(Shell("sleep 1; stty size", 80, 24), capture.Output, capture.Exit);

        terminal.Resize(132, 43);
        capture.WaitFor(() => capture.Exited);
        StringAssert.Contains(capture.Text, "43 132");
    }

    [TestMethod]
    [Timeout(60_000)]
    public void Dispose_EndsTheProgram()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        var capture = new Capture();
        var terminal = new PseudoTerminalService().Start(new PseudoTerminalStartInfo("/bin/sleep", ["60"], null, 80, 24), capture.Output, capture.Exit);
        terminal.Dispose();
        capture.WaitFor(() => capture.Exited, 15_000);
        Assert.IsTrue(capture.Exited);
    }

    [TestMethod]
    public void Start_WithAMissingProgram_Throws()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        Assert.ThrowsExactly<System.ComponentModel.Win32Exception>(() =>
            new PseudoTerminalService().Start(new PseudoTerminalStartInfo("/no/such/program", [], null, 80, 24), _ => { }, () => { }));
    }

    [TestMethod]
    [Timeout(60_000)]
    public void AnAnswerToACursorPositionRequest_ReachesTheProgram()
    {
        if (!OperatingSystem.IsLinux()) Assert.Inconclusive("Linux only.");

        // The emulator answers the request as the pane does: the answer is written back to the program's input.
        var emulator = new TerminalEmulator(80, 24);
        var capture = new Capture();
        var sync = new object();
        IPseudoTerminal? terminal = null;

        void Answer()
        {
            var reply = emulator.TakeResponses();
            if (reply.Length > 0 && terminal is not null) terminal.Write(Encoding.UTF8.GetBytes(reply));
        }

        // The output callback waits for the lock, which is held until the terminal has been assigned.
        lock (sync)
        {
            terminal = new PseudoTerminalService().Start(
                Shell("stty raw -echo; printf '\\033[6n'; dd bs=1 count=6 2>/dev/null; printf DONE"),
                bytes =>
                {
                    lock (sync)
                    {
                        emulator.Feed(Encoding.UTF8.GetString(bytes));
                        Answer();
                    }
                    capture.Output(bytes);
                },
                capture.Exit);
        }

        try
        {
            capture.WaitFor(() => capture.Exited);
            StringAssert.Contains(capture.Text, "DONE", $"output was [{capture.Text.Replace("\u001b", "ESC")}] exit {terminal.ExitCode}");
            Assert.AreEqual(0, terminal.ExitCode);
        }
        finally
        {
            terminal.Dispose();
        }
    }
}
