using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>
/// The Copilot chat of a folder: one session, its transcript, and a y/n for each thing the agent asks to do. In a git repository a new
/// session works in a worktree of its own.
/// </summary>
public sealed class CopilotModel : ObservableModel, IDisposable
{
    public const string Footer = "Enter send  Esc stop/close  PgUp/PgDn scroll";

    private readonly CopilotSessionManager _sessions;
    private readonly string _folder;
    private IReadOnlyList<string> _shown = [];
    private string _prompt = string.Empty;
    private string _status = "Ask Copilot about this folder.";
    private CopilotChatSession? _session;
    private Task? _sending;
    private (CopilotApprovalRequest Request, TaskCompletionSource<bool> Answer)? _asked;
    private int _back;

    public CopilotModel(CopilotSessionManager sessions, string folder)
    {
        _sessions = sessions;
        _folder = folder;
        // A session outlives the page: reopening it shows the same conversation.
        _session = sessions.Sessions.LastOrDefault(session => !session.IsClosed);
        _sessions.ApprovalHandler = ApproveAsync;
    }

    public string Prompt { get => _prompt; set => Set(ref _prompt, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    public IReadOnlyList<string> Lines
    {
        get => _shown;
        private set
        {
            _shown = value;
            OnPropertyChanged(nameof(Lines));
        }
    }

    public bool IsAsking => _asked is not null;

    public bool IsBusy => _sending is { IsCompleted: false };

    public void Send()
    {
        var prompt = Prompt.Trim();
        if (prompt.Length == 0 || IsBusy)
        {
            return;
        }
        Prompt = string.Empty;
        _back = 0;
        Status = "Copilot is working…";
        _sending = Task.Run(async () =>
        {
            _session ??= await _sessions.NewSessionAsync(_folder);
            await _session.SendAsync(prompt);
        });
    }

    public void Answer(bool yes)
    {
        var asked = _asked;
        _asked = null;
        asked?.Answer.TrySetResult(yes);
        Status = yes ? "Allowed." : "Refused.";
    }

    public void Stop()
    {
        if (IsAsking)
        {
            Answer(false);
        }
        if (_session is { } session)
        {
            _ = Task.Run(() => session.AbortAsync());
        }
    }

    public void Scroll(int lines) => _back = Math.Max(0, _back + lines);

    public void Tick(int width, int height)
    {
        if (_asked is { } asked)
        {
            Status = $"Allow {asked.Request.Kind}: {asked.Request.Summary}? (y/n)";
        }
        else if (_sending is { IsCompleted: true } sent)
        {
            _sending = null;
            Status = sent.IsCompletedSuccessfully ? "Done." : sent.Exception?.GetBaseException().Message ?? "Cancelled.";
        }
        List<string> lines = [];
        foreach (var message in _session?.Transcript ?? [])
        {
            var text = $"{message.Role}: {message.Text}";
            foreach (var part in text.ReplaceLineEndings("\n").Split('\n'))
            {
                var at = 0;
                do
                {
                    lines.Add(part.Substring(at, Math.Min(Math.Max(1, width), part.Length - at)));
                    at += Math.Max(1, width);
                }
                while (at < part.Length);
            }
        }
        _back = Math.Min(_back, Math.Max(0, lines.Count - height));
        var shown = lines.SkipLast(_back).TakeLast(Math.Max(1, height)).ToList();
        if (!shown.SequenceEqual(Lines))
        {
            Lines = shown;
        }
    }

    public void Dispose()
    {
        _asked?.Answer.TrySetResult(false);
        _asked = null;
        _sessions.ApprovalHandler = null;
    }

    private async Task<bool> ApproveAsync(CopilotApprovalRequest request, CancellationToken cancellationToken)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _asked = (request, answer);
        await using var registration = cancellationToken.Register(() => answer.TrySetResult(false));
        return await answer.Task;
    }
}
