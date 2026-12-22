using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using iConsole.Data;
using iConsole.Graphics;
using iConsole.Inputs;
using iConsole.Inputs.Posix.Interop;
using iConsole.Jobs;
using iConsole.Services;

namespace iConsole.Inputs.Posix.Jobs;

/// <summary>
/// Linux and macOS: raw stdin + SGR mouse (shared <see cref="TerminalInputUtf8Decoder"/> / <see cref="TerminalMouseAnsi"/>).
/// Same <see cref="ITerminalInputSource"/> shape as Windows <c>MouseEventPublisherJob</c> for a single consumer.
/// </summary>
public sealed class PosixTerminalInputPublisherJob : Job, ITerminalInputSource, IConsoleHandoverParticipant
{
    private readonly ConsoleOwnership? _consoleOwnership;

    /// <summary>Whether a lend took raw mode and mouse reporting down, so taking the terminal back puts them up again.</summary>
    private bool _releasedRawMode;

    public PosixTerminalInputPublisherJob(ConsoleOwnership? consoleOwnership = null)
    {
        _consoleOwnership = consoleOwnership;
        _consoleOwnership?.AddParticipant(this);
    }

    public ConcurrentQueue<MouseEvent> MouseQueue { get; } = new();
    public ConcurrentQueue<KeyEvent> KeyQueue { get; } = new();
    public SemaphoreSlim InputAvailableSignal { get; } = new(0);
    public override JobPriority Priority => JobPriority.Input;

    private readonly TerminalInputUtf8Decoder _decoder = new();

    /// <summary>Whether focus reports were asked for, so they are switched off before the shell gets the terminal back.</summary>
    private bool _focusReporting;

    private void EnableFocusReporting()
    {
        if (_focusReporting || !TerminalFocusReporting.IsEnabledByEnvironment)
        {
            return;
        }

        Console.Out.Write(TerminalFocusReporting.Enable);
        _focusReporting = true;
    }

    /// <summary>Asks the terminal how large a cell is in pixels, so a Sixel picture can be sized to the cells it covers. The answer is read with the keys.</summary>
    private static void QueryCellSize()
    {
        if (TerminalGraphics.Current.IsSixelSupported && !TerminalGraphics.Current.IsCellSizeKnown)
        {
            Console.Out.Write("\u001b[16t");
        }
    }

    private void DisableFocusReporting()
    {
        if (!_focusReporting)
        {
            return;
        }

        try
        {
            Console.Out.Write(TerminalFocusReporting.Disable);
            Console.Out.Flush();
        }
        catch
        {
            // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
        }

        _focusReporting = false;
    }
    private byte[] _original = new byte[PosixStdin.TermiosSize];
    private bool _termiosCaptured;
    private bool _mouseEnabled;

    /// <summary>Whether the Kitty keyboard flags are pushed on the terminal, so they must be popped before the shell gets it back.</summary>
    private bool _kittyPushed;

    private void PushKittyKeyboard()
    {
        if (_kittyPushed || !KittyKeyboardProtocol.IsEnabledByEnvironment)
        {
            return;
        }

        Console.Out.Write(KittyKeyboardProtocol.Push);
        Console.Out.Flush();
        _kittyPushed = true;
    }

    private void PopKittyKeyboard()
    {
        if (!_kittyPushed)
        {
            return;
        }

        try
        {
            Console.Out.Write(KittyKeyboardProtocol.Pop);
            Console.Out.Flush();
        }
        catch
        {
            // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
        }

        _kittyPushed = false;
    }

    protected override Task RunAsync(CancellationToken cancellationToken)
    {
        if (!PosixStdin.IsSupported)
        {
            return Task.CompletedTask;
        }

        try
        {
            if (!TryEnterRawMode())
            {
                return Task.CompletedTask;
            }

            Console.Out.Write(TerminalMouseAnsi.EnablePreferredMouseReporting);
            EnableFocusReporting();
            _decoder.FocusReported += (_, hasFocus) => TerminalFocus.Current.Report(hasFocus);
            _decoder.CellSizeReported += (_, size) => TerminalGraphics.Current.SetCellSize(size.Width, size.Height);
            QueryCellSize();
            if (KittyKeyboardProtocol.IsEnabledByEnvironment)
            {
                Console.Out.Write(KittyKeyboardProtocol.Query);
            }

            Console.Out.Flush();
            _mouseEnabled = true;

            if (!TrySetNonBlockingStdin(true))
            {
                return Task.CompletedTask;
            }

            var buffer = new byte[4096];
            while (!cancellationToken.IsCancellationRequested)
            {
                // Lent to a child process: stdin is the child's to read.
                if (_consoleOwnership is not null && !_consoleOwnership.TryBeginUse())
                {
                    Thread.Sleep(10);
                    continue;
                }

                bool keepReading;
                try
                {
                    keepReading = ReadOnePass(buffer);
                }
                finally
                {
                    _consoleOwnership?.EndUse();
                }

                if (!keepReading)
                {
                    break;
                }
            }
        }
        finally
        {
            PopKittyKeyboard();
            DisableFocusReporting();
            if (_mouseEnabled)
            {
                try
                {
                    Console.Out.Write(TerminalMouseAnsi.DisablePreferredMouseReporting);
                    Console.Out.Flush();
                }
                catch
                {
                    // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
                }

                _mouseEnabled = false;
            }

            _ = TrySetNonBlockingStdin(false);
            _ = TryRestoreTermios();
        }

        return Task.CompletedTask;
    }

