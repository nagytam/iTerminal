using iTerminal.Application.Services;
using iTerminal.Application.AI;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;
using iConsole.Localization;
using iTerminal.Application.DevelopmentStudio.Copilot.Permissions;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using Microsoft.Extensions.Options;

// PermissionDecision is marked experimental by the SDK; the permission answers are the one place the studio relies on it, so the warning is suppressed here only.
#pragma warning disable MCPSDK001

namespace iTerminal.Application.DevelopmentStudio.Copilot.Runtime;

/// <summary>
/// The Copilot SDK behind <see cref="ICopilotRuntime"/>. One client per CLI path is started on first use and kept until the runtime is
/// disposed, so a session that is still open keeps its client when the path changes for the sessions after it.
/// <para>
/// With the OpenAI-compatible provider the session's model is served by the endpoint the settings name (or the AI chat's), through the
/// SDK's provider setting; the CLI still runs the agent, but no GitHub account is needed. <paramref name="ai"/> and
/// <paramref name="passwords"/> supply the AI chat's endpoint and key for the blanks; without them the defaults apply.
/// </para>
/// </summary>
public sealed class SdkCopilotRuntime(IOptions<AiOptions>? ai = null, IPasswordManager? passwords = null) : ICopilotRuntime
{
    /// <summary>The command the studio starts when the settings name no CLI path.</summary>
    public const string DefaultCliCommand = "copilot";

    /// <summary>Sent when an endpoint needs no key: Ollama ignores it, but the SDK refuses to start a provider without one.</summary>
    private const string NoKeyPlaceholder = "no-api-key-configured";

    /// <summary>The name the endpoint is registered under in the session's providers; the session's default provider.</summary>
    private const string ProviderName = "studio";

    private readonly Dictionary<string, CopilotClient> _clients = [];
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly AiOptions _ai = ai?.Value ?? new AiOptions();

