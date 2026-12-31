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
            return string.IsNullOrWhiteSpace(Command)
                ? iConsole.Localization.UiText.Get("AiExt.CommandNeeded", "A command server needs the program to start.")
                : null;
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

/// <summary>The MCP servers and skill folders every AI model uses.</summary>
public sealed record AiExtensionsConfig(IReadOnlyList<AiMcpServer> Servers, IReadOnlyList<AiSkillFolder> SkillFolders)
{
    public static AiExtensionsConfig Empty { get; } = new([], []);
}
