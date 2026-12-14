using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Controls.Terminals;
using iTerminal.Presentation.Helper;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The command log as the original's terminal panel draws it: the commands run and their output in a frame, and the command line on
/// the last row. It is the bottom bar's command line, and fills the screen with Ctrl+Shift+O. The line is the one typed under the
/// panels.
/// </summary>
public sealed class CommandLogView(IThemeService themeService) : Window(themeService)
{
    private sealed record Completion(string Line, int Start, IReadOnlyList<string> Matches, int Index);

    private ShellViewModel? _viewModel;
    private IDirectoryLister? _lister;
    private Func<PanelSide>? _side;
    private Completion? _shown;
    private volatile Completion? _pending;
    private string _drawn = string.Empty;
    private int _scroll;

    public void Attach(ShellViewModel viewModel, IDirectoryLister? lister, Func<PanelSide> side)
    {
        CanFocus = true;
        _viewModel = viewModel;
        _lister = lister;
        _side = side;
    }

    protected override bool HighlightFocusedBorder => true;

    private int OutputRows => Math.Max(0, (int)ViewSize.Height - 2 * FrameInset - 1);

    private List<string> Lines()
    {
        var lines = new List<string>();
        static IEnumerable<string> Split(string text) => text.TrimEnd('\n', '\r').Split('\n').Select(line => line.TrimEnd('\r'));
        foreach (var run in _viewModel!.CommandLog)
        {
            lines.Add($"> {run.Command}");
            if (!string.IsNullOrEmpty(run.Output))
            {
                lines.AddRange(Split(run.Output));
            }
            if (!string.IsNullOrEmpty(run.Error))
            {
                lines.AddRange(Split(run.Error).Select(line => $"ERR: {line}"));
            }
        }
        return lines;
    }

    private string State() => _viewModel!.CommandLog is var log
        ? $"{log.Count}|{log.LastOrDefault()?.IsRunning}|{_viewModel.CommandText}|{_scroll}|{(log.LastOrDefault()?.IsRunning == true ? DateTime.Now.Second : 0)}"
        : string.Empty;

    public override void OnIdle()
    {
        base.OnIdle();
        if (_viewModel is null || !IsVisible)
        {
            return;
        }
        if (_pending is { } pending)
        {
            _pending = null;
            Apply(pending);
        }
        if (State() != _drawn)
        {
            StateHasChanged();
        }
    }

    public override void Draw(IBuffer buffer)
    {
        if (_viewModel is null || ViewSize.IsEmpty)
        {
            return;
        }
        base.Draw(buffer);
        _drawn = State();
        var inset = FrameInset;
        var width = (int)ViewSize.Width - 2 * inset;
        var height = (int)ViewSize.Height - 2 * inset;
        if (width <= 0 || height <= 0)
        {
            return;
        }
        var left = AbsolutePosition.X + inset;
        var top = AbsolutePosition.Y + inset;
        void Write(int row, string text, Color foreground, Color background) => buffer.Write(ZOrder,
            new Position(left, top + row), new Size(width, 1),
            new ConxelString(text.Length >= width ? text[..width] : text.PadRight(width), foreground, background));

        var lines = Lines();
        var rows = height - 1;
        var start = Math.Max(0, lines.Count - rows - _scroll);
        for (var row = 0; row < rows; row++)
        {
            var line = start + row < lines.Count ? lines[start + row] : string.Empty;
            var color = line.StartsWith("ERR: ", StringComparison.Ordinal) ? Color.Red
                : line.StartsWith("> ", StringComparison.Ordinal) ? Color.Cyan : Color.Gray;
            Write(row, line, color, Color.Black);
        }
        if (rows > 0 && _shown is { Matches.Count: > 1 } listed && listed.Line == _viewModel.CommandText)
        {
            var candidates = string.Join("  ", listed.Matches);
            Write(rows - 1, candidates.Length > width ? candidates[..(width - 1)] + ">" : candidates, Color.Yellow, Color.Black);
        }

        var running = _viewModel.CommandLog.LastOrDefault() is { IsRunning: true } last ? last : null;
        var prompt = (_viewModel.DriveOf(_side!()) as ITerminalPromptSource)?.TerminalPrompt ?? "Terminal";
        var typed = _viewModel.CommandText.Length == 0 && running is not null ? running.Command : _viewModel.CommandText;
        Write(height - 1, PromptLine.Format(prompt + (running is null ? ">" : Control.ProgressChar()), typed, width),
            IsFocused ? Color.Yellow : Color.DarkYellow, IsFocused ? Color.Black : Color.Gray);
    }

