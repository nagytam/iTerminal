using iTerminal.Application.Services;
using System.Collections.Concurrent;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.DevelopmentStudio.Copilot.Catalog;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Sessions;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// The Copilot chat of the studio, as a view of the Source panel: the transcript, the footer and the prompt line. Each chat session
/// works in its own git worktree, created when the session starts. The sessions outlive the view: hiding it (the panel shows the
/// editor) leaves them running, and the agent's questions are answered by the studio's keys while the question is open.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Enter sends the prompt; a prompt is refused while the agent is still answering the previous one (Ctrl+X stops the turn).</item>
/// <item>Ctrl+N starts a session in a new worktree; Ctrl+Left and Ctrl+Right change session; Ctrl+W closes the session (its worktree stays
/// on disk, for the Worktrees explorer to remove); Ctrl+K lists the skills and custom agents the settings point at.</item>
/// <item>An action that changes something, runs a command or reaches the network waits for y or n in the footer, unless the approval
/// mode refuses it. The studio attaches the approval handler while it is open (<see cref="AttachApprovals"/>).</item>
/// <item>The worker tasks never touch the controls: they queue their result (<see cref="Post"/>), and <see cref="OnIdle"/> applies it.</item>
/// </list>
/// </remarks>
internal sealed class StudioCopilotView : Control
{
    private readonly CopilotSessionManager _sessions;
    private readonly ISettingsService _settings;
    private readonly Func<string> _folder;
    private readonly TextBox _input;
    private readonly LogView _transcript;
    private readonly Label _footer;
    private readonly ConcurrentQueue<Action> _posted = new();
    private readonly object _gate = new();

    private CopilotChatSession? _current;
    private CopilotChatSession? _shownSession;
    private int _shownVersion = -1;
    private bool _creating;
    private string _status = string.Empty;
    private CopilotApprovalRequest? _question;
    private TaskCompletionSource<bool>? _answer;

