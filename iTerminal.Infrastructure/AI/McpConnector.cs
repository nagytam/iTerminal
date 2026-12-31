using Microsoft.Extensions.AI;
using TNagy.AIRuntime.Mcp;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>MCP connections through TNagy.AIRuntime.</summary>
public sealed class McpConnector : IAiMcpConnector
{
    public async Task<IAiMcpConnection> ConnectAsync(AiMcpServer server, string? token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(server);
        McpServerOptions options;
        if (server.Transport == AiMcpTransport.Stdio)
        {
            options = McpServerOptions.Stdio(server.Name, ExpandHome(server.Command), SplitArguments(server.Arguments));
            if (!string.IsNullOrWhiteSpace(server.WorkingDirectory))
            {
                options.WithWorkingDirectory(ExpandHome(server.WorkingDirectory));
            }
        }
        else
        {
            options = McpServerOptions.Http(server.Name, new Uri(server.Url));
            if (!string.IsNullOrEmpty(token))
            {
                options.WithHeaders(new Dictionary<string, string> { ["Authorization"] = "Bearer " + token });
            }
        }

        return new Connection(await McpToolSet.ConnectAsync([options], cancellationToken: cancellationToken));
    }

    /// <summary>A leading <c>~</c> is the user's home folder, as in a shell; no shell reads these paths.</summary>
    internal static string ExpandHome(string path) =>
        path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal)
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + path[1..]
            : path;

    /// <summary>Splits a line of arguments at blanks; single or double quotes keep blanks inside one argument.</summary>
    internal static string[] SplitArguments(string line)
    {
        var arguments = new List<string>();
        var current = new System.Text.StringBuilder();
        char quote = '\0';
        bool started = false;
        foreach (char c in line)
        {
            if (quote != '\0')
            {
                if (c == quote) quote = '\0';
                else current.Append(c);
            }
            else if (c is '"' or '\'')
            {
                quote = c;
                started = true;
            }
            else if (char.IsWhiteSpace(c))
            {
                if (started) arguments.Add(current.ToString());
                current.Clear();
                started = false;
            }
            else
            {
                current.Append(c);
                started = true;
            }
        }

        if (started) arguments.Add(current.ToString());
        return [.. arguments];
    }

    private sealed class Connection(McpToolSet set) : IAiMcpConnection
    {
        public IReadOnlyList<AITool> Tools => set.Tools;

        public ValueTask DisposeAsync() => set.DisposeAsync();
    }
}
