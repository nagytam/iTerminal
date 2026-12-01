using System.Text;
using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Emulation;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Pty;
using iTerminal.Core.Commands;
using iTerminal.Core.Services.Shell;

namespace iTerminal.Core.Controls.Terminals;

/// <summary>
/// A shell in a pane under the file panels, on a pseudo-terminal. The program's output is fed into a
/// <see cref="TerminalEmulator"/> on the reader thread; the pane draws the emulator's screen from <see cref="OnIdle"/>, never from
/// the reader thread. Keys go to the program through <see cref="TerminalKeyEncoder"/>, and each write is queued, so a key handler
/// never waits on the program.
/// </summary>
/// <remarks>
/// The shell keeps running while the pane is hidden. Shift+PageUp and Shift+PageDown scroll the scrollback; any key sent to the program
/// returns to the live screen. The toggle key (<see cref="ToggleEmbeddedTerminalCommand"/>) is the one key the pane does not take.
/// </remarks>
public sealed class EmbeddedTerminalPane : Window, IDisposable
{
    private const int DefaultColumns = 80;
    private const int DefaultRows = 24;

    private readonly IPseudoTerminalService _service;
    private readonly InteractiveShellCommand _shell;
    private readonly object _screenLock = new();
    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();

    private TerminalEmulator _emulator = new(DefaultColumns, DefaultRows);
    private volatile IPseudoTerminal? _terminal;
    private volatile int _sessionId;
    private volatile bool _dirty;
    private volatile bool _exited;
    private bool _exitShown;
    private bool _disposed;
    private int _scrollOffset;
    private string? _message;

