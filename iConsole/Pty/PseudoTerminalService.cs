namespace iConsole.Pty;

/// <summary>
/// Starts programs on the pseudo-terminal back end of this platform: a pseudo-terminal on Linux, the pseudo-console (ConPTY)
/// on Windows 10 version 1809 and later.
/// </summary>
public sealed class PseudoTerminalService : IPseudoTerminalService
{
    private static readonly Version FirstConPtyWindows = new(10, 0, 17763);

    public bool IsSupported =>
        OperatingSystem.IsLinux() || (OperatingSystem.IsWindows() && Environment.OSVersion.Version >= FirstConPtyWindows);

    public IPseudoTerminal Start(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(onOutput);
        ArgumentNullException.ThrowIfNull(onExit);
        if (!IsSupported)
        {
            throw new PlatformNotSupportedException("An embedded terminal needs a pseudo-terminal, which this platform does not have.");
        }

        return OperatingSystem.IsWindows()
            ? new WindowsPseudoTerminal(info, onOutput, onExit)
            : new LinuxPseudoTerminal(info, onOutput, onExit);
    }
}
