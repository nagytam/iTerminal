using iConsole.Data;
using iConsole.Inputs;
using iConsole.Inputs.Windows.Data;
using iConsole.Jobs;
using iConsole.Services;
using System.Collections.Concurrent;
using System.ComponentModel;

namespace iConsole.Inputs.Windows.Jobs;

public partial class MouseEventPublisherJob : Job, ITerminalInputSource, IConsoleHandoverParticipant
{
    private readonly ConsoleHandle _consoleHandle;
    private readonly KeyRepeatTracker _keyRepeats = new();
    private readonly ConsoleOwnership? _consoleOwnership;

    /// <summary>The input mode the console had before this job changed it — what a child process gets while it has the console.</summary>
    private readonly int _originalMode;

    /// <summary>The mode this job reads in: mouse input on, quick edit off.</summary>
    private readonly int _applicationMode;
    public ConcurrentQueue<MouseEvent> MouseQueue { get; } = new();
    public ConcurrentQueue<KeyEvent> KeyQueue { get; } = new();
    public SemaphoreSlim InputAvailableSignal { get; } = new(0);
    public override JobPriority Priority => JobPriority.Input;

    public MouseEventPublisherJob(ConsoleOwnership? consoleOwnership = null)
    {
        _consoleHandle = NativeMethods.GetStdHandle(NativeMethods.STD_INPUT_HANDLE);

        int mode = 0;
        if (!(NativeMethods.GetConsoleMode(_consoleHandle, ref mode))) 
        { 
            throw new Win32Exception(); 
        }

        _originalMode = mode;

        mode |= NativeMethods.ENABLE_MOUSE_INPUT;
        mode &= ~NativeMethods.ENABLE_QUICK_EDIT_MODE;
        mode |= NativeMethods.ENABLE_EXTENDED_FLAGS;
        mode &= ~NativeMethods.ENABLE_PROCESSED_INPUT;

        if (!(NativeMethods.SetConsoleMode(_consoleHandle, mode))) 
        { 
            throw new Win32Exception(); 
        }

        _applicationMode = mode;
        _consoleOwnership = consoleOwnership;
        _consoleOwnership?.AddParticipant(this);
    }

    /// <summary>Line input, echo and quick edit as the console had them: a shell reads keys its own way.</summary>
    public void OnConsoleReleased()
    {
        NativeMethods.SetConsoleMode(_consoleHandle, _originalMode);
    }

    /// <summary>
    /// The app's mode again — the child may have left virtual-terminal input or raw mode on — and
    /// nothing typed into the child is left over for the panels: the Enter that ended "exit" is
    /// still releasing as the console comes back.
    /// </summary>
    public void OnConsoleReacquired()
    {
        NativeMethods.SetConsoleMode(_consoleHandle, _applicationMode);
        NativeMethods.FlushConsoleInputBuffer(_consoleHandle);
    }

    // ReadConsoleInput blocks until an input record actually arrives and does not observe a
    // CancellationToken, so pressing F10 (Quit) could leave this thread parked in that call
    // until another key/mouse event happened to wake it up, stalling app shutdown. Waiting on
    // the console handle first with a short timeout lets the loop re-check cancellationToken
    // frequently while still only calling the (now effectively non-blocking) read once input
    // is actually pending.
    private const uint PollIntervalMs = 50;

    protected override Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            // Lent to a child process: its keys are not this job's to read.
            if (_consoleOwnership is not null && !_consoleOwnership.TryBeginUse())
            {
                Thread.Sleep(10);
                continue;
            }