    public EmbeddedTerminalPane(IPseudoTerminalService service, InteractiveShellCommand shell, IThemeService themeService)
        : base(themeService)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        CanFocus = true;
    }

    /// <summary>True while a shell is running on the pseudo-terminal.</summary>
    public bool IsSessionRunning => _terminal is { IsRunning: true };

    protected override bool HighlightFocusedBorder => true;

    /// <summary>Starts a shell when none is running. Called when the pane is shown, and by Enter after the shell has exited.</summary>
    public void EnsureStarted()
    {
        if (_disposed || IsSessionRunning) return;

        if (!_service.IsSupported)
        {
            _message = UiText.Get("EmbeddedTerminal.NotAvailable", "An embedded terminal is not available on this platform yet.");
            StateHasChanged();
            return;
        }

        var (columns, rows) = InnerSize();
        var launch = _shell.ChooseLaunch();
        var session = unchecked(_sessionId + 1);
        lock (_screenLock)
        {
            _emulator = new TerminalEmulator(columns, rows);
            _decoder.Reset();
            _sessionId = session;
        }

        _exited = false;
        _exitShown = false;
        _scrollOffset = 0;
        _message = null;
        try
        {
            _terminal = _service.Start(
                new PseudoTerminalStartInfo(launch.FileName, launch.Arguments, launch.WorkingDirectory, columns, rows),
                bytes => OnOutput(session, bytes),
                () => OnExit(session));
            // The shell may ask a question (cursor position, device attributes) before the terminal was assigned above.
            lock (_screenLock) FlushReplies();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _terminal = null;
            _exited = true;
            _message = string.Format(UiText.Get("EmbeddedTerminal.CouldNotStart", "The shell could not be started: {0}"), exception.Message);
        }

        StateHasChanged();
    }

    /// <summary>Runs on the reader thread: decodes the bytes (a character may span two reads) and feeds the emulator.</summary>
    private void OnOutput(int session, byte[] bytes)
    {
        lock (_screenLock)
        {
            if (session != _sessionId) return;
            var characters = new char[_decoder.GetCharCount(bytes, 0, bytes.Length, flush: false)];
            var count = _decoder.GetChars(bytes, 0, bytes.Length, characters, 0, flush: false);
            _emulator.Feed(new string(characters, 0, count));
            FlushReplies();
        }
        _dirty = true;
    }

    /// <summary>
    /// Writes the answers the program is waiting for (cursor position, device attributes). Called under <see cref="_screenLock"/>.
    /// The write only queues the bytes. With no terminal yet, the answers stay in the emulator until <see cref="EnsureStarted"/>.
    /// </summary>
    private void FlushReplies()
    {
        var terminal = _terminal;
        if (terminal is null) return;
        var answers = _emulator.TakeResponses();
        if (answers.Length > 0) terminal.Write(Encoding.UTF8.GetBytes(answers));
    }

    private void OnExit(int session)
    {
        if (session != _sessionId) return;
        _exited = true;
        _dirty = true;
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var (columns, rows) = InnerSize();
        lock (_screenLock)
        {
            if (columns != _emulator.Columns || rows != _emulator.Rows)
            {
                _emulator.Resize(columns, rows);
            }
        }
        _terminal?.Resize(columns, rows);
    }

    /// <summary>The cells inside the frame; a pane too small for one keeps a single cell so the emulator stays valid.</summary>
    private (int Columns, int Rows) InnerSize()
    {
        var inset = FrameInset;
        var columns = Math.Max(1, (int)ViewSize.Width - 2 * inset);
        var rows = Math.Max(1, (int)ViewSize.Height - 2 * inset);
        return (columns, rows);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (await base.HandleKeyEventAsync(keyEvent)) return true;
        if (keyEvent.KeyPressType != KeyPressType.Down) return false;

        if (ToggleEmbeddedTerminalCommand.IsToggleKey(keyEvent))
        {
            // The toggle is the one key the shell does not get: it hides the pane, through the content that owns it.
            return false;
        }

        if (keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            ScrollBy(keyEvent.ConsoleKey == ConsoleKey.PageUp ? PageRows() : -PageRows());
            return true;
        }

        if (!IsSessionRunning)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && _exited)
            {
                EnsureStarted();
                return true;
            }
            return false;
        }

        byte[]? bytes;
        lock (_screenLock) bytes = TerminalKeyEncoder.Encode(keyEvent, _emulator.ApplicationCursorKeys);
        if (bytes is null) return false;

        _scrollOffset = 0;
        _terminal!.Write(bytes);
        StateHasChanged();
        return true;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Ctrl+Shift+P", UiText.Get("DialogHint.HideEmbeddedTerminal", "Hide the embedded terminal"));
        yield return ("Shift+PageUp/PageDown", UiText.Get("DialogHint.ScrollHistory", "Scroll the history"));
    }

    private int PageRows() => Math.Max(1, InnerSize().Rows - 1);

    private void ScrollBy(int lines)
    {
        int history;
        lock (_screenLock) history = _emulator.Scrollback.Count;
        _scrollOffset = Math.Clamp(_scrollOffset + lines, 0, history);
        StateHasChanged();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (_dirty || (_exited && !_exitShown))
        {
            _dirty = false;
            _exitShown = _exitShown || _exited;
            StateHasChanged();
        }
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        var inset = FrameInset;
        var originX = (uint)(AbsolutePosition.X + (uint)inset);
        var originY = (uint)(AbsolutePosition.Y + (uint)inset);
        var (columns, rows) = InnerSize();

        var lines = Snapshot(rows, out var cursor);
        for (var y = 0; y < rows; y++)
        {
            var line = y < lines.Count ? lines[y] : null;
            DrawRow(buffer, originX, originY + (uint)y, columns, line, y == cursor.Row && cursor.Visible ? cursor.Column : -1);
        }

        var status = StatusLine();
        if (status is not null && rows > 0)
        {
            var text = TextWidth.Fit(status, columns);
            buffer.Write(ZOrder, new Position(originX, originY + (uint)(rows - 1)), new Size(columns, 1),
                new ConxelString(text, Color.Yellow, Color.Black));
        }
    }

    /// <summary>The visible rows, copied under the lock: the scrollback above the live screen, shown as the scroll offset says.</summary>
    private List<EmulatorCell[]> Snapshot(int rows, out (int Row, int Column, bool Visible) cursor)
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

            var showCursor = _scrollOffset == 0 && IsFocused && _emulator.IsCursorVisible;
            cursor = (_emulator.CursorRow + history.Count - first, _emulator.CursorColumn, showCursor);
            return lines;
        }
    }

    /// <summary>One row of the screen, as runs of cells in one style. A run is drawn at once, so the buffer gets a few writes a row.</summary>
    private void DrawRow(IBuffer buffer, uint x, uint y, int columns, EmulatorCell[]? cells, int cursorColumn)
    {
        var runStart = 0;
        ConxelStyle? runStyle = null;
        var run = new StringBuilder();
        for (var column = 0; column <= columns; column++)
        {
            ConxelStyle? style = null;
            EmulatorCell cell = EmulatorCell.Blank;
            if (column < columns)
            {
                cell = cells is not null && column < cells.Length ? cells[column] : EmulatorCell.Blank;
                style = StyleOf(cell, column == cursorColumn);
            }

            if (runStyle is { } current && (style is null || !style.Equals(current)))
            {
                WriteRun(buffer, x + (uint)runStart, y, column - runStart, current, run.ToString());
                run.Clear();
                runStyle = null;
            }

            if (style is null) break;
            if (runStyle is null)
            {
                runStart = column;
                runStyle = style;
            }
            run.Append(cell.Character);
        }
    }

    private static void WriteRun(IBuffer buffer, uint x, uint y, int width, ConxelStyle style, string cells)
    {
        if (width <= 0) return;
        var text = TextWidth.FromCells(cells);
        buffer.Write(0, new Position(x, y), new Size(width, 1),
            new ConxelString(text, style.Foreground, style.Background, style.Bold, style.Italic, style.Underline, style.Strikethrough));
    }

    private static ConxelStyle StyleOf(EmulatorCell cell, bool isCursor)
    {
        var attributes = cell.Attributes;
        var foreground = ColorOf(cell.Foreground, Color.Gray);
        var background = ColorOf(cell.Background, Color.Black);
        if (attributes.HasFlag(SgrAttribute.Reverse) ^ isCursor)
        {
            (foreground, background) = (background, foreground);
        }

        if (attributes.HasFlag(SgrAttribute.Hidden))
        {
            foreground = background;
        }

        return new ConxelStyle(
            foreground,
            background,
            attributes.HasFlag(SgrAttribute.Bold),
            attributes.HasFlag(SgrAttribute.Italic),
            attributes.HasFlag(SgrAttribute.Underline),
            attributes.HasFlag(SgrAttribute.Strikethrough));
    }

    /// <summary>The 16 console colours: a palette index maps to its standard value, a 24-bit colour to the nearest of the 16.</summary>
    private static Color ColorOf(EmulatorColor color, Color fallback) => color.Kind switch
    {
        EmulatorColorKind.Palette => AnsiText.FromIndex(color.Index),
        EmulatorColorKind.Rgb => AnsiText.Nearest(color.Red, color.Green, color.Blue),
        _ => fallback,
    };

    /// <summary>What the last row says when there is no running shell; null while one runs.</summary>
    private string? StatusLine()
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
        _sessionId = unchecked(_sessionId + 1);
        _terminal?.Dispose();
        _terminal = null;
    }

    private readonly record struct ConxelStyle(
        Color Foreground,
        Color Background,
        bool Bold,
        bool Italic,
        bool Underline,
        bool Strikethrough);
}
