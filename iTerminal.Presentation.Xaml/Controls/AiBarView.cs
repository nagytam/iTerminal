using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.AI;
using iTerminal.Application.Speech;
using iTerminal.Presentation.Helper;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The AI bar as the original draws it: one line that says why while no model answers, and otherwise a framed box with the model's
/// name, the question being typed, the microphone and the answer.
/// </summary>
public sealed class AiBarView : Window
{
    /// <summary>The rows of the framed bar, the original's default bar height.</summary>
    private const int FullHeight = 5;

    private const int ModelColumn = 3;
    private const int MinWidthForMicButton = 40;

    private ShellViewModel? _viewModel;
    private ISpeechToTextService? _speech;
    private Spinner? _spinner;
    private string _drawn = string.Empty;
    private string _answerSeen = string.Empty;
    private int _scroll;
    private int _micLeft;
    private int _micWidth;

    public AiBarView(IThemeService themeService)
        : base(themeService) => CanFocus = true;

    public void Attach(ShellViewModel viewModel, IDateTimeProviderService clock, ISpeechToTextService? speech)
    {
        _viewModel = viewModel;
        _speech = speech;
        _spinner = new Spinner(ThemeService, clock) { IsActive = false };
        AddControl(_spinner);
    }

    private AiChatModel Chat => _viewModel!.Chat;

    /// <summary>The model check has answered that there is none: the bar needs one row only.</summary>
    private bool IsCollapsed => !Chat.IsAvailable && Chat.ModelInfo != AiChatModel.CheckingModelInfo;

    /// <summary>The rows the bar wants now.</summary>
    public int Rows => IsCollapsed ? 1 : FullHeight;

    protected override bool HighlightFocusedBorder => true;

    private string ModelBracket() => _speech?.State switch
    {
        SpeechState.Recording => $"[{UiText.Get("Voice.Recording", "REC")} ●]",
        SpeechState.Transcribing => $"[{UiText.Get("Voice.Transcribing", "transcribing…")}]",
        _ => Chat.IsThinking ? $"[{Chat.ModelInfo}]" : $"[{Chat.ModelInfo}]>",
    };

    private string MicText() => _speech?.State switch
    {
        SpeechState.Recording => $" [■ {UiText.Get("Voice.StopButton", "Stop")}: Alt+F1] ",
        SpeechState.Transcribing => $" [{UiText.Get("Voice.Transcribing", "transcribing…")}] ",
        _ => $" [● {UiText.Get("Voice.MicButton", "Mic")}: Alt+F1] ",
    };

    /// <summary>Everything the bar shows, so a change from the chat's background task is noticed.</summary>
    private string State() => $"{Chat.IsAvailable}|{Chat.ModelInfo}|{Chat.IsThinking}|{_viewModel!.AiInput}|{Chat.LastResponse.Length}|{_scroll}|{_speech?.State}";

    public override void OnIdle()
    {
        base.OnIdle();
        if (_viewModel is not null && IsVisible && State() != _drawn)
        {
            StateHasChanged();
        }
    }

    public override void Draw(IBuffer buffer)
    {
        if (_viewModel is null || _spinner is null || ViewSize.IsEmpty)
        {
            return;
        }
        _drawn = State();
        var inset = FrameInset;
        if (inset > 0)
        {
            DrawChrome(buffer);
        }
        var width = (int)ViewSize.Width - 2 * inset;
        var height = (int)ViewSize.Height - 2 * inset;
        var left = (int)AbsolutePosition.X + inset;
        var top = (int)AbsolutePosition.Y + inset;
        var background = IsFocused ? Color.Black : Color.Gray;

        void Write(int column, int row, string value, Color foreground)
        {
            var length = Math.Max(0, Math.Min(value.Length, width - column));
            if (length > 0)
            {
                buffer.Write(ZOrder, new Position(left + column, top + row), new Size(length, 1), new ConxelString(value[..length], foreground, background));
            }
        }

        var color = !Chat.IsAvailable ? Color.DarkYellow : IsFocused ? Color.Yellow : Color.DarkYellow;
        for (var row = 0; row < height; row++)
        {
            Write(0, row, new string(' ', width), color);
        }
        Write(0, 0, "AI", color);
        _micWidth = 0;

        if (!Chat.IsAvailable)
        {
            var room = Math.Max(0, width - ModelColumn);
            var reason = IsCollapsed ? " " + string.Format(UiText.Get("Ai.Unavailable", "unavailable: {0}"), Chat.ModelInfo) : $" [{Chat.ModelInfo}]";
            var withHints = reason + "  —  " + UiText.Get("Ai.Hints", "Ctrl+F2: details, Ctrl+B: terminal bar");
            var warning = IsCollapsed && withHints.Length <= room ? withHints : reason;
            Write(ModelColumn, 0, warning.Shrink(room) ?? string.Empty, color);
        }
        else
        {
            var model = " " + ModelBracket();
            Write(ModelColumn, 0, model, color);
            var column = ModelColumn + Math.Min(model.Length, Math.Max(0, width - ModelColumn));
            var mic = _speech is { IsAvailable: true } && width >= MinWidthForMicButton ? MicText() : string.Empty;
            var room = Math.Max(0, width - column - mic.Length);
            // The end of a long question stays in view: that is where the typing is.
            var typed = " " + _viewModel.AiInput;
            Write(column, 0, typed.Length > room ? typed[^room..] : typed, color);
            if (mic.Length > 0)
            {
                _micLeft = left + column + room;
                _micWidth = mic.Length;
                Write(column + room, 0, mic, _speech!.State == SpeechState.Recording ? Color.Red : color);
            }
            DrawAnswer(Write, width, height);
        }

        _spinner.IsActive = Chat.IsAvailable ? Chat.IsThinking : Chat.ModelInfo == AiChatModel.CheckingModelInfo;
        _spinner.Foreground = color;
        _spinner.Background = background;
        _spinner.Position = new Position(inset + 2, inset);
        _spinner.ViewSize = new Size(1, 1);
        _spinner.Draw(buffer);
    }

