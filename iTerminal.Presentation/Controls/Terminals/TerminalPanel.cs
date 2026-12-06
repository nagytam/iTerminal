using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls;
using iTerminal.Application.Extensions;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Helper;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using System.ComponentModel;

namespace iTerminal.Presentation.Controls.Terminals;

public class TerminalPanel : Window
{
    /// <summary>The candidates a Tab offered for the word at the end of the line.</summary>
    /// <param name="Line">The line as it stands after the last completion; the list is only current while the line is this.</param>
    /// <param name="Start">Where the word starts in <paramref name="Line"/>.</param>
    /// <param name="Matches">The words, relative as typed; a second Tab cycles them.</param>
    /// <param name="Index">The one a Tab last put in the line, or -1 before the first cycle.</param>
    private sealed record CompletionState(string Line, int Start, IReadOnlyList<string> Matches, int Index);

    /// <summary>A listing that finished on a background task, waiting for the UI thread to apply it.</summary>
    private sealed record PendingCompletion(long Request, string Line, int Start, IReadOnlyList<string> Matches);

    private readonly TerminalModel _terminalModel;
    private readonly IContentModelService _contentModelService;
    private readonly IDirectoryLister _directoryLister;
    private int _scrollOffset;

    // The UI thread owns _shownCompletion; a background listing hands its result over under _completionGate.
    private CompletionState? _shownCompletion;
    private readonly Lock _completionGate = new();
    private long _completionRequest;
    private PendingCompletion? _pendingCompletion;

    public TerminalPanel(
        TerminalModel terminalModel,
        IContentModelService contentModelService,
        IThemeService themeService,
        IDirectoryLister? directoryLister = null)
        : base(themeService)
    {
        _terminalModel = terminalModel ?? new TerminalModel(new iConsole.Tasks.TaskManager(), null!);
        _contentModelService = contentModelService;
        _directoryLister = directoryLister ?? new DirectoryLister();
        _terminalModel.PropertyChanged += OnPropertyChanged;
        CanFocus = true;

        var executeCommand = new TerminalExecuteCommand(_terminalModel) { ContentModelService = contentModelService };
        AddCommand(executeCommand);
        AddCommand(new TerminalCompleteCommand());
        AddCommand(new TabBackwardCommand());
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _scrollOffset = 0;
        StateHasChanged();
    }

    public override void OnHandleTabForward()
    {
        var parent = Parent;
        if (parent is null) return;
        var focusable = parent.Controls
            .Where(c => (c is FilePanel || c is IBottomBar || c is TerminalPanel) && c.IsVisible)
            .ToList();
        var idx = focusable.IndexOf(this);
        focusable[(idx + 1) % focusable.Count]?.SetFocus();
    }

    public override void OnHandleTabBackward()
    {
        var parent = Parent;
        if (parent is null) return;
        var focusable = parent.Controls
            .Where(c => (c is FilePanel || c is IBottomBar || c is TerminalPanel) && c.IsVisible)
            .ToList();
        var idx = focusable.IndexOf(this);
        focusable[(idx - 1 + focusable.Count) % focusable.Count]?.SetFocus();
    }

    /// <summary>
    /// Completes the word at the end of the line, or cycles the candidates an earlier Tab left up. Returns false when there
    /// is nothing to complete, so the caller can move the focus instead. The listing runs on a background task; the result
    /// is applied in <see cref="OnIdle"/>.
    /// </summary>
    internal bool CompleteCommandLine()
    {
        if (_terminalModel.IsRunning)
        {
            // The line is the running command, which is not edited.
            return false;
        }

        var line = _terminalModel.Command.Command ?? string.Empty;

        if (_shownCompletion is { Matches.Count: > 1 } shown && shown.Line == line)
        {
            var index = (shown.Index + 1) % shown.Matches.Count;
            var cycled = ReplaceWord(line, shown.Start, shown.Matches[index]);
            _terminalModel.Command.Command = cycled;
            _shownCompletion = shown with { Line = cycled, Index = index };
            return true;
        }

        var (start, isFirstWord) = TerminalCompletion.CurrentWord(line);
        var word = TerminalCompletion.Unquote(line[start..]);
        if (isFirstWord && word.Length == 0)
        {
            return false;
        }

        var isCommand = isFirstWord && !TerminalCompletion.IsPathWord(word);
        var folder = LocalFolder();
        if (!isCommand && folder is null)
        {
            // A panel that is not on the local disk has no listing to complete from.
            return true;
        }

        var request = Interlocked.Increment(ref _completionRequest);
        var lister = _directoryLister;
        _ = Task.Run(() =>
        {
            var matches = isCommand
                ? TerminalCompletion.CommandNames(word, TerminalCompletion.PathDirectories())
                : TerminalCompletion.PathMatches(word, folder!, lister);
            lock (_completionGate)
            {
                _pendingCompletion = new PendingCompletion(request, line, start, matches);
            }
        }, CancellationToken.None);
        return true;
    }

