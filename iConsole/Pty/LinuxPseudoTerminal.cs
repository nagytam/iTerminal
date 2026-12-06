using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using iConsole.Interop;

namespace iConsole.Pty;

/// <summary>
/// A program on a Linux pseudo-terminal. The master is read by one thread, which owns it: it closes the master when the
/// program's last slave descriptor closes. Writes go through a second thread, so a full input buffer in the kernel
/// never blocks the caller, which is the key handler.
/// </summary>
internal sealed class LinuxPseudoTerminal : IPseudoTerminal
{
    private const int ReadBufferSize = 8192;
    private const int SigtermDelayMilliseconds = 500;

    private readonly Action<byte[]> _onOutput;
    private readonly Action _onExit;
    private readonly Channel<Command> _commands = Channel.CreateUnbounded<Command>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Lock _masterLock = new();
    private readonly int _master;
    private volatile bool _running = true;
    private int? _exitCode;
    private bool _disposed;
    private bool _masterClosed;
    private Timer? _forceKill;

    public LinuxPseudoTerminal(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
    {
        _onOutput = onOutput;
        _onExit = onExit;

        _master = OpenMaster();
        try
        {
            ResizeMaster(_master, info.Columns, info.Rows);
            ProcessId = Spawn(info, _master);
        }
        catch
        {
            LibcPseudoTerminal.Close(_master);
            throw;
        }

        var reader = new Thread(ReadLoop) { IsBackground = true, Name = "pty-reader" };
        reader.Start();
        var writer = new Thread(WriteLoop) { IsBackground = true, Name = "pty-writer" };
        writer.Start();
    }

    /// <summary>One queued action for the writer thread: input bytes, or a new window size when <see cref="Input"/> is null.</summary>
    private readonly record struct Command(byte[]? Input, int Columns, int Rows);

    public int ProcessId { get; }

    public bool IsRunning => _running;

    public int? ExitCode => _exitCode;

    public void Write(ReadOnlySpan<byte> bytes)
    {
        if (_disposed || bytes.IsEmpty) return;
        _commands.Writer.TryWrite(new Command(bytes.ToArray(), 0, 0));
    }

    /// <summary>Queued behind the input, so the caller never waits for a full input buffer in the kernel.</summary>
    public void Resize(int columns, int rows)
    {
        if (_disposed) return;
        _commands.Writer.TryWrite(new Command(null, columns, rows));
    }

    public void Kill()
    {
        if (_running) LibcPseudoTerminal.Kill(ProcessId, LibcPseudoTerminal.SigHup);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _commands.Writer.TryComplete();
        if (!_running) return;

        // SIGHUP lets a shell save its history; a program that is still there after the delay is killed. The reader
        // closes the master once the program's slave is gone.
        LibcPseudoTerminal.Kill(ProcessId, LibcPseudoTerminal.SigHup);
        _forceKill = new Timer(_ =>
        {
            if (_running) LibcPseudoTerminal.Kill(ProcessId, LibcPseudoTerminal.SigKill);
        }, null, SigtermDelayMilliseconds, Timeout.Infinite);
    }

    private void ReadLoop()
    {
        var buffer = new byte[ReadBufferSize];
        try
        {
            while (true)
            {
                var count = (int)LibcPseudoTerminal.Read(_master, buffer, buffer.Length);
                if (count <= 0) break;

                var chunk = new byte[count];
                Array.Copy(buffer, chunk, count);
                _onOutput(chunk);
            }

            _exitCode = Reap();
        }
        catch (Exception)
        {
            // The reader ends with the program. A callback that throws must not leave the process unreaped.
            _exitCode ??= Reap();
        }
        finally
        {
            lock (_masterLock)
            {
                if (!_masterClosed)
                {
                    LibcPseudoTerminal.Close(_master);
                    _masterClosed = true;
                }
            }
            _forceKill?.Dispose();
            _running = false;
            try
            {
                _onExit();
            }
            catch (Exception)
            {
                // The exit callback belongs to the owner; its failure does not stop the reader.
            }
        }
    }

    private void WriteLoop()
    {
        // The channel completes when the object is disposed, so this loop ends with the object.
        while (_commands.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
        {
            while (_commands.Reader.TryRead(out var command))
            {
                lock (_masterLock)
                {
                    if (_masterClosed) return;
                    if (command.Input is { } bytes) WriteAll(bytes);
                    else ResizeMaster(_master, command.Columns, command.Rows);
                }
            }
        }
    }

    private void WriteAll(byte[] bytes)
    {
        var offset = 0;
        while (offset < bytes.Length)
        {
            var segment = offset == 0 ? bytes : bytes[offset..];
            var written = (int)LibcPseudoTerminal.Write(_master, segment, segment.Length);
            if (written <= 0) return;
            offset += written;
        }
    }

    /// <summary>Waits for the program's exit, without blocking the thread for longer than it takes to poll.</summary>
    private int Reap()
    {
        while (true)
        {
            var result = LibcPseudoTerminal.WaitPid(ProcessId, out var status, LibcPseudoTerminal.WNoHang);
            if (result == ProcessId)
            {
                _running = false;
                return DecodeStatus(status);
            }

            if (result < 0)
            {
                // ECHILD: somebody else reaped it. The code is unknown.
                _running = false;
                return -1;
            }

            Thread.Sleep(20);
        }
    }

    /// <summary>The exit code of a normal exit, or 128 plus the signal number when the program was killed.</summary>
    private static int DecodeStatus(int status)
    {
        var signal = status & 0x7f;
        return signal == 0 ? (status >> 8) & 0xff : 128 + signal;
    }

    private static int OpenMaster()
    {
        var master = LibcPseudoTerminal.PosixOpenPt(LibcPseudoTerminal.ORdWr | LibcPseudoTerminal.ONoCtty | LibcPseudoTerminal.OCloexec);
        if (master < 0) throw CreateFailure("posix_openpt");
        if (LibcPseudoTerminal.GrantPt(master) != 0 || LibcPseudoTerminal.UnlockPt(master) != 0)
        {
            LibcPseudoTerminal.Close(master);
            throw CreateFailure("grantpt or unlockpt");
        }
        return master;
    }

    private static string SlaveName(int master)
    {
        var buffer = new byte[256];
        if (LibcPseudoTerminal.PtsNameR(master, buffer, buffer.Length) != 0) throw CreateFailure("ptsname_r");
        var length = Array.IndexOf(buffer, (byte)0);
        return Encoding.UTF8.GetString(buffer, 0, length < 0 ? buffer.Length : length);
    }

    private static void ResizeMaster(int master, int columns, int rows)
    {
        var size = new LibcPseudoTerminal.WindowSize
        {
            Columns = (ushort)Math.Clamp(columns, 1, ushort.MaxValue),
            Rows = (ushort)Math.Clamp(rows, 1, ushort.MaxValue),
        };
        LibcPseudoTerminal.Ioctl(master, LibcPseudoTerminal.TiocSwinSz, ref size);
    }

    /// <summary>
    /// Starts the program in a new session whose controlling terminal is the slave. The child opens the slave as its
    /// descriptor 0 after the session starts, which makes it the controlling terminal, so Ctrl+C and job control work.
    /// </summary>
    private static int Spawn(PseudoTerminalStartInfo info, int master)
    {
        var slave = SlaveName(master);
        var arguments = new List<string> { info.FileName };
        arguments.AddRange(info.Arguments);
        var environment = BuildEnvironment(info.Environment);

        var fileActions = Marshal.AllocHGlobal(512);
        var attributes = Marshal.AllocHGlobal(1024);
        var argv = new List<nint>();
        var envp = new List<nint>();
        try
        {
            CheckSpawn(LibcPseudoTerminal.FileActionsInit(fileActions), "posix_spawn_file_actions_init");
            CheckSpawn(LibcPseudoTerminal.AttributesInit(attributes), "posix_spawnattr_init");
            CheckSpawn(LibcPseudoTerminal.AttributesSetFlags(attributes, LibcPseudoTerminal.PosixSpawnSetSid), "posix_spawnattr_setflags");
            CheckSpawn(LibcPseudoTerminal.FileActionsAddOpen(fileActions, 0, slave, LibcPseudoTerminal.ORdWr, 0), "open slave");
            CheckSpawn(LibcPseudoTerminal.FileActionsAddDup2(fileActions, 0, 1), "dup2 stdout");
            CheckSpawn(LibcPseudoTerminal.FileActionsAddDup2(fileActions, 0, 2), "dup2 stderr");
            if (!string.IsNullOrEmpty(info.WorkingDirectory))
            {
                CheckSpawn(LibcPseudoTerminal.FileActionsAddChdir(fileActions, info.WorkingDirectory), "chdir");
            }

            argv.AddRange(arguments.Select(Marshal.StringToCoTaskMemUTF8));
            argv.Add(0);
            envp.AddRange(environment.Select(Marshal.StringToCoTaskMemUTF8));
            envp.Add(0);

            var status = LibcPseudoTerminal.PosixSpawnP(out var pid, info.FileName, fileActions, attributes, [.. argv], [.. envp]);
            if (status != 0)
            {
                throw new System.ComponentModel.Win32Exception(status, $"Could not start {info.FileName}.");
            }
            return pid;
        }
        finally
        {
            LibcPseudoTerminal.FileActionsDestroy(fileActions);
            LibcPseudoTerminal.AttributesDestroy(attributes);
            Marshal.FreeHGlobal(fileActions);
            Marshal.FreeHGlobal(attributes);
            foreach (var pointer in argv.Concat(envp).Where(pointer => pointer != 0))
            {
                Marshal.FreeCoTaskMem(pointer);
            }
        }
    }

    private static void CheckSpawn(int status, string step)
    {
        if (status != 0)
        {
            throw new System.ComponentModel.Win32Exception(status, $"Could not prepare the pseudo-terminal child ({step}).");
        }
    }

    private static List<string> BuildEnvironment(IReadOnlyDictionary<string, string?>? changes)
    {
        var variables = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            variables[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
        }

        if (changes is not null)
        {
            foreach (var (name, value) in changes)
            {
                if (value is null) variables.Remove(name);
                else variables[name] = value;
            }
        }

        // The emulator understands the xterm family, so a program is told it runs under one unless the caller says otherwise.
        variables.TryAdd("TERM", "xterm-256color");
        return variables.Select(pair => $"{pair.Key}={pair.Value}").ToList();
    }

    private static InvalidOperationException CreateFailure(string step) =>
        new($"The pseudo-terminal could not be created ({step}): {Marshal.GetLastPInvokeErrorMessage()}");
}
