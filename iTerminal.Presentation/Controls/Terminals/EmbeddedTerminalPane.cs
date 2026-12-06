using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Emulation;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Localization;
using iConsole.Pty;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Services.Shell;

namespace iTerminal.Presentation.Controls.Terminals;

/// <summary>What the switcher and the tab strip need to know about one shell in the pane.</summary>
public sealed record EmbeddedShellInfo(string Title, bool IsRunning, bool HasEnded, bool IsActive);

/// <summary>
/// The shells in a pane under the file panels, each on a pseudo-terminal. The pane shows the active one as a screen, with a tab per
/// shell on its top border. The output of every shell is fed into its own <see cref="TerminalEmulator"/> (see
/// <see cref="EmbeddedShellSession"/>); the pane draws from <see cref="OnIdle"/>, never from a reader thread.
/// </summary>
/// <remarks>
/// Shells keep running while the pane is hidden or another shell is shown. Shift+PageUp and Shift+PageDown scroll the scrollback;
/// Ctrl+Shift+PageUp and Ctrl+Shift+PageDown show the previous or next shell; Ctrl+Shift+W closes the shell shown once it has ended.
/// Any other key sent to a program returns that shell to its live screen. The toggle key (<see cref="ToggleEmbeddedTerminalCommand"/>)
/// and the bottom-bar cycle key (<see cref="CycleBottomBarModeCommand"/>, Ctrl+B) are the keys the pane does not take.
/// </remarks>
public sealed class EmbeddedTerminalPane : Window, IDisposable
{
    private readonly IPseudoTerminalService _service;
    private readonly InteractiveShellCommand _shell;
    private readonly List<EmbeddedShellSession> _sessions = [];
    private volatile bool _dirty;
    private int _active;
    private bool _disposed;

