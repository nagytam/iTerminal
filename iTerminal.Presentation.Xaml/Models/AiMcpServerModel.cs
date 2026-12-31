using iTerminal.Application.AI;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The fields of one MCP server while it is added or changed.</summary>
public sealed class AiMcpServerModel(AiMcpServer? previous, Func<AiMcpServer, AiMcpServer?, string?> save) : ObservableModel
{
    private AiMcpTransport _transport = previous?.Transport ?? AiMcpTransport.Stdio;
    private string _name = previous?.Name ?? string.Empty;
    private string _command = previous?.Command ?? string.Empty;
    private string _arguments = previous?.Arguments ?? string.Empty;
    private string _workingDirectory = previous?.WorkingDirectory ?? string.Empty;
    private string _url = previous?.Url ?? string.Empty;
    private string _tokenEnvVar = previous?.TokenEnvVar ?? string.Empty;
    private string _status = string.Empty;

    public static IReadOnlyList<AiMcpTransport> Transports { get; } = [AiMcpTransport.Stdio, AiMcpTransport.Http];

    public AiMcpTransport Transport { get => _transport; set => Set(ref _transport, value); }

    public string Name { get => _name; set => Set(ref _name, value); }

    public string Command { get => _command; set => Set(ref _command, value); }

    public string Arguments { get => _arguments; set => Set(ref _arguments, value); }

    public string WorkingDirectory { get => _workingDirectory; set => Set(ref _workingDirectory, value); }

    public string Url { get => _url; set => Set(ref _url, value); }

    public string TokenEnvVar { get => _tokenEnvVar; set => Set(ref _tokenEnvVar, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>True when the server was saved; otherwise <see cref="Status"/> says why not.</summary>
    public bool Save()
    {
        var server = new AiMcpServer(
            (Name ?? string.Empty).Trim(), previous?.Enabled ?? true, Transport, (Command ?? string.Empty).Trim(), (Arguments ?? string.Empty).Trim(),
            (WorkingDirectory ?? string.Empty).Trim(), (Url ?? string.Empty).Trim(), (TokenEnvVar ?? string.Empty).Trim());
        string? problem = save(server, previous);
        Status = problem ?? string.Empty;
        return problem is null;
    }
}
