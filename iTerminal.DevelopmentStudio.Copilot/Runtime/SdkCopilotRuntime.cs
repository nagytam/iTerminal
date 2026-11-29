using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using iTerminal.DevelopmentStudio.Copilot.Permissions;
using iTerminal.DevelopmentStudio.Copilot.Settings;

// PermissionDecision is marked experimental by the SDK; the permission answers are the one place the studio relies on it, so the warning is suppressed here only.
#pragma warning disable GHCP001

namespace iTerminal.DevelopmentStudio.Copilot.Runtime;

/// <summary>
/// The Copilot SDK behind <see cref="ICopilotRuntime"/>. One client per CLI path is started on first use and kept until the runtime is
/// disposed, so a session that is still open keeps its client when the path changes for the sessions after it.
/// </summary>
public sealed class SdkCopilotRuntime : ICopilotRuntime
{
    /// <summary>The command the studio starts when the settings name no CLI path.</summary>
    public const string DefaultCliCommand = "copilot";

    private readonly Dictionary<string, CopilotClient> _clients = [];
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<CopilotRuntimeStatus> GetStatusAsync(CopilotOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            CopilotClient client = await ClientAsync(options.CliPath, cancellationToken);
            GetAuthStatusResponse auth = await client.GetAuthStatusAsync(cancellationToken);
            IReadOnlyList<string> models = (await client.ListModelsAsync(cancellationToken)).Select(model => model.Id).ToList();
            return new CopilotRuntimeStatus(auth.IsAuthenticated, auth.Login ?? string.Empty, auth.StatusMessage ?? string.Empty, models);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new CopilotRuntimeStatus(false, string.Empty, exception.Message, []);
        }
    }

    public async Task<ICopilotRuntimeSession> StartSessionAsync(CopilotSessionStart start, CancellationToken cancellationToken = default)
    {
        CopilotClient client = await ClientAsync(start.Options.CliPath, cancellationToken);
        var config = new SessionConfig
        {
            Model = NullIfEmpty(start.Options.Model),
            ReasoningEffort = NullIfEmpty(start.Options.ReasoningEffort),
            WorkingDirectory = start.WorkingDirectory,
            SkillDirectories = [.. start.Options.SkillFolders],
            AgentDirectories = [.. start.Options.AgentFolders],
            OnPermissionRequest = (request, _) => DecideAsync(request, start, cancellationToken),
        };
        CopilotSession session = await client.CreateSessionAsync(config, cancellationToken);
        return new SdkCopilotRuntimeSession(session);
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            foreach (CopilotClient client in _clients.Values) await client.DisposeAsync();
            _clients.Clear();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<CopilotClient> ClientAsync(string cliPath, CancellationToken cancellationToken)
    {
        string path = string.IsNullOrWhiteSpace(cliPath) ? DefaultCliCommand : cliPath.Trim();
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_clients.TryGetValue(path, out CopilotClient? existing)) return existing;

            var client = new CopilotClient(new CopilotClientOptions { Connection = RuntimeConnection.ForStdio(path) });
            await client.StartAsync(cancellationToken);
            _clients[path] = client;
            return client;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Answers a permission request by the policy: a read is approved, and the rest follow the approval mode, asking the user
    /// through the session's question when the mode asks. A refusal is returned to the agent, which then carries on without it.
    /// </summary>
    private static async Task<PermissionDecision> DecideAsync(PermissionRequest request, CopilotSessionStart start, CancellationToken cancellationToken)
    {
        string kind = request.Kind;
        CopilotPermissionDecision decision = CopilotPermissionPolicy.Decide(kind, start.Options.ApprovalMode);
        bool approved = decision == CopilotPermissionDecision.Approve
            || (decision == CopilotPermissionDecision.Ask && await start.Approve(new CopilotApprovalRequest(kind, Summarize(request)), cancellationToken));
        return approved
            ? PermissionDecision.ApproveOnce()
            : PermissionDecision.Reject("Refused by the studio: the user did not approve this action.");
    }

    /// <summary>The line the approval question shows: the command, the file, the address or the tool that the request is about.</summary>
    internal static string Summarize(PermissionRequest request) => request switch
    {
        PermissionRequestShell shell => shell.FullCommandText,
        PermissionRequestWrite write => write.FileName,
        PermissionRequestRead read => read.Path,
        PermissionRequestUrl url => url.Url,
        PermissionRequestMcp mcp => $"{mcp.ServerName}: {mcp.ToolName}",
        _ => request.Kind,
    };

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}

/// <summary>An SDK session behind <see cref="ICopilotRuntimeSession"/>: its replies and its tool activity arrive as events, and a turn ends at the idle event.</summary>
internal sealed class SdkCopilotRuntimeSession : ICopilotRuntimeSession
{
    private readonly CopilotSession _session;
    private readonly IDisposable _subscription;
    private TaskCompletionSource? _idle;
    private Action<string>? _onMessage;
    private Action<string>? _onActivity;

    internal SdkCopilotRuntimeSession(CopilotSession session)
    {
        _session = session;
        _subscription = session.On<SessionEvent>(OnEvent);
    }

    public async Task SendAsync(string prompt, Action<string> onMessage, Action<string> onActivity, CancellationToken cancellationToken = default)
    {
        var idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _onMessage = onMessage;
        _onActivity = onActivity;
        _idle = idle;
        try
        {
            await _session.SendAsync(new MessageOptions { Prompt = prompt }, cancellationToken);
            await idle.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            _idle = null;
            _onMessage = null;
            _onActivity = null;
        }
    }

    public Task AbortAsync(CancellationToken cancellationToken = default) => _session.AbortAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        _subscription.Dispose();
        await _session.DisposeAsync();
    }

    private void OnEvent(SessionEvent evt)
    {
        switch (evt)
        {
            case AssistantMessageEvent message:
                _onMessage?.Invoke(message.Data.Content);
                break;
            case ToolExecutionStartEvent tool:
                _onActivity?.Invoke(tool.Data.ToolName);
                break;
            case SessionIdleEvent:
                _idle?.TrySetResult();
                break;
        }
    }
}

#pragma warning restore GHCP001