    public EmbeddedTerminalPane(IPseudoTerminalService service, InteractiveShellCommand shell, IThemeService themeService)
        : base(themeService)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        CanFocus = true;
    }

    /// <summary>The shell shown, or null when none is open.</summary>
    private EmbeddedShellSession? Current => _sessions.Count > 0 ? _sessions[_active] : null;

    /// <summary>True while the shell shown is running on its pseudo-terminal.</summary>
    public bool IsSessionRunning => Current is { IsRunning: true };

    /// <summary>
    /// True when the pane takes <paramref name="key"/> for itself or sends it to the shell, so a command bound to it cannot run while the
    /// pane has the focus: the hot key bar offers only the keys the pane passes on. Mirrors <see cref="HandleKeyEventAsync"/>.
    /// </summary>
    public bool TakesKey(Key key)
    {
        if (ToggleEmbeddedTerminalCommand.IsToggleKey(key) || CycleBottomBarModeCommand.IsCycleKey(key))
        {
            return false;
        }

        if (key.Control && key.Shift && !key.Alt)
        {
            if (key.ConsoleKey is ConsoleKey.PageDown or ConsoleKey.PageUp)
            {
                return true;
            }
            if (key.ConsoleKey == ConsoleKey.W)
            {
                return Current is { HasEnded: true } || IsSessionRunning;
            }
        }

        if (key.Shift && !key.Control && !key.Alt && key.ConsoleKey is ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            return true;
        }

        // A running shell takes every other key; without one only Enter is taken, to start it.
        return IsSessionRunning || key.ConsoleKey == ConsoleKey.Enter;
    }

    /// <summary>The shells in tab order, for the tab strip and the switcher.</summary>
    public IReadOnlyList<EmbeddedShellInfo> Sessions() =>
        _sessions.Select((session, index) => new EmbeddedShellInfo(session.Title, session.IsRunning, session.HasEnded, index == _active)).ToList();

    /// <summary>The index of the first shell whose program <paramref name="match"/> accepts, or -1 when none does.</summary>
    public int IndexOfSession(Func<ShellLaunch, bool> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _sessions.FindIndex(session => match(session.Launch));
    }

    /// <summary>True when the shown shell's program <paramref name="match"/> accepts.</summary>
    public bool ActiveSessionMatches(Func<ShellLaunch, bool> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return Current is not null && match(Current.Launch);
    }

    protected override bool HighlightFocusedBorder => true;

    /// <summary>
    /// Starts the shell shown when it is not running: a new one when the pane has none, and the same program again after it ended.
    /// Called when the pane is shown, and by Enter.
    /// </summary>
    public void EnsureStarted()
    {
        if (_disposed) return;

        if (Current is null)
        {
            AddSession(_shell.ChooseLaunch());
            return;
        }

        if (!Current.IsRunning)
        {
            var (columns, rows) = InnerSize();
            Current.Start(columns, rows);
            StateHasChanged();
        }
    }

    /// <summary>
    /// Starts another shell and shows it. With <paramref name="choice"/> the program is that one, in the place the focused panel
    /// names when that place is a local folder; otherwise (a container, a remote host, or no choice) the place's own shell.
    /// </summary>
    public void NewSession(ShellChoice? choice)
    {
        if (_disposed) return;

        var launch = _shell.ChooseLaunch();
        if (choice is not null)
        {
            launch = launch.WithShell(choice) ?? launch;
        }

        AddSession(launch);
    }

    /// <summary>Shows the shell at <paramref name="index"/>, starting it again when it has ended.</summary>
    public void ActivateSession(int index)
    {
        if (_disposed || index < 0 || index >= _sessions.Count) return;

        _active = index;
        EnsureStarted();
        StateHasChanged();
    }

    /// <summary>Shows the next shell, wrapping round to the first.</summary>
    public void NextSession()
    {
        if (_sessions.Count > 1) ActivateSession((_active + 1) % _sessions.Count);
    }

    /// <summary>Shows the previous shell, wrapping round to the last.</summary>
    public void PreviousSession()
    {
        if (_sessions.Count > 1) ActivateSession((_active + _sessions.Count - 1) % _sessions.Count);
    }

    /// <summary>
    /// Removes the shell at <paramref name="index"/> when it has ended: a running shell is never closed by this, the user ends it
    /// with <c>exit</c>. Returns whether the shell was removed.
    /// </summary>
    public bool CloseEndedSession(int index)
    {
        if (_disposed || index < 0 || index >= _sessions.Count) return false;

        var session = _sessions[index];
        if (session.IsRunning) return false;

        session.Dispose();
        _sessions.RemoveAt(index);
        _active = Math.Clamp(_active > index ? _active - 1 : _active, 0, Math.Max(0, _sessions.Count - 1));
        StateHasChanged();
        return true;
    }

    private void AddSession(ShellLaunch launch)
    {
        var session = new EmbeddedShellSession(_service, launch, TitleFor(launch), () => _dirty = true);
        _sessions.Add(session);
        _active = _sessions.Count - 1;

        var (columns, rows) = InnerSize();
        session.Start(columns, rows);
        StateHasChanged();
    }

    /// <summary>The program's name, numbered from 2 when another shell of the pane already has it ("bash", "bash 2").</summary>
    private string TitleFor(ShellLaunch launch)
    {
        var name = Path.GetFileNameWithoutExtension(launch.FileName);
        if (string.IsNullOrEmpty(name)) name = "shell";
        var titles = _sessions.Select(session => session.Title).ToHashSet(StringComparer.Ordinal);
        if (!titles.Contains(name)) return name;

        var number = 2;
        while (titles.Contains($"{name} {number}")) number++;
        return $"{name} {number}";
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var (columns, rows) = InnerSize();
        Current?.Resize(columns, rows);
        foreach (var session in _sessions.Where(session => !ReferenceEquals(session, Current)))
        {
            session.Resize(columns, rows);
        }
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

        if (ToggleEmbeddedTerminalCommand.IsToggleKey(keyEvent) || CycleBottomBarModeCommand.IsCycleKey(keyEvent))
        {
            // The toggle and the bar cycle are the keys the shell does not get: the content that owns them handles them.
            return false;
        }

        if (keyEvent.Control && keyEvent.Shift && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.PageDown:
                    NextSession();
                    return true;
                case ConsoleKey.PageUp:
                    PreviousSession();
                    return true;
                case ConsoleKey.W when Current is { HasEnded: true }:
                    return CloseEndedSession(_active);
            }
        }

        if (keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt && keyEvent.ConsoleKey is ConsoleKey.PageUp or ConsoleKey.PageDown)
        {
            ScrollBy(keyEvent.ConsoleKey == ConsoleKey.PageUp ? PageRows() : -PageRows());
            return true;
        }

        if (!IsSessionRunning)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.Enter)
            {
                EnsureStarted();
                return true;
            }
            return false;
        }

        var session = Current!;
        var bytes = session.EncodeKey(keyEvent);
        if (bytes is null) return false;

        session.Send(bytes);
        StateHasChanged();
        return true;
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Ctrl+Shift+P", UiText.Get("DialogHint.HideEmbeddedTerminal", "Hide the embedded terminal"));
        yield return ("Ctrl+Shift+PageUp/PageDown", UiText.Get("DialogHint.SwitchShell", "Switch between the shells"));
        yield return ("Shift+PageUp/PageDown", UiText.Get("DialogHint.ScrollHistory", "Scroll the history"));
        if (Current is { HasEnded: true })
        {
            yield return ("Ctrl+Shift+W", UiText.Get("DialogHint.CloseEndedShell", "Close the ended shell"));
        }
    }

    private int PageRows() => Math.Max(1, InnerSize().Rows - 1);

    private void ScrollBy(int lines)
    {
        Current?.ScrollBy(lines);
        StateHasChanged();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (_dirty)
        {
            _dirty = false;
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
        DrawTabs(buffer);

        var session = Current;
        if (session is null)
        {
            if (rows > 0)
            {
                var text = TextWidth.Fit(UiText.Get("EmbeddedTerminal.NoShell", "[No shell is open. Press Enter to start one.]"), columns);
                buffer.Write(ZOrder, new Position(originX, originY), new Size(columns, 1), new ConxelString(text, Color.Yellow, Color.Black));
            }
            return;
        }

        var lines = session.Snapshot(rows, IsFocused, out var cursor);
        for (var y = 0; y < rows; y++)
        {
            var line = y < lines.Count ? lines[y] : null;
            DrawRow(buffer, originX, originY + (uint)y, columns, line, y == cursor.Row && cursor.Visible ? cursor.Column : -1);
        }

        var status = session.StatusLine();
        if (status is not null && rows > 0)
        {
            var text = TextWidth.Fit(status, columns);
            buffer.Write(ZOrder, new Position(originX, originY + (uint)(rows - 1)), new Size(columns, 1),
                new ConxelString(text, Color.Yellow, Color.Black));
        }
    }

    /// <summary>
    /// One tab per shell along the top border, from the second column: the shown one in reverse, the others dim, and an ended one
    /// marked. A tab that would run past the border is left out, the switcher still lists it.
    /// </summary>
    private void DrawTabs(IBuffer buffer)
    {
        if (FrameInset < 1 || _sessions.Count == 0) return;

        var x = (int)AbsolutePosition.X + 2;
        var limit = (int)AbsolutePosition.X + (int)ViewSize.Width - 2;
        var ended = UiText.Get("EmbeddedTerminal.TabEnded", "(ended)");
        for (var index = 0; index < _sessions.Count; index++)
        {
            var session = _sessions[index];
            var label = $" {index + 1} {session.Title}" + (session.HasEnded ? " " + ended : string.Empty) + " ";
            if (x + label.Length > limit) break;

            var style = index == _active
                ? new ConxelString(label, Color.Black, Color.Gray)
                : new ConxelString(label, Color.Gray, Color.Black);
            buffer.Write(ZOrder, new Position((uint)x, (uint)AbsolutePosition.Y), new Size(label.Length, 1), style);
            x += label.Length + 1;
        }
    }

    /// <summary>One row of the screen, as runs of cells in one style. A run is drawn at once, so the buffer gets a few writes a row.</summary>
    private static void DrawRow(IBuffer buffer, uint x, uint y, int columns, EmulatorCell[]? cells, int cursorColumn)
    {
        var runStart = 0;
        ConxelStyle? runStyle = null;
        var run = new System.Text.StringBuilder();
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

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var session in _sessions)
        {
            session.Dispose();
        }
        _sessions.Clear();
    }

    private readonly record struct ConxelStyle(
        Color Foreground,
        Color Background,
        bool Bold,
        bool Italic,
        bool Underline,
        bool Strikethrough);
}