            try
            {
                ReadOnePass();
            }
            finally
            {
                _consoleOwnership?.EndUse();
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>One wait of at most <see cref="PollIntervalMs"/> for input, and the record that arrived, if any.</summary>
    private void ReadOnePass()
    {
        if (OperatingSystem.IsWindows())
        {
            var waitResult = NativeMethods.WaitForSingleObject(_consoleHandle, PollIntervalMs);
            if (waitResult != NativeMethods.WAIT_OBJECT_0)
            {
                return;
            }

            var record = new INPUT_RECORD();
            uint recordLen = 0;
            if (!(NativeMethods.ReadConsoleInput(_consoleHandle, ref record, 1, ref recordLen)))
            {
                throw new Win32Exception();
            }
            switch (record.EventType)
            {
                case NativeMethods.MOUSE_EVENT:
                    {
                        var mouseEvent = MapMouseEvent(record.MouseEvent);

                        MouseQueue.Enqueue(mouseEvent);
                        InputAvailableSignal.Release();
                        break;
                    }
                case NativeMethods.FOCUS_EVENT:
                    {
                        // Releases that happen while another window has the focus never arrive: forget which keys were down.
                        if (record.SetFocus == 0)
                        {
                            _keyRepeats.Reset();
                        }

                        iConsole.Services.TerminalFocus.Current.Report(record.SetFocus != 0);
                        break;
                    }
                case NativeMethods.KEY_EVENT:
                    {
                        foreach (var keyEvent in MapKeyRecord(record.KeyEvent, _keyRepeats))
                        {
                            KeyQueue.Enqueue(keyEvent);
                            InputAvailableSignal.Release();
                        }

                        break;
                    }
            }
        }
        else
        {
            Thread.Sleep((int)PollIntervalMs);
        }
    }

    /// <summary>
    /// The key events one console key record stands for. A record that carries a repeat count (a key held while the program was
    /// busy) stands for that many presses, and a key-down of a key that is already down is marked as a repeat. A key-up of a key
    /// with a character produces nothing, as before; it only tells <paramref name="tracker"/> the key was let go.
    /// </summary>
    internal static IEnumerable<KeyEvent> MapKeyRecord(KEY_EVENT_RECORD record, KeyRepeatTracker tracker)
    {
        int virtualKey = record.wVirtualKeyCode;
        bool isRepeat = tracker.Register(virtualKey, record.bKeyDown);
        bool shift = IsShiftKeyPressed(record.dwControlKeyState);
        bool alt = IsAltKeyPressed(record.dwControlKeyState);
        bool control = IsCtrlKeyPressed(record.dwControlKeyState);
        var mappedKey = MapConsoleKey(record.wVirtualKeyCode);
        if (record.UnicodeChar == '\0')
        {
            if (!record.bKeyDown)
            {
                yield return new KeyEvent('\0', mappedKey, shift, alt, control, KeyPressType.Up);
                yield break;
            }

            // A key with neither a character nor a key of its own (a modifier on its own, Caps Lock, the Windows key) is not input.
            if (mappedKey == ConsoleKey.None)
            {
                yield break;
            }

            // Alt+letter can arrive without its character; the letter still names the chord and the search.
            var keyChar = CharacterOf(mappedKey, shift);
            for (int i = 0; i < KeyRepeatTracker.CountFor(record.wRepeatCount); i++)
            {
                yield return new KeyEvent(keyChar, mappedKey, shift, alt, control, KeyPressType.Down) { IsRepeat = isRepeat || i > 0 };
            }

            yield break;
        }

        if (!record.bKeyDown)
        {
            yield break;
        }

        for (int i = 0; i < KeyRepeatTracker.CountFor(record.wRepeatCount); i++)
        {
            yield return new KeyEvent(record.UnicodeChar, mappedKey, shift, alt, control) { IsRepeat = isRepeat || i > 0 };
        }
    }

    /// <summary>
    /// The character a letter or digit key types, for a record that carried none. Any other key has no character, and reports
    /// NUL as <c>Console.ReadKey</c> does: a panel's type-to-search and the terminal would otherwise take an arrow for a space.
    /// </summary>
    private static char CharacterOf(ConsoleKey key, bool shift) => key switch
    {
        >= ConsoleKey.A and <= ConsoleKey.Z => (char)((shift ? 'A' : 'a') + (key - ConsoleKey.A)),
        >= ConsoleKey.D0 and <= ConsoleKey.D9 => (char)('0' + (key - ConsoleKey.D0)),
        _ => '\0',
    };

    internal static MouseEvent MapMouseEvent(MOUSE_EVENT_RECORD record)
    {
        var eventFlags = record.dwEventFlags;
        var buttonState = record.dwButtonState;
        var isMotion = (eventFlags & MOUSE_EVENT_RECORD.MouseMoved) == MOUSE_EVENT_RECORD.MouseMoved;
        var isWheel = (eventFlags & MOUSE_EVENT_RECORD.MouseWheeled) == MOUSE_EVENT_RECORD.MouseWheeled;
        var isHorizontalWheel = (eventFlags & MOUSE_EVENT_RECORD.MouseHorizontalWheeled) == MOUSE_EVENT_RECORD.MouseHorizontalWheeled;
        var isButtonTransition = eventFlags == 0 || (eventFlags & MOUSE_EVENT_RECORD.DoubleClick) == MOUSE_EVENT_RECORD.DoubleClick;

        return new MouseEvent
        {
            Position = new Position(record.dwMousePosition.X, record.dwMousePosition.Y),
            LeftClicked = isButtonTransition
                && !isMotion
                && !isWheel
                && (buttonState & MOUSE_EVENT_RECORD.FROM_LEFT_1ST_BUTTON_PRESSED) == MOUSE_EVENT_RECORD.FROM_LEFT_1ST_BUTTON_PRESSED,
            RightClicked = isButtonTransition
                && !isMotion
                && !isWheel
                && (buttonState & MOUSE_EVENT_RECORD.RIGHTMOST_BUTTON_PRESSED) == MOUSE_EVENT_RECORD.RIGHTMOST_BUTTON_PRESSED,
            IsRelease = isButtonTransition && buttonState == 0,
            IsDrag = isMotion
                && !isWheel
                && (buttonState & MOUSE_EVENT_RECORD.FROM_LEFT_1ST_BUTTON_PRESSED) == MOUSE_EVENT_RECORD.FROM_LEFT_1ST_BUTTON_PRESSED,
            WheelDelta = isWheel && !isHorizontalWheel ? GetWheelDelta(buttonState) : 0,
            IsHover = isMotion
                && !isWheel
                && buttonState == 0,
        };
    }

    private static int GetWheelDelta(int buttonState)
    {
        var delta = unchecked((short)((buttonState >> 16) & 0xffff));
        if (delta == 0)
        {
            return 0;
        }

        return Math.Sign(delta);
    }

    private static bool IsShiftKeyPressed(int dwControlKeyState)
    {
        return (dwControlKeyState & KEY_EVENT_RECORD.SHIFT_PRESSED) == KEY_EVENT_RECORD.SHIFT_PRESSED;
    }

    private static bool IsAltKeyPressed(int dwControlKeyState)
    {
        return ((dwControlKeyState & KEY_EVENT_RECORD.LEFT_ALT_PRESSED) == KEY_EVENT_RECORD.LEFT_ALT_PRESSED) ||
               ((dwControlKeyState & KEY_EVENT_RECORD.RIGHT_ALT_PRESSED) == KEY_EVENT_RECORD.RIGHT_ALT_PRESSED);
    }

    private static bool IsCtrlKeyPressed(int dwControlKeyState)
    {
        return ((dwControlKeyState & KEY_EVENT_RECORD.LEFT_CTRL_PRESSED) == KEY_EVENT_RECORD.LEFT_CTRL_PRESSED) ||
               ((dwControlKeyState & KEY_EVENT_RECORD.RIGHT_CTRL_PRESSED) == KEY_EVENT_RECORD.RIGHT_CTRL_PRESSED);
    }

    /// <summary>
    /// The console key of a virtual-key code. <see cref="ConsoleKey"/> takes the Windows virtual-key codes as its values
    /// (A is 0x41, F1 is 0x70, Delete 0x2E), which is how <c>Console.ReadKey</c> names keys, so every key the enum names maps
    /// to itself. The modifier keys and the Windows keys name no key: they only ever change another key's modifiers, or open
    /// the shell's menus, and no panel or menu binds them.
    /// </summary>
    private static ConsoleKey MapConsoleKey(ushort virtualKeyCode)
    {
        if (virtualKeyCode is 0x10 or 0x11 or 0x12 or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5 or 0x5B or 0x5C)
        {
            return ConsoleKey.None;
        }

        return Enum.IsDefined(typeof(ConsoleKey), (int)virtualKeyCode)
            ? (ConsoleKey)virtualKeyCode
            : ConsoleKey.None;
    }
}
