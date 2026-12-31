namespace iTerminal.Application.AI;

/// <summary>How an MCP server is reached.</summary>
public enum AiMcpTransport
{
    /// <summary>A program iTerminal starts and talks to over its standard input and output.</summary>
    Stdio,

    /// <summary>A server that is already running, reached over Streamable HTTP.</summary>
    Http,
}

/// <summary>
/// One Model Context Protocol server the AI bar's model may use. No secret is part of it: an HTTP token is read from the
/// environment variable named here, or from the password store.
/// </summary>
public sealed record AiMcpServer(
    string Name,
    bool Enabled = true,
    AiMcpTransport Transport = AiMcpTransport.Stdio,
    string Command = "",
    string Arguments = "",
    string WorkingDirectory = "",
    string Url = "",
    string TokenEnvVar = "")
{
    public const int MaxNameLength = 32;

    /// <summary>The password manager entry an HTTP server's token is kept under.</summary>
    public string PasswordId => "ai:mcp:" + Name;

    /// <summary>Why this server cannot be saved, or null when it can. <paramref name="others"/> are the other servers' names.</summary>
    public string? Validate(IEnumerable<string> others)
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > MaxNameLength)
        {
            return iConsole.Localization.UiText.Get("AiExt.NameNeeded", "A server needs a name of at most 32 characters.");
        }

        if (others.Contains(Name, StringComparer.OrdinalIgnoreCase))
        {
            return iConsole.Localization.UiText.Get("AiExt.NameTaken", "Another server already has that name.");
        }

        if (Transport == AiMcpTransport.Stdio)
        {
            if (string.IsNullOrWhiteSpace(Command))
            {
                return iConsole.Localization.UiText.Get("AiExt.CommandNeeded", "A command server needs the program to start.");
            }

            return AiPaths.HasRelativePath(this) ? AiPaths.UseFullPath : null;
        }

        if (!Uri.TryCreate(Url, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return iConsole.Localization.UiText.Get("AiExt.UrlNeeded", "An HTTP server needs an http or https address.");
        }

        return uri.UserInfo.Length > 0
            ? iConsole.Localization.UiText.Get("AiExt.UrlUser", "Leave the user and password out of the address.")
            : null;
    }
}

/// <summary>A folder whose subfolders each hold one skill (a <c>SKILL.md</c> file).</summary>
public sealed record AiSkillFolder(string Path, bool Enabled = true);

/// <summary>A folder of agent definitions, one <c>.md</c> file each.</summary>
public sealed record AiAgentFolder(string Path, bool Enabled = true);

/// <summary>An agent the AI bar's model can hand a task to. <see cref="Subagents"/> are the names of agents it may use in turn.</summary>
public sealed record AiAgentDefinition(string Name, string Description = "", string Instructions = "", bool Enabled = true)
{
    public IReadOnlyList<string> Subagents { get; init; } = [];

    /// <summary>True when the name is one every provider accepts as a tool name.</summary>
    public static bool IsValidName(string? name) =>
        name is { Length: > 0 and <= 64 } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');

    // By the names, not by the list: every read of the stored configuration makes a new list.
    public bool Equals(AiAgentDefinition? other) =>
        other is not null && Name == other.Name && Description == other.Description && Instructions == other.Instructions
        && Enabled == other.Enabled && Subagents.SequenceEqual(other.Subagents);

    public override int GetHashCode() => HashCode.Combine(Name, Description, Instructions, Enabled, Subagents.Count);
}

/// <summary>
/// The MCP servers, skill folders, agents and tool choices every AI model uses. <see cref="States"/> turns single entries
/// on or off by key: a tool, or an entry that comes from <c>appSettings.json</c> and so cannot itself be changed.
/// </summary>
public sealed record AiExtensionsConfig(IReadOnlyList<AiMcpServer> Servers, IReadOnlyList<AiSkillFolder> SkillFolders)
{
    public static AiExtensionsConfig Empty { get; } = new([], []);

    public IReadOnlyList<AiAgentFolder> AgentFolders { get; init; } = [];

    public IReadOnlyList<AiAgentDefinition> Agents { get; init; } = [];

    public IReadOnlyDictionary<string, bool> States { get; init; } = new Dictionary<string, bool>();

    public static string ServerKey(string name) => "server:" + name;

    public static string SkillFolderKey(string path) => "skills:" + path;

    public static string AgentFolderKey(string path) => "agents:" + path;

    public static string AgentKey(string name) => "agent:" + name;

    public static string ToolKey(string tool) => "tool:" + tool;

    /// <summary>The key of a tool an MCP server offers: its own name, not the one the model is given.</summary>
    public static string McpTool(string server, string tool) => server + "\n" + tool;

    public bool IsToolEnabled(string tool) => !States.TryGetValue(ToolKey(tool), out bool enabled) || enabled;

    /// <summary>
    /// The file's entries under the person's own: an entry of the person's replaces the file's entry of the same name or
    /// path, and the person's states turn the file's entries on or off.
    /// </summary>
    public static AiExtensionsConfig Merge(AiExtensionsConfig file, AiExtensionsConfig user)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(user);
        var states = new Dictionary<string, bool>(file.States, StringComparer.Ordinal);
        foreach ((string key, bool value) in user.States)
        {
            states[key] = value;
        }

        bool State(string key, bool fallback) => user.States.TryGetValue(key, out bool value) ? value : fallback;
        StringComparer names = StringComparer.OrdinalIgnoreCase;
        return new AiExtensionsConfig(
            [.. user.Servers, .. file.Servers.Where(f => !user.Servers.Any(u => names.Equals(u.Name, f.Name)))
                .Select(f => f with { Enabled = State(ServerKey(f.Name), f.Enabled) })],
            [.. user.SkillFolders, .. file.SkillFolders.Where(f => !user.SkillFolders.Any(u => u.Path == f.Path))
                .Select(f => f with { Enabled = State(SkillFolderKey(f.Path), f.Enabled) })])
        {
            AgentFolders = [.. user.AgentFolders, .. file.AgentFolders.Where(f => !user.AgentFolders.Any(u => u.Path == f.Path))
                .Select(f => f with { Enabled = State(AgentFolderKey(f.Path), f.Enabled) })],
            Agents = [.. user.Agents, .. file.Agents.Where(f => !user.Agents.Any(u => names.Equals(u.Name, f.Name)))
                .Select(f => f with { Enabled = State(AgentKey(f.Name), f.Enabled) })],
            States = states,
        };
    }
}