    /// <summary>Applies a listing that has finished, if the line is still the one it was made for and no newer Tab has started.</summary>
    private void ApplyPendingCompletion()
    {
        PendingCompletion? pending;
        lock (_completionGate)
        {
            pending = _pendingCompletion;
            _pendingCompletion = null;
        }

        if (pending is null
            || pending.Request != Volatile.Read(ref _completionRequest)
            || pending.Line != (_terminalModel.Command.Command ?? string.Empty))
        {
            return;
        }

        var line = pending.Line;
        var start = pending.Start;
        var matches = pending.Matches;
        if (matches.Count == 0)
        {
            _shownCompletion = null;
            return;
        }

        if (matches.Count == 1)
        {
            // A folder ends with its separator, so the next name can be typed straight away; anything else gets a blank.
            var single = ReplaceWord(line, start, matches[0]) + (TerminalCompletion.IsFolderMatch(matches[0]) ? string.Empty : " ");
            _terminalModel.Command.Command = single;
            _shownCompletion = null;
            return;
        }

        // Several matches: take what they all share, and list them. The next Tab cycles through them.
        var typed = TerminalCompletion.Unquote(line[start..]);
        var common = TerminalCompletion.CommonPrefix(matches);
        var current = line;
        if (common.Length > typed.Length)
        {
            current = ReplaceWord(line, start, common);
            _terminalModel.Command.Command = current;
        }

        _shownCompletion = new CompletionState(current, start, matches, -1);
    }

    /// <summary>The line with the word at <paramref name="start"/> replaced by <paramref name="word"/>, quoted when it holds a blank.</summary>
    private static string ReplaceWord(string line, int start, string word) =>
        line[..start] + TerminalModel.QuoteName(word);

    /// <summary>The folder the focused panel shows, when it is on the local disk; null for any other place.</summary>
    private string? LocalFolder()
    {
        var model = _contentModelService?.GetLastContentModel();
        return model?.Url is { ContainerType: ContainerType.FileSystem } url && !string.IsNullOrEmpty(url.Path)
            ? url.Path
            : null;
    }

    public override void OnIdle()
    {
        base.OnIdle();
        ApplyPendingCompletion();
    }

