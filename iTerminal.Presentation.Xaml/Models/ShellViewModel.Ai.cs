using iTerminal.Application.AI;
using iTerminal.Application.Speech;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The AI bar under the panels, shown when a local model is available. Enter sends the question, Esc cancels the answer, PageUp and
/// PageDown scroll it, Up and Down step through earlier questions and Alt+F1 takes it from the microphone. The chat model is written
/// from background tasks, so it is read on the idle passes.
/// </summary>
public sealed partial class ShellViewModel
{
    private const int AiHistoryLimit = 50;
    private const int AiRecheckMilliseconds = 3000;

    private readonly AiChatModel _chat = new();
    private readonly List<string> _asked = [];
    private IAiChatService? _chatService;
    private ISpeechToTextService? _speech;
    private CancellationTokenSource? _answering;
    private string _aiInput = string.Empty;
    private int _aiAt = -1;
    private long _aiChecked;

    public AiChatModel Chat => _chat;

    public string AiInput { get => _aiInput; set => Set(ref _aiInput, value); }

    public void UseAi(IAiChatService? chat, ISpeechToTextService? speech)
    {
        _chatService = chat;
        _speech = speech;
        _aiChecked = 0;
        RecheckAi();
    }

    /// <summary>Asks again every few seconds while there is no model, so a server started after the application brings the bar up.</summary>
    public void RecheckAi()
    {
        if (_chatService is not { } chat || _chat.IsAvailable || (_aiChecked != 0 && Environment.TickCount64 - _aiChecked < AiRecheckMilliseconds))
        {
            return;
        }
        _aiChecked = Environment.TickCount64;
        _ = Task.Run(() => chat.CheckAvailabilityAsync(_chat));
    }

    public void Ask()
    {
        var question = AiInput.Trim();
        if (question.Length == 0 || _chat.IsThinking || _chatService is not { } service)
        {
            return;
        }
        if (_asked.Count == 0 || _asked[^1] != question)
        {
            _asked.Add(question);
        }
        if (_asked.Count > AiHistoryLimit)
        {
            _asked.RemoveAt(0);
        }
        _aiAt = -1;
        AiInput = string.Empty;
        _chat.Input = question;
        _chat.IsThinking = true;
        _answering?.Dispose();
        _answering = new CancellationTokenSource();
        var token = _answering.Token;
        _ = Task.Run(() => service.SendMessageAsync(_chat, token), token);
    }

    /// <summary>Esc: stops the answer being given, or clears the question; false when there was neither.</summary>
    public bool CancelAi()
    {
        if (_chat.IsThinking)
        {
            _answering?.Cancel();
            return true;
        }
        if (AiInput.Length == 0)
        {
            return false;
        }
        AiInput = string.Empty;
        return true;
    }

    public void AiHistory(int step)
    {
        if (_asked.Count == 0)
        {
            return;
        }
        _aiAt = _aiAt < 0 ? (step < 0 ? _asked.Count - 1 : -1) : _aiAt + step;
        _aiAt = _aiAt >= _asked.Count ? -1 : Math.Max(_aiAt, step < 0 ? 0 : -1);
        AiInput = _aiAt < 0 ? string.Empty : _asked[_aiAt];
    }

    public void Voice()
    {
        if (_speech is { IsAvailable: true } speech)
        {
            speech.Toggle();
        }
    }

    /// <summary>Puts what the microphone heard into the question.</summary>
    public void TickAi()
    {
        if (_speech?.TakeResult() is { } spoken && spoken.ReplaceLineEndings(" ").Trim() is { Length: > 0 } said)
        {
            AiInput = AiInput.Length == 0 ? said : $"{AiInput.TrimEnd()} {said}";
        }
    }
}
