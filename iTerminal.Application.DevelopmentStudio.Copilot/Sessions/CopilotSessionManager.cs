using iTerminal.Application.Services;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using iTerminal.Application.DevelopmentStudio.Copilot.Worktrees;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Sessions;

/// <summary>
/// The chat sessions of the studio, and the link between them and the worktrees. A new session creates its own worktree in the
/// repository the studio's folder is in (or works in the folder itself when there is none), so every chat has its own files.
/// <see cref="Version"/> moves with every change of the sessions, and the Explorer's worktree list reads it from its idle callback
/// to stay in step: a worktree the Explorer removes closes its session here, and a session created here shows up there.
/// </summary>
public sealed class CopilotSessionManager(ICopilotRuntime runtime, IGitWorktreeService worktrees, ISettingsService settings) : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly List<CopilotChatSession> _sessions = [];
    private int _version;

    /// <summary>
    /// Answers the approval questions of the agent: the chat dialog sets it while it is open and shows the question in its footer.
    /// Without one, a question that needs the user is refused.
    /// </summary>
    public Func<CopilotApprovalRequest, CancellationToken, Task<bool>>? ApprovalHandler { get; set; }

    /// <summary>Moves with every change of the sessions or their state.</summary>
    public int Version
    {
        get { lock (_gate) return _version; }
    }

    /// <summary>A copy of the open sessions, oldest first.</summary>
    public IReadOnlyList<CopilotChatSession> Sessions
    {
        get { lock (_gate) return [.. _sessions]; }
    }

    /// <summary>The open session working in the worktree at this path, or null when none does.</summary>
    public CopilotChatSession? SessionAtWorktree(string worktreePath)
    {
        string wanted = NormalizePath(worktreePath);
        lock (_gate) return _sessions.FirstOrDefault(session => NormalizePath(session.WorkingDirectory) == wanted);
    }

    /// <summary>
    /// Starts a session. In a git repository it creates a worktree first, on a new branch, and the session works there; outside a
    /// repository the session works in the folder itself. A worktree git cannot create fails the call, and no session is started.
    /// </summary>
    public async Task<CopilotChatSession> NewSessionAsync(string folder, CancellationToken cancellationToken = default)
    {
        string? root = await worktrees.FindRepositoryRootAsync(folder, cancellationToken);
        if (root is null) return await StartAsync(folder, branch: null, isWorktree: false, cancellationToken);

        GitWorktree worktree = await worktrees.AddAsync(root, NewWorktreeName(), cancellationToken);
        return await StartAsync(worktree.WorktreePath, worktree.Branch, isWorktree: true, cancellationToken);
    }

    /// <summary>
    /// Opens a session in a worktree that already exists, as the Worktrees explorer does on Enter: the session already working there,
    /// if one is open, or a new session in that worktree.
    /// </summary>
    public async Task<CopilotChatSession> OpenAtWorktreeAsync(GitWorktree worktree, CancellationToken cancellationToken = default)
    {
        CopilotChatSession? existing = SessionAtWorktree(worktree.WorktreePath);
        if (existing is not null) return existing;
        return await StartAsync(worktree.WorktreePath, worktree.Branch, isWorktree: true, cancellationToken);
    }

    private async Task<CopilotChatSession> StartAsync(string workingDirectory, string? branch, bool isWorktree, CancellationToken cancellationToken)
    {
        CopilotOptions options = CopilotSettings.Read(settings);
        ICopilotRuntimeSession runtimeSession = await runtime.StartSessionAsync(new CopilotSessionStart(workingDirectory, options, Approve), cancellationToken);
        var session = new CopilotChatSession(
            Guid.NewGuid().ToString("N"),
            branch ?? Path.GetFileName(workingDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
            workingDirectory,
            branch,
            isWorktree,
            runtimeSession);
        lock (_gate)
        {
            _sessions.Add(session);
            _version++;
        }

        return session;
    }

    /// <summary>Closes a session; its worktree stays on disk.</summary>
    public async Task CloseAsync(CopilotChatSession session)
    {
        lock (_gate)
        {
            if (!_sessions.Remove(session)) return;
            _version++;
        }

        await session.DisposeAsync();
    }

    /// <summary>
    /// Turns a skill on or off: the setting is stored for the sessions that start after it, and each open session is told at once.
    /// A session the runtime cannot tell writes the failure into its transcript, and the others are still told.
    /// </summary>
    public async Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default)
    {
        List<string> disabled = [.. CopilotSettings.Read(settings).Disabled.Where(item => !item.Equals(name, StringComparison.OrdinalIgnoreCase))];
        if (!enabled) disabled.Add(name);
        CopilotSettings.WriteDisabledSkills(settings, disabled);

        foreach (CopilotChatSession session in Sessions.Where(session => !session.IsClosed))
        {
            try
            {
                await session.SetSkillEnabledAsync(name, enabled, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                session.Note(CopilotRole.Error, $"skill {name}: {exception.Message}");
            }
        }
    }

    /// <summary>Closes the sessions working in a worktree the explorer has removed, so no session is left on a folder that is gone.</summary>
    public async Task WorktreeRemovedAsync(string worktreePath)
    {
        string wanted = NormalizePath(worktreePath);
        List<CopilotChatSession> closing;
        lock (_gate) closing = _sessions.Where(session => NormalizePath(session.WorkingDirectory) == wanted).ToList();
        foreach (CopilotChatSession session in closing) await CloseAsync(session);
    }

    public async ValueTask DisposeAsync()
    {
        List<CopilotChatSession> all;
        lock (_gate) all = [.. _sessions];
        foreach (CopilotChatSession session in all) await CloseAsync(session);
        await runtime.DisposeAsync();
    }

    /// <summary>Answers one approval question: reads are approved and the rest follow the mode, with the user asked through <see cref="ApprovalHandler"/>.</summary>
    private async Task<bool> Approve(CopilotApprovalRequest request, CancellationToken cancellationToken)
    {
        Func<CopilotApprovalRequest, CancellationToken, Task<bool>>? handler = ApprovalHandler;
        return handler is not null && await handler(request, cancellationToken);
    }

    /// <summary>A worktree name no existing branch or folder can clash with: the time to the second and a short random part.</summary>
    internal static string NewWorktreeName() =>
        $"chat-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}";

    private static string NormalizePath(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
