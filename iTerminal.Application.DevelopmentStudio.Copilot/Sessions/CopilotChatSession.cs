using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Sessions;

/// <summary>Who wrote a line of the transcript.</summary>
public enum CopilotRole
{
    User,
    Assistant,
    Activity,
    Error,
}

/// <summary>One line of the transcript: what was said or done, by whom.</summary>
public sealed record CopilotMessage(CopilotRole Role, string Text);

/// <summary>
/// A chat with the agent, working in its own folder (normally a git worktree the session created). The transcript grows while a turn
/// runs on a background task; <see cref="Version"/> moves with every change so the chat dialog redraws from its idle callback.
/// </summary>
public sealed class CopilotChatSession : IAsyncDisposable
{
    private readonly ICopilotRuntimeSession _runtime;
    private readonly object _gate = new();
    private readonly List<CopilotMessage> _transcript = [];
    private int _version;
    private bool _busy;
    private bool _closed;
    private bool _lastTurnFailed;

    internal CopilotChatSession(string id, string title, string workingDirectory, string? branch, bool isWorktree, ICopilotRuntimeSession runtime)
    {
        Id = id;
        Title = title;
        WorkingDirectory = workingDirectory;
        Branch = branch;
        IsWorktree = isWorktree;
        _runtime = runtime;
    }

    public string Id { get; }

    /// <summary>The name the chat is listed under: the branch of its worktree, or the folder name when it works in a plain folder.</summary>
    public string Title { get; }

    /// <summary>The folder the agent works in.</summary>
    public string WorkingDirectory { get; }

    /// <summary>The branch of the session's worktree; null when the session works in a plain folder.</summary>
    public string? Branch { get; }

    /// <summary>Whether the session works in a worktree of its own, rather than in the folder it was started from.</summary>
    public bool IsWorktree { get; }

    /// <summary>Whether a turn is running.</summary>
    public bool IsBusy
    {
        get { lock (_gate) return _busy; }
    }

    /// <summary>Whether the session has been closed; a closed session takes no more prompts.</summary>
    public bool IsClosed
    {
        get { lock (_gate) return _closed; }
    }

    /// <summary>Whether the last turn ended with a failure (the runtime's message is in the transcript as an error). A workflow stops on it.</summary>
    public bool LastTurnFailed
    {
        get { lock (_gate) return _lastTurnFailed; }
    }

    /// <summary>Moves with every change to the transcript or the state, so a view can tell that it must redraw.</summary>
    public int Version
    {
        get { lock (_gate) return _version; }
    }

    /// <summary>A copy of the transcript as it is now.</summary>
    public IReadOnlyList<CopilotMessage> Transcript
    {
        get { lock (_gate) return [.. _transcript]; }
    }

    /// <summary>
    /// Sends a prompt and waits for the agent's turn to end. A prompt sent while a turn runs, or to a closed session, is refused
    /// with false; the failure of the runtime is written to the transcript as an error, not thrown.
    /// </summary>
    public async Task<bool> SendAsync(string prompt, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_busy || _closed || string.IsNullOrWhiteSpace(prompt)) return false;
            _busy = true;
            _lastTurnFailed = false;
            Add(CopilotRole.User, prompt);
        }

        bool failed = false;
        try
        {
            await _runtime.SendAsync(prompt, text => Add(CopilotRole.Assistant, text), text => Add(CopilotRole.Activity, text), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            failed = true;
            Add(CopilotRole.Error, "Cancelled.");
        }
        catch (Exception exception)
        {
            failed = true;
            Add(CopilotRole.Error, exception.Message);
        }
        finally
        {
            lock (_gate)
            {
                _busy = false;
                _lastTurnFailed = failed;
            }
            Touch();
        }

        return true;
    }

    /// <summary>Writes a line the studio itself says (a command's answer, a workflow's step) into the transcript, without a turn.</summary>
    public void Note(CopilotRole role, string text) => Add(role, text);

    /// <summary>The agents this session can select. A session that has closed lists none.</summary>
    public async Task<IReadOnlyList<CopilotAgentInfo>> ListAgentsAsync(CancellationToken cancellationToken = default) =>
        IsClosed ? [] : await _runtime.ListAgentsAsync(cancellationToken);

    /// <summary>Selects the agent the session works as from its next turn; null or empty returns to the default agent.</summary>
    public async Task SelectAgentAsync(string? name, CancellationToken cancellationToken = default)
    {
        await _runtime.SelectAgentAsync(name, cancellationToken);
        Note(CopilotRole.Activity, string.IsNullOrWhiteSpace(name) ? "agent: default" : $"agent: {name.Trim()}");
    }

    /// <summary>Turns a skill on or off for this session.</summary>
    public Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default) =>
        _runtime.SetSkillEnabledAsync(name, enabled, cancellationToken);

    /// <summary>Stops the turn in progress, if any.</summary>
    public async Task AbortAsync(CancellationToken cancellationToken = default)
    {
        await _runtime.AbortAsync(cancellationToken);
    }

    /// <summary>Ends the session and its runtime session. The worktree is not removed: the explorer removes it.</summary>
    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_closed) return;
            _closed = true;
        }

        Touch();
        await _runtime.DisposeAsync();
    }

    private void Add(CopilotRole role, string text)
    {
        lock (_gate)
        {
            _transcript.Add(new CopilotMessage(role, text));
            _version++;
        }
    }

    private void Touch()
    {
        lock (_gate) _version++;
    }
}
