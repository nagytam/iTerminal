using Microsoft.Extensions.AI;

namespace iTerminal.Application.AI;

/// <summary>Where the MCP servers and skill folders are kept.</summary>
public interface IAiExtensionsStore
{
    /// <summary>The stored configuration; empty when there is none or it cannot be read (see <see cref="IsCorrupt"/>).</summary>
    AiExtensionsConfig Read();

    /// <summary>True when something is stored that cannot be read, so that saving would replace it.</summary>
    bool IsCorrupt { get; }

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
/// What the extensions add to one request: the tools and the text for the system prompt. The connections behind the tools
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

/// <summary>The configured MCP servers and skills, ready for a request.</summary>
public interface IAiExtensions
{
    /// <summary>Connects what is configured and not yet connected. <paramref name="reservedNames"/> are tool names already taken.</summary>
    Task<AiExtensionsLease> AcquireAsync(IEnumerable<string> reservedNames, CancellationToken cancellationToken = default);

    /// <summary>Closes, in the background, the connections of servers that were turned off, changed or removed.</summary>
    void Refresh();

    /// <summary>Connects one server afresh and says how many tools it offers, or why it did not connect.</summary>
    Task<string> TestAsync(AiMcpServer server, CancellationToken cancellationToken = default);
}
