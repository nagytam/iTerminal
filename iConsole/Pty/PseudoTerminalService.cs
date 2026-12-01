namespace iConsole.Pty;

/// <summary>Starts programs on the pseudo-terminal back end of this platform. Only Linux has one so far.</summary>
public sealed class PseudoTerminalService : IPseudoTerminalService
{
    public bool IsSupported => OperatingSystem.IsLinux();

    public IPseudoTerminal Start(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
    {
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(onOutput);
        ArgumentNullException.ThrowIfNull(onExit);
        if (!IsSupported)
        {
            throw new PlatformNotSupportedException("An embedded terminal needs a pseudo-terminal, which this platform does not have yet.");
        }

        return new LinuxPseudoTerminal(info, onOutput, onExit);
    }
}
