namespace iTerminal.Application.AI;

/// <summary>The local Ollama server the AI bar talks to: whether it runs, and starting or stopping it.</summary>
public interface IOllamaServer
{
    string Address { get; }

    bool IsLocal { get; }

    Task<bool> IsReachableAsync(CancellationToken cancellationToken);

    Task<bool> EnsureRunningAsync(string binaryPath, string? modelsDirectory, CancellationToken cancellationToken);

    void Stop();
}