    /// <summary>The keys of the line, while the view has the focus; false for a key that is not the view's.</summary>
    public bool HandleLogKey(KeyEvent key)
    {
        if (_viewModel is null || !IsFocused || key.KeyPressType != KeyPressType.Down)
        {
            return false;
        }
        var line = _viewModel.CommandText;
        var plain = !key.Control && !key.Alt;
        if (key.ConsoleKey != ConsoleKey.Tab || !plain || key.Shift)
        {
            _shown = null;
        }
        var handled = true;
        if (line.Length > 0 && (PasteHelper.IsDeleteWordKey(key) || PasteHelper.IsClearKey(key)))
        {
            _viewModel.CommandText = PasteHelper.IsClearKey(key) ? string.Empty : PasteHelper.DeleteLastWord(line);
        }
        else if (PasteHelper.IsPasteKey(key))
        {
            PasteHelper.Paste(text => _viewModel.CommandText += PasteHelper.SingleLine(text), StateHasChanged);
        }
        else if (key.Alt && !key.Control && !key.Shift && key.ConsoleKey is ConsoleKey.P or ConsoleKey.N)
        {
            _viewModel.RecallCommand(key.ConsoleKey == ConsoleKey.P ? -1 : 1);
        }
        else if (!plain)
        {
            handled = false;
        }
        else
        {
            switch (key.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    _scroll = 0;
                    _viewModel.RunCommandLine(_side!());
                    break;
                case ConsoleKey.Tab when !key.Shift:
                    handled = Complete();
                    break;
                case ConsoleKey.Backspace:
                    _viewModel.CommandText = line.Length > 0 ? line[..^1] : string.Empty;
                    break;
                case ConsoleKey.Escape when line.Length > 0:
                    _viewModel.CommandText = string.Empty;
                    break;
                case ConsoleKey.UpArrow:
                    Scroll(1);
                    break;
                case ConsoleKey.DownArrow:
                    Scroll(-1);
                    break;
                case ConsoleKey.PageUp:
                    Scroll(Math.Max(1, OutputRows - 1));
                    break;
                case ConsoleKey.PageDown:
                    Scroll(-Math.Max(1, OutputRows - 1));
                    break;
                default:
                    handled = key.KeyChar != '\0' && !char.IsControl(key.KeyChar);
                    if (handled)
                    {
                        _viewModel.CommandText = line + key.KeyChar;
                    }
                    break;
            }
        }
        if (handled)
        {
            StateHasChanged();
        }
        return handled;
    }

    private void Scroll(int lines) => _scroll = Math.Clamp(_scroll + lines, 0, Math.Max(0, Lines().Count - OutputRows));

    /// <summary>Tab: completes the word at the end of the line, listed on a background task. False when there is none to complete.</summary>
    private bool Complete()
    {
        var line = _viewModel!.CommandText;
        if (_shown is { Matches.Count: > 1 } shown && shown.Line == line)
        {
            var index = (shown.Index + 1) % shown.Matches.Count;
            var cycled = line[..shown.Start] + iTerminal.Presentation.Model.TerminalModel.QuoteName(shown.Matches[index]);
            _viewModel.CommandText = cycled;
            _shown = shown with { Line = cycled, Index = index };
            return true;
        }
        var (start, isFirstWord) = TerminalCompletion.CurrentWord(line);
        var word = TerminalCompletion.Unquote(line[start..]);
        if (_lister is null || (isFirstWord && word.Length == 0))
        {
            return false;
        }
        var isCommand = isFirstWord && !TerminalCompletion.IsPathWord(word);
        var folder = _viewModel.LocalFolderOf(_side!());
        var lister = _lister;
        _ = Task.Run(() => _pending = new Completion(line, start,
            isCommand ? TerminalCompletion.CommandNames(word, TerminalCompletion.PathDirectories()) : TerminalCompletion.PathMatches(word, folder, lister), -1));
        return true;
    }

    private void Apply(Completion found)
    {
        if (found.Line != _viewModel!.CommandText || found.Matches.Count == 0)
        {
            return;
        }
        var line = found.Line;
        if (found.Matches.Count == 1)
        {
            var match = found.Matches[0];
            _viewModel.CommandText = line[..found.Start] + iTerminal.Presentation.Model.TerminalModel.QuoteName(match)
                + (TerminalCompletion.IsFolderMatch(match) ? string.Empty : " ");
        }
        else
        {
            var common = TerminalCompletion.CommonPrefix(found.Matches);
            if (common.Length > TerminalCompletion.Unquote(line[found.Start..]).Length)
            {
                _viewModel.CommandText = line[..found.Start] + iTerminal.Presentation.Model.TerminalModel.QuoteName(common);
            }
            _shown = found with { Line = _viewModel.CommandText };
        }
        StateHasChanged();
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            Scroll(mouseEvent.WheelDelta > 0 ? -3 : 3);
            StateHasChanged();
            return true;
        }
        if (mouseEvent.LeftClicked && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            SetFocus();
            return true;
        }
        return handled;
    }
}