    public async Task<CopilotRuntimeStatus> GetStatusAsync(CopilotOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            CopilotClient client = await ClientAsync(options.CliPath, cancellationToken);
            OpenAiConnection? connection = OpenAiConnection.Resolve(options, _ai);
            if (connection is not null)
            {
                IReadOnlyList<string> endpointModels = await ListEndpointModelsAsync(connection, cancellationToken);
                return new CopilotRuntimeStatus(true, connection.BaseUrl, string.Empty, endpointModels, IsEndpoint: true);
            }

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
            return new CopilotRuntimeStatus(false, string.Empty, exception.Message, [], IsEndpoint: OpenAiConnection.Resolve(options, _ai) is not null);
        }
    }

    public async Task<ICopilotRuntimeSession> StartSessionAsync(CopilotSessionStart start, CancellationToken cancellationToken = default)
    {
        CopilotClient client = await ClientAsync(start.Options.CliPath, cancellationToken);
        OpenAiConnection? connection = OpenAiConnection.Resolve(start.Options, _ai);
        var config = new CreateSessionOptions
        {
            Model = connection?.Model ?? NullIfEmpty(start.Options.Model),
            WorkingDirectory = start.WorkingDirectory,
            Inference = new SessionInferenceOptions
            {
                ReasoningEffort = NullIfEmpty(start.Options.ReasoningEffort),
                // The endpoint is a named provider; the session's models are served by it, not by the GitHub account.
                Providers = connection is null ? null : [ToProviderConfig(connection, ApiKeyFor(connection))],
                DefaultProvider = connection is null ? null : ProviderName,
            },
            // The SDK refuses a default provider while the GitHub Copilot API is on, so the endpoint's sessions turn it off.
            GitHub = connection is null ? null : new SessionGitHubOptions { Capi = new() { Enabled = false } },
            // The skills the user turned off stay off; the default agent is the one new sessions work as, until the chat selects another.
            Skills = new SessionSkillOptions { Directories = [.. start.Options.SkillFolders], DisabledSkills = [.. start.Options.Disabled] },
            Agents = new SessionAgentOptions { Directories = [.. start.Options.AgentFolders], Selected = NullIfEmpty(start.Options.DefaultAgent) },
            Permissions = new SessionPermissionOptions
            {
                OnRequest = (request, _) => DecideAsync(request, start, cancellationToken),
            },
        };
        CopilotSession session = await client.CreateSessionAsync(config, cancellationToken);
        return new SdkCopilotRuntimeSession(session);
    }

    /// <summary>
    /// The SDK's provider for an OpenAI-compatible endpoint: the chat-completions wire format, the endpoint and the key. Public so the
    /// mapping is tested without a CLI.
    /// </summary>
    public static Microsoft.Copilot.NamedProviderConfig ToProviderConfig(OpenAiConnection connection, string? apiKey) => new()
    {
        Name = ProviderName,
        Type = "openai",
        WireApi = "chat-completions",
        BaseUrl = connection.BaseUrl,
        ApiKey = string.IsNullOrEmpty(apiKey) ? NoKeyPlaceholder : apiKey,
    };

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

    /// <summary>The key the endpoint takes: the environment variable named, then (for the AI chat's endpoint) the password store entry the AI chat uses.</summary>
    private string? ApiKeyFor(OpenAiConnection connection)
    {
        string? key = string.IsNullOrEmpty(connection.ApiKeyEnvVar) ? null : Environment.GetEnvironmentVariable(connection.ApiKeyEnvVar);
        if (string.IsNullOrEmpty(key) && connection.UsesAiChatKey && passwords is not null)
        {
            key = passwords.GetSecret(AiOptions.ApiKeyPasswordId);
        }

        return string.IsNullOrEmpty(key) ? null : key;
    }

    /// <summary>The models the endpoint lists (<c>GET {base}/models</c>); a failure to reach it throws, and the status shows the reason.</summary>
    private async Task<IReadOnlyList<string>> ListEndpointModelsAsync(OpenAiConnection connection, CancellationToken cancellationToken)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        using var request = new HttpRequestMessage(HttpMethod.Get, connection.BaseUrl.TrimEnd('/') + "/models");
        string? apiKey = ApiKeyFor(connection);
        if (!string.IsNullOrEmpty(apiKey)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty("data").EnumerateArray()
            .Select(model => model.GetProperty("id").GetString() ?? string.Empty)
            .Where(id => id.Length > 0)
            .ToList();
    }

    private async Task<CopilotClient> ClientAsync(string cliPath, CancellationToken cancellationToken)
    {
        string path = string.IsNullOrWhiteSpace(cliPath) ? DefaultCliCommand : cliPath.Trim();
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_clients.TryGetValue(path, out CopilotClient? existing)) return existing;

            // The CLI process starts in this folder. Left unset it inherits the app's current folder, which may have been removed
            // (a worktree the app was started in, or one the explorer deleted), and the spawn then fails. The home folder always exists.
            string runtimeFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!Directory.Exists(runtimeFolder)) runtimeFolder = AppContext.BaseDirectory;
            var client = new CopilotClient(new CopilotClientOptions
            {
                Mode = CopilotClientMode.CodingAgent,
                Runtime = RuntimeConnection.ForSpawnedStdio(path, [], null, runtimeFolder, null, null),
            });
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

    public async Task<IReadOnlyList<CopilotAgentInfo>> ListAgentsAsync(CancellationToken cancellationToken = default)
    {
        AgentList listed = await _session.Rpc.Agent.ListAsync(new SessionAgentListRequest { IncludeBuiltInAgents = true }, cancellationToken);
        AgentGetCurrentResult current = await _session.Rpc.Agent.GetCurrentAsync(cancellationToken);
        string? selected = current.Agent?.Name;
        return listed.Agents
            .Select(agent => new CopilotAgentInfo(agent.Name, agent.Description ?? string.Empty, agent.Name == selected))
            .OrderBy(agent => agent.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task SelectAgentAsync(string? name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name)) await _session.Rpc.Agent.DeselectAsync(cancellationToken);
        else await _session.Rpc.Agent.SelectAsync(name.Trim(), cancellationToken);
    }

    public async Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default)
    {
        if (enabled) await _session.Rpc.Skills.EnableAsync(name, cancellationToken);
        else await _session.Rpc.Skills.DisableAsync(name, cancellationToken);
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
        catch (Exception exception) when (exception is not OperationCanceledException && IsConnectionFailure(exception))
        {
            throw new InvalidOperationException(string.Format(UiText.Get("Copilot.ConnectionError", "Connection to the AI service failed: {0}"), exception.Message), exception);
        }
        finally
        {
            _idle = null;
            _onMessage = null;
            _onActivity = null;
        }
    }

    /// <summary>A transport failure: the connection to the runtime or the service went down, or the runtime's stream closed.</summary>
    private static bool IsConnectionFailure(Exception exception) =>
        exception is IOException or HttpRequestException or System.Net.Sockets.SocketException
        || exception.GetType().Name.Contains("ConnectionLost", StringComparison.Ordinal);

    public Task AbortAsync(CancellationToken cancellationToken = default) => _session.AbortAsync(cancellationToken);

    private static string SubagentName(string? displayName, string? name) =>
        string.IsNullOrWhiteSpace(displayName) ? name ?? "agent" : displayName;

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
            case SkillInvokedEvent skill:
                _onActivity?.Invoke($"skill {skill.Data.Name}");
                break;
            case SubagentStartedEvent started:
                _onActivity?.Invoke($"subagent {SubagentName(started.Data.AgentDisplayName, started.Data.AgentName)} started");
                break;
            case SubagentCompletedEvent completed:
                _onActivity?.Invoke($"subagent {SubagentName(completed.Data.AgentDisplayName, completed.Data.AgentName)} finished");
                break;
            case SubagentFailedEvent failed:
                _onActivity?.Invoke($"subagent {SubagentName(failed.Data.AgentDisplayName, failed.Data.AgentName)} failed: {failed.Data.Error}");
                break;
            case SessionErrorEvent error when error.Data.EligibleForAutoSwitch != true:
                // The service failed the turn: the turn ends here, or the wait for the idle event would never return.
                _idle?.TrySetException(new InvalidOperationException(string.Format(UiText.Get("Copilot.ServiceError", "The AI service reported an error: {0}"), error.Data.Message)));
                break;
            case SessionIdleEvent:
                _idle?.TrySetResult();
                break;
        }
    }
}

#pragma warning restore MCPSDK001
