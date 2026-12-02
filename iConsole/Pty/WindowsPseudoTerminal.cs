using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using iConsole.Interop;

namespace iConsole.Pty;

/// <summary>
/// A program on a Windows pseudo-console (ConPTY). The pseudo-console is closed only by the writer thread, which also owns
/// the input pipe; the waiter ends the console when the program exits, and the reader then sees the end of the output and
/// reports the exit. Writes and resizes are queued, so the caller never waits on a full input pipe.
/// </summary>
internal sealed class WindowsPseudoTerminal : IPseudoTerminal
{
    private const int ReadBufferSize = 8192;
    private const uint ErrorBrokenPipe = 109;

    /// <summary>
    /// The console renders its screen on a timer, so text the program wrote just before it exited is still inside it. Closing
    /// the console at once drops that text. After the exit the console stays open until the output has been quiet this long.
    /// </summary>
    private const long DrainQuietMilliseconds = 200;

    /// <summary>The longest wait for the output to settle after the exit, so a program that leaves output coming does not hold the console open.</summary>
    private const long DrainMaxMilliseconds = 3_000;

    private readonly Action<byte[]> _onOutput;
    private readonly Action _onExit;
    private readonly Channel<Command> _commands = Channel.CreateUnbounded<Command>(new UnboundedChannelOptions { SingleReader = true });
    private readonly IntPtr _inputWrite;
    private readonly IntPtr _outputRead;
    private readonly IntPtr _pseudoConsole;
    private readonly IntPtr _process;
    private volatile bool _running = true;
    private volatile bool _disposed;
    private int? _exitCode;
    private long _lastOutputTicks;

    /// <summary>Guards the process handle: the waiter closes it when the program ends, and Kill and Dispose may be terminating it at the same time.</summary>
    private readonly object _processLock = new();
    private bool _processClosed;

    /// <summary>One queued action for the writer thread: input bytes, a new size, or the end of the console.</summary>
    private readonly record struct Command(byte[]? Input, short Columns, short Rows, bool CloseConsole);

    public WindowsPseudoTerminal(PseudoTerminalStartInfo info, Action<byte[]> onOutput, Action onExit)
    {
        _onOutput = onOutput;
        _onExit = onExit;

        var size = new KernelPseudoConsole.ConsoleCoord { X = (short)Math.Clamp(info.Columns, 1, short.MaxValue), Y = (short)Math.Clamp(info.Rows, 1, short.MaxValue) };
        if (!KernelPseudoConsole.CreatePipe(out var inputRead, out _inputWrite, IntPtr.Zero, 0)) throw CreateFailure("CreatePipe (input)");
        if (!KernelPseudoConsole.CreatePipe(out _outputRead, out var outputWrite, IntPtr.Zero, 0))
        {
            KernelPseudoConsole.CloseHandle(inputRead);
            KernelPseudoConsole.CloseHandle(_inputWrite);
            throw CreateFailure("CreatePipe (output)");
        }

        var created = KernelPseudoConsole.CreatePseudoConsole(size, inputRead, outputWrite, 0, out _pseudoConsole);
        // The console holds its own copies of the pipe ends it needs, so the parent's are closed here.
        KernelPseudoConsole.CloseHandle(inputRead);
        KernelPseudoConsole.CloseHandle(outputWrite);
        if (created != 0)
        {
            KernelPseudoConsole.CloseHandle(_inputWrite);
            KernelPseudoConsole.CloseHandle(_outputRead);
            throw Marshal.GetExceptionForHR(created) ?? new InvalidOperationException("The pseudo-console could not be created.");
        }

        try
        {
            _process = StartProcess(info, _pseudoConsole);
        }
        catch
        {
            KernelPseudoConsole.ClosePseudoConsole(_pseudoConsole);
            KernelPseudoConsole.CloseHandle(_inputWrite);
            KernelPseudoConsole.CloseHandle(_outputRead);
            throw;
        }

        var writer = new Thread(WriteLoop) { IsBackground = true, Name = "conpty-writer" };
        var reader = new Thread(ReadLoop) { IsBackground = true, Name = "conpty-reader" };
        var waiter = new Thread(WaitLoop) { IsBackground = true, Name = "conpty-waiter" };
        writer.Start();
        reader.Start();
        waiter.Start();
    }

