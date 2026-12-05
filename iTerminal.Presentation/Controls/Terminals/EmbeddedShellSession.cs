using System.Text;
using iConsole.Buffers;
using iConsole.Data;
using iConsole.Emulation;
using iConsole.Localization;
using iConsole.Pty;
using iTerminal.Application.Services.Shell;

namespace iTerminal.Presentation.Controls.Terminals;

/// <summary>
/// One shell in the embedded pane: its pseudo-terminal, the emulator that reads what the program prints, the scroll position
/// and how the program ended. The pane holds several and shows the active one; a session that has not ended keeps running while
/// another is shown.
/// </summary>
/// <remarks>
/// Output arrives on the reader thread. It is decoded and fed to the emulator under <see cref="_screenLock"/>, and the pane is
/// told through <c>changed</c>, which only sets a flag. Nothing here touches the control tree.
/// </remarks>
internal sealed class EmbeddedShellSession(IPseudoTerminalService service, ShellLaunch launch, string title, Action changed) : IDisposable
{
    private const int DefaultColumns = 80;
    private const int DefaultRows = 24;

    private readonly object _screenLock = new();
    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();

    private TerminalEmulator _emulator = new(DefaultColumns, DefaultRows);
    private volatile IPseudoTerminal? _terminal;
    private volatile int _generation;
    private volatile bool _exited;
    private bool _disposed;
    private int _scrollOffset;
    private string? _message;

    /// <summary>The program and place this session starts; a session that ended is started again with the same ones.</summary>
    public ShellLaunch Launch { get; } = launch ?? throw new ArgumentNullException(nameof(launch));

    /// <summary>The name in the tab and the switcher; the pane makes it unique among its sessions.</summary>
    public string Title { get; set; } = title ?? throw new ArgumentNullException(nameof(title));

    /// <summary>True while the program runs on its pseudo-terminal.</summary>
    public bool IsRunning => _terminal is { IsRunning: true };

    /// <summary>True once the program has ended or could not start; Enter starts it again.</summary>
    public bool HasEnded => _exited;

    /// <summary>Starts the program at the given size. A platform without a pseudo-terminal, or a failed start, is kept as the status line.</summary>
    public void Start(int columns, int rows)
    {
        if (_disposed || IsRunning) return;

        if (!service.IsSupported)
        {
            _message = UiText.Get("EmbeddedTerminal.NotAvailable", "An embedded terminal is not available on this platform yet.");
            return;
        }

        var generation = unchecked(_generation + 1);
        lock (_screenLock)
        {
            _emulator = new TerminalEmulator(columns, rows);
            _decoder.Reset();
            _generation = generation;
        }

        _exited = false;
        _scrollOffset = 0;
        _message = null;
        try
        {
            _terminal = service.Start(
                new PseudoTerminalStartInfo(Launch.FileName, Launch.Arguments, Launch.WorkingDirectory, columns, rows),
                bytes => OnOutput(generation, bytes),
                () => OnExit(generation));
            // The program may ask a question (cursor position, device attributes) before the terminal was assigned above.
            lock (_screenLock) FlushReplies();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _terminal = null;
            _exited = true;
            _message = string.Format(UiText.Get("EmbeddedTerminal.CouldNotStart", "The shell could not be started: {0}"), exception.Message);
        }
    }

    /// <summary>Runs on the reader thread: decodes the bytes (a character may span two reads) and feeds the emulator.</summary>
    private void OnOutput(int generation, byte[] bytes)
    {
        lock (_screenLock)
        {
            if (generation != _generation) return;
            var characters = new char[_decoder.GetCharCount(bytes, 0, bytes.Length, flush: false)];
            var count = _decoder.GetChars(bytes, 0, bytes.Length, characters, 0, flush: false);
            _emulator.Feed(new string(characters, 0, count));
            FlushReplies();
        }
        changed();
    }

    /// <summary>
    /// Writes the answers the program is waiting for (cursor position, device attributes). Called under <see cref="_screenLock"/>.
    /// The write only queues the bytes. With no terminal yet, the answers stay in the emulator until <see cref="Start"/> returns.
    /// </summary>
    private void FlushReplies()
    {
        var terminal = _terminal;
        if (terminal is null) return;
        var answers = _emulator.TakeResponses();
        if (answers.Length > 0) terminal.Write(Encoding.UTF8.GetBytes(answers));
    }

    private void OnExit(int generation)
    {
        if (generation != _generation) return;
        _exited = true;
        changed();
    }

    /// <summary>Resizes the emulator when the size changed, and always tells the program: a layout change may have moved the cells.</summary>
    public void Resize(int columns, int rows)
    {
        lock (_screenLock)
        {
            if (columns != _emulator.Columns || rows != _emulator.Rows)
            {
                _emulator.Resize(columns, rows);
            }
        }
        _terminal?.Resize(columns, rows);
    }

    /// <summary>The bytes a key sends to the program, or null when the program has no use for it.</summary>
    public byte[]? EncodeKey(KeyEvent keyEvent)
    {
        lock (_screenLock) return TerminalKeyEncoder.Encode(keyEvent, _emulator.ApplicationCursorKeys);
    }

    /// <summary>Sends bytes to the program and returns to the live screen. Only called while <see cref="IsRunning"/>.</summary>
    public void Send(byte[] bytes)
    {
        _scrollOffset = 0;
        _terminal?.Write(bytes);
    }

    /// <summary>Moves the view up (positive) or down (negative) through the scrollback, within what is there.</summary>
    public void ScrollBy(int lines)
    {
        int history;
        lock (_screenLock) history = _emulator.Scrollback.Count;
        _scrollOffset = Math.Clamp(_scrollOffset + lines, 0, history);
    }

    /// <summary>
    /// The visible rows, copied under the lock: the scrollback above the live screen, shown as the scroll offset says. The
    /// cursor is reported as a row and column of the returned list, and is hidden while the view is scrolled back.
    /// </summary>
    public List<EmulatorCell[]> Snapshot(int rows, bool showCursor, out (int Row, int Column, bool Visible) cursor)
    {
        lock (_screenLock)
        {
            var history = _emulator.Scrollback;
            var screen = _emulator.Screen;
            var total = history.Count + screen.Count;
            var first = Math.Max(0, total - rows - _scrollOffset);

            var lines = new List<EmulatorCell[]>(rows);
            for (var index = first; index < first + rows && index < total; index++)
            {
                var cells = index < history.Count ? history[index].Cells : screen[index - history.Count];
                lines.Add((EmulatorCell[])cells.Clone());
            }

            var visible = showCursor && _scrollOffset == 0 && _emulator.IsCursorVisible;
            cursor = (_emulator.CursorRow + history.Count - first, _emulator.CursorColumn, visible);
            return lines;
        }
    }

    /// <summary>What the last row says when the program is not running; null while it runs.</summary>
    public string? StatusLine()
    {
        if (_message is not null) return _message;
        if (!_exited) return null;
        var code = _terminal?.ExitCode;
        return code is { } value
            ? string.Format(UiText.Get("EmbeddedTerminal.Exited", "[The shell exited with code {0}. Press Enter to start a new one.]"), value)
            : UiText.Get("EmbeddedTerminal.Ended", "[The shell has ended. Press Enter to start a new one.]");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _generation = unchecked(_generation + 1);
        _terminal?.Dispose();
        _terminal = null;
    }
}