    /// <summary>One non-blocking read of stdin, decoded into the queues; false when stdin has failed for good.</summary>
    private bool ReadOnePass(byte[] buffer)
    {
        int n;
        #pragma warning disable S6640 // Required for the Linux terminal-input interop (termios) (unsafe block for termios).
        unsafe
        #pragma warning restore S6640
        {
            fixed (byte* p = buffer)
            {
                n = PosixStdin.read(PosixStdin.StdinFd, p, (nuint)buffer.Length);
            }
        }

        if (n < 0)
        {
            if (Marshal.GetLastPInvokeError() == PosixStdin.Eagain)
            {
                _decoder.DrainStandaloneEscape(k => { KeyQueue.Enqueue(k); InputAvailableSignal.Release(); });
                Thread.Sleep(1);
                return true;
            }

            return false;
        }

        if (n == 0)
        {
            _decoder.DrainStandaloneEscape(k => { KeyQueue.Enqueue(k); InputAvailableSignal.Release(); });
            Thread.Sleep(1);
            return true;
        }

        _decoder.Append(buffer.AsSpan(0, n));
        _decoder.Drain(
            k =>
            {
                KeyQueue.Enqueue(k);
                InputAvailableSignal.Release();
            },
            m =>
            {
                MouseQueue.Enqueue(m);
                InputAvailableSignal.Release();
            });

        // The terminal answered the query: only now is it safe to ask for the new key format.
        if (_decoder.KittyKeyboardSupported)
        {
            PushKittyKeyboard();
        }

        return true;
    }

    /// <summary>
    /// Cooked mode with echo and signals, blocking stdin and no mouse reports: the terminal as the
    /// shell that launched the app left it, which is what the child expects to inherit.
    /// </summary>
    public void OnConsoleReleased()
    {
        if (!_termiosCaptured)
        {
            return;
        }

        PopKittyKeyboard();
        DisableFocusReporting();
        if (_mouseEnabled)
        {
            Console.Out.Write(TerminalMouseAnsi.DisablePreferredMouseReporting);
            Console.Out.Flush();
            _mouseEnabled = false;
        }

        _ = TrySetNonBlockingStdin(false);
        _ = TryRestoreTermios();
        _releasedRawMode = true;
    }

    /// <summary>Raw mode again — <c>TCSAFLUSH</c> also drops anything typed into the child and not read — then mouse reports and non-blocking reads.</summary>
    public void OnConsoleReacquired()
    {
        if (!_releasedRawMode)
        {
            return;
        }

        _releasedRawMode = false;
        if (TryEnterRawMode())
        {
            Console.Out.Write(TerminalMouseAnsi.EnablePreferredMouseReporting);
            EnableFocusReporting();
            QueryCellSize();
            Console.Out.Flush();
            _mouseEnabled = true;
            if (_decoder.KittyKeyboardSupported)
            {
                PushKittyKeyboard();
            }

            _ = TrySetNonBlockingStdin(true);
        }
    }

    private bool TryEnterRawMode()
    {
        _original = new byte[PosixStdin.TermiosSize];
        if (PosixStdin.TcGetAttr(PosixStdin.StdinFd, _original) != 0)
        {
            return false;
        }

        _termiosCaptured = true;
        // VMIN and VTIME are zero, so a read returns at once: the loop polls, and macOS needs no O_NONBLOCK for that.
        var raw = PosixStdin.RawFrom(_original, PosixStdin.Layout);
        // TCSAFLUSH: anything typed into the child and not read is dropped with the change.
        return PosixStdin.TcSetAttr(PosixStdin.StdinFd, PosixStdin.TcsaFlush, raw) == 0;
    }

    private bool TryRestoreTermios()
    {
        if (!_termiosCaptured)
        {
            return true;
        }

        _termiosCaptured = false;
        return PosixStdin.TcSetAttr(PosixStdin.StdinFd, PosixStdin.TcsaNow, _original) == 0;
    }

    private static bool TrySetNonBlockingStdin(bool enable)
    {
        // macOS: the raw mode of TryEnterRawMode already makes reads return at once. fcntl is variadic, and a P/Invoke cannot call
        // a variadic function on Apple silicon, so it is not called there.
        if (OperatingSystem.IsMacOS())
        {
            return true;
        }

        var flags = PosixStdin.fcntl(PosixStdin.StdinFd, PosixStdin.FGetFl, 0);
        if (flags < 0)
        {
            return false;
        }

        var next = enable ? flags | PosixStdin.ONonBlock : flags & ~PosixStdin.ONonBlock;
        return PosixStdin.fcntl(PosixStdin.StdinFd, PosixStdin.FSetFl, next) >= 0;
    }
}