    public int ProcessId { get; private set; }

    public bool IsRunning => _running;

    public int? ExitCode => _exitCode;

    public void Write(ReadOnlySpan<byte> bytes)
    {
        if (_disposed || bytes.IsEmpty) return;
        _commands.Writer.TryWrite(new Command(bytes.ToArray(), 0, 0, false));
    }

    public void Resize(int columns, int rows)
    {
        if (_disposed) return;
        _commands.Writer.TryWrite(new Command(null, (short)Math.Clamp(columns, 1, short.MaxValue), (short)Math.Clamp(rows, 1, short.MaxValue), false));
    }

    public void Kill() => TerminateIfRunning();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        TerminateIfRunning();
        // The writer closes the console when the queue ends, which ends the output and so the reader.
        _commands.Writer.TryComplete();
    }

    /// <summary>Owns the input pipe and the console: the only thread that writes to either or resizes the console.</summary>
    private void WriteLoop()
    {
        var consoleOpen = true;
        try
        {
            while (_commands.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                while (_commands.Reader.TryRead(out var command))
                {
                    if (command.CloseConsole)
                    {
                        if (consoleOpen) KernelPseudoConsole.ClosePseudoConsole(_pseudoConsole);
                        consoleOpen = false;
                    }
                    else if (command.Input is { } bytes)
                    {
                        WriteAll(bytes);
                    }
                    else if (consoleOpen)
                    {
                        KernelPseudoConsole.ResizePseudoConsole(_pseudoConsole, new KernelPseudoConsole.ConsoleCoord { X = command.Columns, Y = command.Rows });
                    }
                }
            }
        }
        finally
        {
            if (consoleOpen) KernelPseudoConsole.ClosePseudoConsole(_pseudoConsole);
            KernelPseudoConsole.CloseHandle(_inputWrite);
        }
    }

    private void WriteAll(byte[] bytes)
    {
        var offset = 0;
        while (offset < bytes.Length)
        {
            var segment = offset == 0 ? bytes : bytes[offset..];
            if (!KernelPseudoConsole.WriteFile(_inputWrite, segment, segment.Length, out var written, IntPtr.Zero) || written <= 0) return;
            offset += written;
        }
    }

    /// <summary>Reads the output until the console ends, then reports the exit. The output is read on this thread only.</summary>
    private void ReadLoop()
    {
        var buffer = new byte[ReadBufferSize];
        try
        {
            while (KernelPseudoConsole.ReadFile(_outputRead, buffer, buffer.Length, out var count, IntPtr.Zero) && count > 0)
            {
                Volatile.Write(ref _lastOutputTicks, Environment.TickCount64);
                var chunk = new byte[count];
                Array.Copy(buffer, chunk, count);
                _onOutput(chunk);
            }
        }
        finally
        {
            KernelPseudoConsole.CloseHandle(_outputRead);
            try
            {
                _onExit();
            }
            catch (Exception)
            {
                // The exit callback belongs to the owner; its failure must not leave the handles open.
            }
        }
    }

    /// <summary>Waits for the program, records its code and asks the writer to end the console, which ends the output.</summary>
    private void WaitLoop()
    {
        KernelPseudoConsole.WaitForSingleObject(_process, KernelPseudoConsole.Infinite);
        _exitCode = KernelPseudoConsole.GetExitCodeProcess(_process, out var code) ? (int)code : -1;
        _running = false;
        AwaitQuietOutput();
        lock (_processLock)
        {
            _processClosed = true;
            KernelPseudoConsole.CloseHandle(_process);
        }
        _commands.Writer.TryWrite(new Command(null, 0, 0, CloseConsole: true));
    }

    /// <summary>Returns once the output has been quiet for <see cref="DrainQuietMilliseconds"/>, or after <see cref="DrainMaxMilliseconds"/>.</summary>
    private void AwaitQuietOutput()
    {
        var started = Environment.TickCount64;
        while (true)
        {
            var now = Environment.TickCount64;
            if (now - started >= DrainMaxMilliseconds) return;
            if (now - Volatile.Read(ref _lastOutputTicks) >= DrainQuietMilliseconds) return;
            Thread.Sleep(20);
        }
    }

    /// <summary>Terminates the program if it is still there. The handle is closed only under the same lock, so it is never used after it closes.</summary>
    private void TerminateIfRunning()
    {
        lock (_processLock)
        {
            if (!_processClosed && _running) KernelPseudoConsole.TerminateProcess(_process, 1);
        }
    }

    private IntPtr StartProcess(PseudoTerminalStartInfo info, IntPtr pseudoConsole)
    {
        var attributeSize = IntPtr.Zero;
        KernelPseudoConsole.InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref attributeSize);
        var attributes = Marshal.AllocHGlobal(attributeSize);
        var environment = IntPtr.Zero;
        try
        {
            if (!KernelPseudoConsole.InitializeProcThreadAttributeList(attributes, 1, 0, ref attributeSize)) throw CreateFailure("InitializeProcThreadAttributeList");
            if (!KernelPseudoConsole.UpdateProcThreadAttribute(attributes, 0, KernelPseudoConsole.ProcThreadAttributePseudoConsole, pseudoConsole, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
            {
                throw CreateFailure("UpdateProcThreadAttribute");
            }

            var startup = new KernelPseudoConsole.StartupInfoEx
            {
                cb = Marshal.SizeOf<KernelPseudoConsole.StartupInfoEx>(),
                lpAttributeList = attributes,
            };

            var commandLine = new StringBuilder(CommandLine(info.FileName, info.Arguments));
            uint flags = KernelPseudoConsole.ExtendedStartupInfoPresent;
            string? block = EnvironmentBlock(info.Environment);
            if (block is not null)
            {
                environment = Marshal.StringToHGlobalUni(block);
                flags |= KernelPseudoConsole.CreateUnicodeEnvironment;
            }

            if (!KernelPseudoConsole.CreateProcessW(null, commandLine, IntPtr.Zero, IntPtr.Zero, false, flags, environment,
                    string.IsNullOrEmpty(info.WorkingDirectory) ? null : info.WorkingDirectory, ref startup, out var process))
            {
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), $"Could not start {info.FileName}.");
            }

            KernelPseudoConsole.CloseHandle(process.hThread);
            ProcessId = process.dwProcessId;
            return process.hProcess;
        }
        finally
        {
            KernelPseudoConsole.DeleteProcThreadAttributeList(attributes);
            Marshal.FreeHGlobal(attributes);
            if (environment != IntPtr.Zero) Marshal.FreeHGlobal(environment);
        }
    }

    /// <summary>The command line with each argument quoted when it needs it.</summary>
    internal static string CommandLine(string fileName, IReadOnlyList<string> arguments)
    {
        var builder = new StringBuilder(Quote(fileName));
        foreach (var argument in arguments)
        {
            builder.Append(' ').Append(Quote(argument));
        }
        return builder.ToString();
    }

    /// <summary>
    /// Quotes an argument the way the C runtime reads it back: a run of backslashes is doubled when it comes before a quote or the
    /// closing quote, so a path ending in a backslash ("C:\my dir\") keeps its closing quote.
    /// </summary>
    private static string Quote(string argument)
    {
        if (argument.Length > 0 && argument.IndexOfAny([' ', '\t', '"']) < 0)
        {
            return argument;
        }

        var quoted = new StringBuilder("\"");
        var backslashes = 0;
        foreach (var character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }

            if (character == '"')
            {
                quoted.Append('\\', backslashes * 2 + 1).Append('"');
            }
            else
            {
                quoted.Append('\\', backslashes).Append(character);
            }
            backslashes = 0;
        }

        return quoted.Append('\\', backslashes * 2).Append('"').ToString();
    }

    /// <summary>The inherited environment with the changes applied, as the sorted block Windows expects; null when nothing changes.</summary>
    private static string? EnvironmentBlock(IReadOnlyDictionary<string, string?>? changes)
    {
        if (changes is null || changes.Count == 0) return null;

        var variables = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            variables[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
        }

        foreach (var (name, value) in changes)
        {
            if (value is null) variables.Remove(name);
            else variables[name] = value;
        }

        var block = new StringBuilder();
        foreach (var (name, value) in variables)
        {
            block.Append(name).Append('=').Append(value).Append('\0');
        }
        return block.Append('\0').ToString();
    }

    private static InvalidOperationException CreateFailure(string step) =>
        new($"The pseudo-console could not be created ({step}): {new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message}");
}
