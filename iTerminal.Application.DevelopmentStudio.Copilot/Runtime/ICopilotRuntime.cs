using iTerminal.Application.DevelopmentStudio.Copilot.Settings;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Runtime;

/// <summary>An action the agent wants to take that the user has to approve: its permission kind and a line describing it.</summary>
public sealed record CopilotApprovalRequest(string Kind, string Summary);

/// <summary>
/// Whether the runtime is signed in, who the user is, and the models it offers. <see cref="Message"/> says why when the runtime cannot start.
/// <see cref="IsEndpoint"/> is true when the model is served by an OpenAI-compatible endpoint, in which case <see cref="Login"/> is its URL.
/// </summary>
public sealed record CopilotRuntimeStatus(bool IsAuthenticated, string Login, string Message, IReadOnlyList<string> Models, bool IsEndpoint = false);

/// <summary>What a new session starts with: the folder it works in, the settings, and the question of approval for an action.</summary>
public sealed record CopilotSessionStart(string WorkingDirectory, CopilotOptions Options, Func<CopilotApprovalRequest, CancellationToken, Task<bool>> Approve);

/// <summary>
/// The Copilot agent runtime, as the studio uses it. The Copilot SDK implements it; the session manager and the chat are tested against a fake.
/// </summary>
public interface ICopilotRuntime : IAsyncDisposable
{
    /// <summary>The sign-in and the models, with the runtime started if it is not yet. A runtime that cannot start gives its reason in the status.</summary>
    Task<CopilotRuntimeStatus> GetStatusAsync(CopilotOptions options, CancellationToken cancellationToken = default);

    /// <summary>Starts a session that works in the given folder.</summary>
    Task<ICopilotRuntimeSession> StartSessionAsync(CopilotSessionStart start, CancellationToken cancellationToken = default);
}

/// <summary>An agent the session can work with: a custom agent from the agent folders, or one the runtime ships (a subagent).</summary>
/// <param name="Name">The name the agent is selected by.</param>
/// <param name="Description">What the agent is for; empty when it says nothing.</param>
/// <param name="IsSelected">Whether it is the agent the session is working as now.</param>
public sealed record CopilotAgentInfo(string Name, string Description, bool IsSelected);

/// <summary>One session of the runtime: a conversation with the agent in one folder.</summary>
public interface ICopilotRuntimeSession : IAsyncDisposable
{
    /// <summary>
    /// Sends the prompt and returns when the agent has finished its turn. Each reply goes to <paramref name="onMessage"/>, each tool
    /// activity (a tool, a skill, a subagent starting, finishing or failing) to <paramref name="onActivity"/>.
    /// </summary>
    Task SendAsync(string prompt, Action<string> onMessage, Action<string> onActivity, CancellationToken cancellationToken = default);

    /// <summary>Stops the turn in progress.</summary>
    Task AbortAsync(CancellationToken cancellationToken = default);

    /// <summary>The agents this session can select, the custom ones and the runtime's own.</summary>
    Task<IReadOnlyList<CopilotAgentInfo>> ListAgentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Makes the named agent the one the session works as, from the next turn; a null or empty name returns to the default agent.</summary>
    Task SelectAgentAsync(string? name, CancellationToken cancellationToken = default);

    /// <summary>Turns a skill on or off for this session, without a new session.</summary>
    Task SetSkillEnabledAsync(string name, bool enabled, CancellationToken cancellationToken = default);
}