    public override void OnInitializeLayout()
    {
        if (Parent is not null)
        {
            ViewSize = new Size(Parent.ViewSize.Width, Parent.ViewSize.Height);
        }
        base.OnInitializeLayout();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        var isHandled = await base.HandleKeyEventAsync(keyEvent);

        if (keyEvent.ConsoleKey != ConsoleKey.Tab || keyEvent.Shift || keyEvent.Control || keyEvent.Alt)
        {
            // Any other key ends the list of candidates: the line it was made for is being changed.
            _shownCompletion = null;
        }

        if (!isHandled && _terminalModel.IsRunning && keyEvent.ConsoleKey == ConsoleKey.Escape
            && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift
            && _terminalModel.ShellSessions is { IsBusy: true } sessions)
        {
            // Esc ends a command running in the shell session. It must come before the edit-key swallow below, which
            // would otherwise take Esc. The shell is killed, so its variables and folder are gone.
            sessions.Interrupt();
            isHandled = true;
        }

        if (!isHandled && _terminalModel.IsRunning && IsCommandEditKey(keyEvent))
        {
            // The command being typed *is* the running command until it finishes and is moved to
            // the history, so an edit now would rewrite the history entry of what is running.
            isHandled = true;
        }

        if (!isHandled && keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift
            && keyEvent.ConsoleKey is ConsoleKey.P or ConsoleKey.N)
        {
            // The same Alt+P / Alt+N the panels have: the history, one command at a time.
            isHandled = keyEvent.ConsoleKey == ConsoleKey.P
                ? _terminalModel.RecallPrevious()
                : _terminalModel.RecallNext();
        }


        if (!isHandled && !_terminalModel.IsRunning && _terminalModel.Command.Command.Length > 0
            && (PasteHelper.IsDeleteWordKey(keyEvent) || PasteHelper.IsClearKey(keyEvent)))
        {
            // Ctrl+W / Ctrl+Backspace take the last word of the command being typed, Ctrl+U the whole of it.
            _terminalModel.Command.Command = PasteHelper.IsClearKey(keyEvent)
                ? string.Empty
                : PasteHelper.DeleteLastWord(_terminalModel.Command.Command);
            isHandled = true;
        }

        if (!isHandled)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Backspace:
                    {
                        if (_terminalModel.Command.Command.Length > 0)
                        {
                            _terminalModel.Command.Command =
                                _terminalModel.Command.Command[..^1];
                        }
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.Escape when _terminalModel.Command.Command.Length > 0:
                    {
                        // Clearing a half-typed command took one Backspace per character.
                        _terminalModel.Command.Command = string.Empty;
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.UpArrow:
                    {
                        ScrollHistory(1);
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.DownArrow:
                    {
                        ScrollHistory(-1);
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.PageUp:
                    {
                        ScrollHistory(Math.Max(1, OutputRows - 1));
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.PageDown:
                    {
                        ScrollHistory(-Math.Max(1, OutputRows - 1));
                        isHandled = true;
                        break;
                    }
                case ConsoleKey.F1:
                case ConsoleKey.F2:
                case ConsoleKey.F3:
                case ConsoleKey.F4:
                case ConsoleKey.F5:
                case ConsoleKey.F6:
                case ConsoleKey.F7:
                case ConsoleKey.F8:
                case ConsoleKey.F9:
                case ConsoleKey.F10:
                case ConsoleKey.F11:
                case ConsoleKey.F12:
                    break;
                default:
                    {
                        // Printable characters only: Esc, Tab and friends carry a KeyChar too, and
                        // used to be typed into the command as invisible control characters.
                        if (keyEvent.KeyChar != '\0' && !char.IsControl(keyEvent.KeyChar) && !keyEvent.Control && !keyEvent.Alt)
                        {
                            _terminalModel.Command.Command += keyEvent.KeyChar;
                            isHandled = true;
                        }
                        break;
                    }
            }
        }

        return isHandled;
    }

    /// <summary>
    /// "Terminal", or where the command will run when that is not this machine — <c>web:/etc</c> for a
    /// panel inside a Docker container (<see cref="ITerminalPromptSource"/>).
    /// </summary>
    internal string Prompt =>
        (_contentModelService?.GetLastContentModel() as ITerminalPromptSource)?.TerminalPrompt ?? "Terminal";

    /// <summary>Rows of history: the frame's rows are not history, and the prompt takes the last inner row.</summary>
    private int OutputRows => Math.Max(0, (int)ViewSize.Height - 2 * FrameInset - 1);

    protected override bool HighlightFocusedBorder => true;

    /// <summary>How far back the history is scrolled, in lines from the bottom.</summary>
    internal int ScrollOffset => _scrollOffset;

    /// <summary>
    /// Scrolls the history by <paramref name="lines"/> (positive is back in time). It stops once the
    /// first line is at the top of the panel: the old limit was one line short of the whole history,
    /// so scrolling up ran on into a panel of blank rows with the output all but gone.
    /// </summary>
    private void ScrollHistory(int lines)
    {
        var maxOffset = Math.Max(0, GetHistoryLines().Count - OutputRows);
        _scrollOffset = Math.Clamp(_scrollOffset + lines, 0, maxOffset);
        StateHasChanged();
    }

    /// <summary>Output lines, split on either line ending — a tool's output is not bound to the OS's.</summary>
    private static IEnumerable<string> SplitLines(string text) =>
        text.Split('\n').Select(line => line.TrimEnd('\r'));

    private List<string> GetHistoryLines()
    {
        var lines = new List<string>();
        foreach (var cmd in _terminalModel.History)
        {
            lines.Add($"> {cmd.Command}");
            if (!string.IsNullOrEmpty(cmd.Output))
            {
                lines.AddRange(SplitLines(cmd.Output));
            }
            if (!string.IsNullOrEmpty(cmd.Error))
            {
                foreach (var errLine in SplitLines(cmd.Error))
                {
                    lines.Add($"ERR: {errLine}");
                }
            }
        }
        return lines;
    }

    private static bool IsCommandEditKey(KeyEvent keyEvent) =>
        keyEvent.ConsoleKey is ConsoleKey.Backspace or ConsoleKey.Escape
        || (keyEvent.KeyChar != '\0' && !char.IsControl(keyEvent.KeyChar) && !keyEvent.Control && !keyEvent.Alt
            && (keyEvent.ConsoleKey < ConsoleKey.F1 || keyEvent.ConsoleKey > ConsoleKey.F12));

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);

        // base.Draw has drawn the frame; the history and the prompt go inside it.
        var inset = (uint)FrameInset;
        var originX = AbsolutePosition.X + inset;
        var originY = AbsolutePosition.Y + inset;
        var width = (int)ViewSize.Width - 2 * (int)inset;
        var height = (int)ViewSize.Height - 2 * (int)inset;

        if (height <= 0 || width <= 0)
            return;

        var historyLines = GetHistoryLines();

        // Output area is all inner rows except the last (command input row)
        var outputRows = height - 1;

        // Determine start index in history with scroll offset
        var totalLines = historyLines.Count;
        var startIdx = Math.Max(0, totalLines - outputRows - _scrollOffset);
        var endIdx = Math.Min(totalLines, startIdx + outputRows);

        for (var row = 0; row < outputRows; row++)
        {
            var lineIdx = startIdx + row;
            var text = lineIdx < endIdx ? historyLines[lineIdx] : string.Empty;
            text = text.ExpandRight(width);

            var isError = text.StartsWith("ERR: ");
            var isCommand = text.StartsWith("> ");
            var fg = Color.Gray;
            if (isError) fg = Color.Red;
            else if (isCommand) fg = Color.Cyan;
            var bg = Color.Black;

            var lineStr = new ConxelString(text, fg, bg);
            buffer.Write(ZOrder, new Position(originX, originY + (uint)row), new Size(width, 1), lineStr);
        }

        // The candidates a Tab listed go on the row above the prompt, for as long as the line is the one they were listed for.
        if (outputRows > 0 && _shownCompletion is { Matches.Count: > 1 } listed
            && listed.Line == (_terminalModel.Command.Command ?? string.Empty))
        {
            var candidates = string.Join("  ", listed.Matches);
            if (candidates.Length > width)
            {
                candidates = candidates[..(width - 1)] + ">";
            }

            var listedLine = new ConxelString(candidates.PadRight(width), Color.Yellow, Color.Black);
            buffer.Write(ZOrder, new Position(originX, originY + (uint)(outputRows - 1)), new Size(width, 1), listedLine);
        }

        // Command input line (last row)
        var inputFg = IsFocused ? Color.Yellow : Color.DarkYellow;
        var inputBg = IsFocused ? Color.Black : Color.Gray;
        var prompt = Prompt
            + ((_terminalModel.Command.CommandTask is null) ? ">" : ProgressChar());
        var inputLine = PromptLine.Format(prompt, _terminalModel.Command.Command ?? string.Empty, width);
        var inputLineStr = new ConxelString(inputLine, inputFg, inputBg);
        buffer.Write(ZOrder, new Position(originX, originY + (uint)(height - 1)), new Size(width, 1), inputLineStr);
    }
}