    private void DrawAnswer(Action<int, int, string, Color> write, int width, int height)
    {
        var answer = Chat.LastResponse;
        // A new answer, not the current one growing as it streams, starts at its top.
        if (!ReferenceEquals(_answerSeen, answer) && !answer.StartsWith(_answerSeen, StringComparison.Ordinal))
        {
            _scroll = 0;
        }
        _answerSeen = answer;
        var lines = answer.WrapWords(width);
        var rows = height - 1;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, lines.Count - rows));
        var below = lines.Count - _scroll - rows;
        for (var row = 1; row < height; row++)
        {
            var line = (_scroll + row - 1 < lines.Count ? lines[_scroll + row - 1] : string.Empty).PadRight(width);
            var hidden = row == height - 1 && below > 0 ? below : row == 1 && _scroll > 0 ? -_scroll : 0;
            if (hidden != 0)
            {
                var marker = hidden > 0 ? $" ↓ {hidden} more (PgDn) " : $" ↑ {-hidden} more (PgUp) ";
                line = marker.Length >= width ? marker[..width] : line[..(width - marker.Length)] + marker;
            }
            write(0, row, line, Color.Cyan);
        }
    }

    /// <summary>The keys of the question, while the bar has the focus; false for a key that is not the bar's.</summary>
    public async Task<bool> HandleAiKeyAsync(KeyEvent key)
    {
        if (_viewModel is null || !IsFocused || !Chat.IsAvailable || key.KeyPressType != KeyPressType.Down)
        {
            return false;
        }
        var handled = true;
        if (PasteHelper.IsClearKey(key))
        {
            _viewModel.AiInput = string.Empty;
        }
        else if (PasteHelper.IsDeleteWordKey(key))
        {
            _viewModel.AiInput = PasteHelper.DeleteLastWord(_viewModel.AiInput);
        }
        else if (PasteHelper.IsPasteKey(key))
        {
            PasteHelper.Paste(text => _viewModel.AiInput += PasteHelper.SingleLine(text), StateHasChanged);
        }
        else if (key.ConsoleKey == ConsoleKey.F1 && key.Alt)
        {
            _viewModel.Voice();
        }
        else if (key.Control || (key.Alt && key.KeyChar == '\0'))
        {
            handled = false;
        }
        else
        {
            switch (key.ConsoleKey)
            {
                case ConsoleKey.Enter:
                    if (_viewModel.AiInput.Trim() is "quit" or "exit")
                    {
                        _viewModel.AiInput = string.Empty;
                        await new iConsole.Commands.QuitCommand { Control = this }.RunAsync(null);
                    }
                    else
                    {
                        _viewModel.Ask();
                    }
                    break;
                case ConsoleKey.Escape:
                    handled = _viewModel.CancelAi();
                    break;
                case ConsoleKey.UpArrow:
                    _viewModel.AiHistory(-1);
                    break;
                case ConsoleKey.DownArrow:
                    _viewModel.AiHistory(1);
                    break;
                case ConsoleKey.Backspace:
                    _viewModel.AiInput = _viewModel.AiInput.Length > 0 ? _viewModel.AiInput[..^1] : string.Empty;
                    break;
                case ConsoleKey.PageUp:
                    _scroll -= FullHeight - 4;
                    break;
                case ConsoleKey.PageDown:
                    _scroll += FullHeight - 4;
                    break;
                default:
                    handled = !key.Alt && key.KeyChar != '\0' && !char.IsControl(key.KeyChar);
                    if (handled)
                    {
                        _viewModel.AiInput += key.KeyChar;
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

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var handled = await base.HandleMouseEventAsync(mouseEvent);
        if (mouseEvent.LeftClicked && mouseEvent.WheelDelta == 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            SetFocus();
            if (_micWidth > 0 && mouseEvent.Position.Y == AbsolutePosition.Y + FrameInset
                && mouseEvent.Position.X >= _micLeft && mouseEvent.Position.X < _micLeft + _micWidth)
            {
                _viewModel?.Voice();
            }
            return true;
        }
        return handled;
    }
}