    /// <param name="sessions">The studio's chat sessions.</param>
    /// <param name="settings">The Copilot settings, read when the skills and agents are listed.</param>
    /// <param name="folder">The folder the studio works in, read when a session is created: its worktree is made in the repository it is in.</param>
    public StudioCopilotView(CopilotSessionManager sessions, ISettingsService settings, IBeepService beepService, IDateTimeProviderService dateTimeProviderService, Func<string> folder, IThemeService themeService)
        : base(themeService)
    {
        _sessions = sessions;
        _settings = settings;
        _folder = folder;
        CanFocus = false;
        // The prompt takes text only once a session is shown: OnIdle enables it.
        _input = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true, IsEnabled = false };
        _transcript = new LogView(themeService);
        _footer = new Label(string.Empty, themeService);
        // The prompt line is added first: the view passes the focus to the first focusable control it holds.
        AddControl(_input);
        AddControl(_transcript);
        AddControl(_footer);
    }

    /// <summary>Whether the agent's question is open: the studio then sends every key to the view, so the answer is y or n.</summary>
    public bool AwaitingAnswer
    {
        get
        {
            lock (_gate) return _question is not null;
        }
    }

    /// <summary>
    /// Shows the session given, or else the one the view showed last, or the last session open. With <paramref name="createIfNone"/>
    /// a session is started in a new worktree when there is none: the Y key asks for the chat, so it may start one.
    /// </summary>
    public void Activate(CopilotChatSession? session, bool createIfNone)
    {
        _current = session ?? _current ?? _sessions.Sessions.LastOrDefault();
        if (_current is null && createIfNone) _ = CreateSession();
        else SetStatus(string.Empty);
    }

    /// <summary>The studio is open: the agent's questions are asked in the view's footer.</summary>
    public void AttachApprovals() => _sessions.ApprovalHandler = AskApprovalAsync;

    /// <summary>The studio closes: a question still open is refused, and the sessions run on without a view to ask.</summary>
    public void DetachApprovals()
    {
        _sessions.ApprovalHandler = null;
        lock (_gate) _answer?.TrySetResult(false);
    }

    public override void OnIdle()
    {
        RunPosted();
        CopilotChatSession? current = _current;
        if (current is not null && (!ReferenceEquals(current, _shownSession) || current.Version != _shownVersion))
        {
            ShowTranscript(current);
        }

        bool hasSession = current is not null;
        if (_input.IsEnabled != hasSession) _input.IsEnabled = hasSession;
        _footer.Text = FooterText(current);
        base.OnIdle();
    }

    public override void OnInitializeLayout()
    {
        long width = ViewSize.Width;
        long height = ViewSize.Height;
        _transcript.Position = new Position(0, 0);
        _transcript.ViewSize = new Size(width, Math.Max(0, height - 2));
        _footer.Position = new Position(0, Math.Max(0, height - 2));
        _footer.ViewSize = new Size(width, Math.Min(1, height));
        _input.Position = new Position(0, Math.Max(0, height - 1));
        _input.ViewSize = new Size(width, Math.Min(1, height));
        base.OnInitializeLayout();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", UiText.Get("Copilot.HintSend", "Send the prompt"));
        yield return ("Ctrl+N", UiText.Get("Copilot.HintNew", "New session, in a new worktree"));
        yield return ("Ctrl+Left/Right", UiText.Get("Copilot.HintSwitch", "Previous or next session"));
        yield return ("Ctrl+X", UiText.Get("Copilot.HintStop", "Stop the answer"));
        yield return ("Ctrl+W", UiText.Get("Copilot.HintClose", "Close the session"));
        yield return ("Ctrl+K", UiText.Get("Copilot.HintDefinitions", "List the skills and custom agents"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        TaskCompletionSource<bool>? pending;
        lock (_gate) pending = _answer;
        if (pending is not null && _question is not null)
        {
            if (char.ToUpperInvariant(keyEvent.KeyChar) == 'Y' && !keyEvent.Alt && !keyEvent.Control) pending.TrySetResult(true);
            else if (char.ToUpperInvariant(keyEvent.KeyChar) == 'N' && !keyEvent.Alt && !keyEvent.Control) pending.TrySetResult(false);
            return true;
        }

        if (keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N:
                    await CreateSession();
                    return true;
                case ConsoleKey.RightArrow:
                    SwitchSession(1);
                    return true;
                case ConsoleKey.LeftArrow:
                    SwitchSession(-1);
                    return true;
                case ConsoleKey.X:
                    if (_current is { } running) _ = running.AbortAsync();
                    return true;
                case ConsoleKey.W:
                    CloseCurrent();
                    return true;
                case ConsoleKey.K:
                    ListDefinitions();
                    return true;
            }
        }
        else if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift)
        {
            Send();
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private void Send()
    {
        CopilotChatSession? session = _current;
        if (session is null) return;
        string prompt = _input.Text.Trim();
        if (prompt.Length == 0) return;
        if (session.IsBusy)
        {
            SetStatus(UiText.Get("Copilot.Busy", "The agent is still answering; Ctrl+X stops it."));
            return;
        }

        _input.Text = string.Empty;
        _ = session.SendAsync(prompt);
    }

    private Task CreateSession()
    {
        if (_creating) return Task.CompletedTask;
        _creating = true;
        SetStatus(UiText.Get("Copilot.CreatingWorktree", "Creating the session's worktree..."));
        return CreateSessionAsync();
    }

    private async Task CreateSessionAsync()
    {
        try
        {
            CopilotChatSession session = await _sessions.NewSessionAsync(_folder());
            Post(() =>
            {
                _creating = false;
                _current = session;
                SetStatus(string.Format(UiText.Get("Copilot.SessionStarted", "Session in {0}."), session.WorkingDirectory));
            });
        }
        catch (Exception exception)
        {
            Post(() =>
            {
                _creating = false;
                SetStatus(exception.Message);
            });
        }
    }

    private void SwitchSession(int step)
    {
        IReadOnlyList<CopilotChatSession> all = _sessions.Sessions;
        if (all.Count == 0) return;
        int index = _current is null ? -1 : all.ToList().IndexOf(_current);
        _current = all[(index + step + all.Count) % all.Count];
    }

    private void CloseCurrent()
    {
        CopilotChatSession? session = _current;
        if (session is null) return;
        _current = _sessions.Sessions.FirstOrDefault(other => !ReferenceEquals(other, session));
        _ = _sessions.CloseAsync(session);
    }

    private void ListDefinitions()
    {
        CopilotOptions options = CopilotSettings.Read(_settings);
        // The folders are read off the UI thread; the result is queued and shown by OnIdle.
        _ = Task.Run(() => (Skills: CopilotCatalog.Skills(options.SkillFolders), Agents: CopilotCatalog.Agents(options.AgentFolders)))
            .ContinueWith(task => Post(() => ShowDefinitions(task.Result.Skills, task.Result.Agents)), TaskScheduler.Default);
    }

    private void ShowDefinitions(IReadOnlyList<CopilotDefinition> skills, IReadOnlyList<CopilotDefinition> agents)
    {
        _transcript.Append(UiText.Get("Copilot.SkillsHeading", "Skills"), LogEntryLevel.Info);
        foreach (CopilotDefinition skill in skills) _transcript.Append($"  {skill.Name}  {skill.Description}".TrimEnd(), LogEntryLevel.Info);
        if (skills.Count == 0) _transcript.Append("  " + UiText.Get("Copilot.NoneFound", "none in the folders the settings name"), LogEntryLevel.Info);
        _transcript.Append(UiText.Get("Copilot.AgentsHeading", "Custom agents"), LogEntryLevel.Info);
        foreach (CopilotDefinition agent in agents) _transcript.Append($"  {agent.Name}  {agent.Description}".TrimEnd(), LogEntryLevel.Info);
        if (agents.Count == 0) _transcript.Append("  " + UiText.Get("Copilot.NoneFound", "none in the folders the settings name"), LogEntryLevel.Info);
    }

    /// <summary>The approval question of the session: shown in the footer, answered by y or n. One question is open at a time; a second one is refused.</summary>
    private Task<bool> AskApprovalAsync(CopilotApprovalRequest request, CancellationToken cancellationToken)
    {
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (_answer is not null) return Task.FromResult(false);
            _answer = answer;
            _question = request;
        }

        cancellationToken.Register(() => answer.TrySetResult(false));
        Post(() => SetStatus(string.Format(UiText.Get("Copilot.ApprovalQuestion", "Allow {0}: {1}? y/n"), request.Kind, request.Summary)));
        return ClearAfterAsync(answer);
    }

    private async Task<bool> ClearAfterAsync(TaskCompletionSource<bool> answer)
    {
        bool result = await answer.Task;
        lock (_gate)
        {
            if (ReferenceEquals(_answer, answer))
            {
                _answer = null;
                _question = null;
            }
        }

        Post(() => SetStatus(string.Empty));
        return result;
    }

    private void ShowTranscript(CopilotChatSession session)
    {
        _transcript.Clear();
        IReadOnlyList<CopilotMessage> messages = session.Transcript;
        foreach (CopilotMessage message in messages)
        {
            (string text, LogEntryLevel level) = message.Role switch
            {
                CopilotRole.User => (UiText.Get("Copilot.You", "You: ") + message.Text, LogEntryLevel.Info),
                CopilotRole.Assistant => (UiText.Get("Copilot.Agent", "Copilot: ") + message.Text, LogEntryLevel.Info),
                CopilotRole.Activity => ("  " + message.Text, LogEntryLevel.Debug),
                _ => (UiText.Get("Copilot.Error", "Error: ") + message.Text, LogEntryLevel.Error),
            };
            _transcript.Append(text, level);
        }

        _shownSession = session;
        _shownVersion = session.Version;
    }

    private string FooterText(CopilotChatSession? session)
    {
        if (_status.Length > 0) return _status;
        if (session is null) return UiText.Get("Copilot.NoSession", "No session: Ctrl+N starts one.");
        string state = session.IsBusy ? UiText.Get("Copilot.Answering", "answering") : UiText.Get("Copilot.Idle", "ready");
        return $"{session.Title}  ({state})  {session.WorkingDirectory}";
    }

    private void SetStatus(string text) => _status = text;

    /// <summary>Queues work for the UI thread: <see cref="OnIdle"/> runs it.</summary>
    private void Post(Action action) => _posted.Enqueue(action);

    private void RunPosted()
    {
        while (_posted.TryDequeue(out Action? action)) action();
    }
}
