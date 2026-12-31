using Microsoft.Extensions.AI;

namespace iTerminal.Application.AI;

/// <summary>Where the MCP servers and skill folders are kept.</summary>
public interface IAiExtensionsStore
{
    /// <summary>What is in effect: the person's own entries over those of <c>appSettings.json</c>.</summary>
    AiExtensionsConfig Read();

    /// <summary>Only what the person stored; empty when there is none or it cannot be read (see <see cref="IsCorrupt"/>).</summary>
    AiExtensionsConfig ReadUser();

    /// <summary>What <c>appSettings.json</c> gives.</summary>
    AiExtensionsConfig Defaults { get; }

    /// <summary>The entries of <c>appSettings.json</c> that were left out, one line each.</summary>
    IReadOnlyList<string> Problems { get; }

    /// <summary>True when something is stored that cannot be read, so that saving would replace it.</summary>
    bool IsCorrupt { get; }

    /// <summary>Stores the person's own entries.</summary>
    void Save(AiExtensionsConfig config);
}

/// <summary>An open connection to one MCP server. Disposing it closes it and stops the program it started.</summary>
public interface IAiMcpConnection : IAsyncDisposable
{
    IReadOnlyList<AITool> Tools { get; }
}

/// <summary>Opens MCP connections. The tests replace it, so that no program is started and nothing is sent.</summary>
public interface IAiMcpConnector
{
    Task<IAiMcpConnection> ConnectAsync(AiMcpServer server, string? token, CancellationToken cancellationToken);
}

/// <summary>
/// What one request gets: its tools and the text for the system prompt. The connections behind the tools
/// stay open until it is disposed, even when the configuration changes meanwhile.
/// </summary>
public sealed class AiExtensionsLease(IReadOnlyList<AITool> tools, string instructions, IReadOnlyList<string> problems, Action? release = null) : IDisposable
{
    private Action? _release = release;

    public IReadOnlyList<AITool> Tools { get; } = tools;

    public string Instructions { get; } = instructions;

    /// <summary>What could not be loaded or connected, one line each.</summary>
    public IReadOnlyList<string> Problems { get; } = problems;

    public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
}

/// <summary>A tool that was found, and whether the models are given it.</summary>
public sealed record AiToolInfo(string Key, string Name, string Description, string Source, bool Enabled, int Tokens = 0);

/// <summary>Every tool found, and what could not be asked for its tools.</summary>
public sealed record AiToolList(IReadOnlyList<AiToolInfo> Tools, IReadOnlyList<string> Problems);

/// <summary>The configured MCP servers, skills, agents and tool choices, ready for a request.</summary>
public interface IAiExtensions
{
    /// <summary>
    /// Connects what is configured and not yet connected. The lease's tools are all the tools the request gets: those of
    /// <paramref name="builtIn"/> that are on, then the skill, MCP and agent tools.
    /// </summary>
    Task<AiExtensionsLease> AcquireAsync(IReadOnlyList<AITool> builtIn, CancellationToken cancellationToken = default);

    /// <summary>Lists every tool there is, on or off; this connects the enabled MCP servers.</summary>
    Task<AiToolList> DiscoverAsync(IReadOnlyList<AITool> builtIn, CancellationToken cancellationToken = default);

    /// <summary>Closes, in the background, the connections of servers that were turned off, changed or removed.</summary>
    void Refresh();

    /// <summary>Connects one server afresh and says how many tools it offers, or why it did not connect.</summary>
    Task<string> TestAsync(AiMcpServer server, CancellationToken cancellationToken = default);
}
