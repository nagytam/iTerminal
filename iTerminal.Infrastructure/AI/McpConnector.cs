using Microsoft.Extensions.AI;
using TNagy.AIRuntime.Mcp;
using iConsole.Localization;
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
            options = McpServerOptions.Stdio(
                server.Name, FindProgram(AiPaths.ExpandHome(server.Command), Environment.GetEnvironmentVariable("PATH")), SplitArguments(server.Arguments));
            // Never the folder being browsed, which is what a child process would inherit.
            options.WithWorkingDirectory(string.IsNullOrWhiteSpace(server.WorkingDirectory) ? AppContext.BaseDirectory : AiPaths.ExpandHome(server.WorkingDirectory));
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

    /// <summary>
    /// The full path of a bare program name. Left to itself, .NET runs a file of that name in iTerminal's current folder
    /// before the one on PATH. On Windows the library starts programs through cmd, which looks in the server's start folder.
    /// </summary>
    internal static string FindProgram(string command, string? searchPath)
    {
        if (OperatingSystem.IsWindows() || command.AsSpan().IndexOfAny('/', '\\') >= 0)
        {
            return command;
        }

        const UnixFileMode executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        foreach (string folder in (searchPath ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string full = Path.Combine(folder, command);
            if (Path.IsPathFullyQualified(folder) && File.Exists(full) && (File.GetUnixFileMode(full) & executable) != 0)
            {
                return full;
            }
        }

        throw new InvalidOperationException(string.Format(UiText.Get("AiExt.NotFound", "{0} is not on PATH"), command));
    }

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
