namespace iConsole.Pty;

/// <summary>What to start on a pseudo-terminal.</summary>
/// <param name="FileName">The program, looked up on the PATH when it has no directory.</param>
/// <param name="Arguments">The arguments after the program name.</param>
/// <param name="WorkingDirectory">Where the program starts, or null for the current directory.</param>
/// <param name="Columns">The initial width in cells.</param>
/// <param name="Rows">The initial height in cells.</param>
/// <param name="Environment">Variables added to the inherited environment. A value of null removes the variable.</param>
public sealed record PseudoTerminalStartInfo(
    string FileName,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory,
    int Columns,
    int Rows,
    IReadOnlyDictionary<string, string?>? Environment = null);

/// <summary>A program running on a pseudo-terminal. The program writes its output to the master, which this object reads.</summary>
public interface IPseudoTerminal : IDisposable
{
    int ProcessId { get; }

    /// <summary>True until the program has exited and been reaped.</summary>
    bool IsRunning { get; }

    /// <summary>The exit code once <see cref="IsRunning"/> is false; null while the program runs.</summary>
    int? ExitCode { get; }

    /// <summary>Sends bytes to the program's input, as keystrokes typed at its terminal.</summary>
    void Write(ReadOnlySpan<byte> bytes);

    /// <summary>Tells the program the new size, and it redraws itself.</summary>
    void Resize(int columns, int rows);

    /// <summary>Asks the program to stop (SIGHUP), and kills it if it does not stop soon.</summary>
    void Kill();
}

/// <summary>Starts programs on pseudo-terminals. The pane uses this interface, so a test can replace it.</summary>
public interface IPseudoTerminalService
{
    /// <summary>False where no pseudo-terminal back end exists; <see cref="Start"/> then throws.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Starts the program. <paramref name="onOutput"/> is called on a background thread with each chunk of bytes the program
    /// writes, in order. <paramref name="onExit"/> is called once on a background thread after the program has ended.
    /// </summary>
    IPseudoTerminal Start(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit);
}
