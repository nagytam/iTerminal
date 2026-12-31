using Microsoft.Extensions.Configuration;
using iConsole.Localization;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The defaults the <c>AI</c> section of <c>appSettings.json</c> gives. Entries are read one by one: a wrong one is left out
/// and reported, and never stops iTerminal from starting. A relative path is read against iTerminal's own folder.
/// </summary>
public sealed class AiExtensionsFile
{
    private readonly string _baseDirectory;
    private readonly List<string> _problems = [];

    public AiExtensionsFile(IConfiguration? configuration, string? baseDirectory = null)
    {
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
        IConfiguration? section = configuration?.GetSection("AI");
        if (section is null)
        {
            return;
        }

        var servers = new List<AiMcpServer>();
        foreach (IConfigurationSection entry in section.GetSection("McpServers").GetChildren())
        {
            if (Server(entry, servers.Select(s => s.Name)) is { } server)
            {
                servers.Add(server);
            }
        }

        var agents = new List<AiAgentDefinition>();
        foreach (IConfigurationSection entry in section.GetSection("Agents").GetChildren())
        {
            string name = entry["Name"] ?? string.Empty;
            if (!AiAgentDefinition.IsValidName(name))
            {
                Report(entry, UiText.Get("AiExt.AgentName", "An agent name uses letters, digits, '_' and '-', at most 64."));
                continue;
            }

            string[] listed = [.. entry.GetSection("Subagents").GetChildren().Select(c => c.Value ?? string.Empty)];
            agents.Add(new AiAgentDefinition(name, entry["Description"] ?? string.Empty, entry["Instructions"] ?? string.Empty, IsOn(entry))
            {
                Subagents = listed.Length > 0 ? listed : AiAgentFiles.Names(entry["Subagents"] ?? string.Empty),
            });
        }

        var states = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (IConfigurationSection entry in section.GetSection("DisabledTools").GetChildren())
        {
            if (!string.IsNullOrWhiteSpace(entry.Value))
            {
                // "server/tool" names a tool of an MCP server.
                string tool = entry.Value.Split('/', 2) is [string server, string name] ? AiExtensionsConfig.McpTool(server, name) : entry.Value;
                states[AiExtensionsConfig.ToolKey(tool)] = false;
            }
        }

        Config = new AiExtensionsConfig(
            servers,
            [.. Folders(section.GetSection("SkillFolders")).Select(f => new AiSkillFolder(f.Path, f.Enabled))])
        {
            AgentFolders = [.. Folders(section.GetSection("AgentFolders")).Select(f => new AiAgentFolder(f.Path, f.Enabled))],
            Agents = agents,
            States = states,
        };
    }

    public AiExtensionsConfig Config { get; } = AiExtensionsConfig.Empty;

    public IReadOnlyList<string> Problems => _problems;

    private AiMcpServer? Server(IConfigurationSection entry, IEnumerable<string> others)
    {
        AiMcpTransport transport = AiMcpTransport.Stdio;
        if (entry["Transport"] is { Length: > 0 } named && !Enum.TryParse(named, ignoreCase: true, out transport))
        {
            Report(entry, named);
            return null;
        }

        string command = entry["Command"] ?? string.Empty;
        string folder = entry["WorkingDirectory"] ?? string.Empty;
        var server = new AiMcpServer(
            entry["Name"] ?? string.Empty, IsOn(entry), transport,
            AiPaths.IsRelativeCommand(command) ? Resolve(command) : command,
            entry["Arguments"] ?? string.Empty,
            folder.Length > 0 ? Resolve(folder) : folder,
            entry["Url"] ?? string.Empty, entry["TokenEnvVar"] ?? string.Empty);
        if (server.Validate(others) is { } problem)
        {
            Report(entry, problem);
            return null;
        }

        return server;
    }

    private IEnumerable<(string Path, bool Enabled)> Folders(IConfigurationSection section)
    {
        foreach (IConfigurationSection entry in section.GetChildren())
        {
            // Either the path itself, or an object with Path and Enabled.
            string? path = entry.Value ?? entry["Path"];
            if (string.IsNullOrWhiteSpace(path))
            {
                Report(entry, "Path");
                continue;
            }

            yield return (Resolve(path), IsOn(entry));
        }
    }

    private static bool IsOn(IConfigurationSection entry) => !bool.TryParse(entry["Enabled"], out bool enabled) || enabled;

    private string Resolve(string path) => Path.GetFullPath(AiPaths.ExpandHome(path), _baseDirectory);

    private void Report(IConfigurationSection entry, string message) => _problems.Add($"appSettings.json {entry.Path}: {message}");
}
