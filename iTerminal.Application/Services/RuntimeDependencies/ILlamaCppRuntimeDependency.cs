namespace iTerminal.Application.Services.RuntimeDependencies;

/// <summary>The llama.cpp runtime as the llama.cpp server needs it: where its program and its models folder are.</summary>
public interface ILlamaCppRuntimeDependency : IRuntimeDependency
{
    /// <summary>The <c>llama-server</c> program to start, or null when it is not installed.</summary>
    string? BinaryPath();

    /// <summary>The folder the llama.cpp models (GGUF files) are kept in, which the router serves.</summary>
    string ModelsDirectory { get; }
}
