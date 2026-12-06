namespace iTerminal.Application.Services.RuntimeDependencies;

/// <summary>The Ollama runtime as the AI server needs it: where its program and models are.</summary>
public interface IOllamaRuntimeDependency : IRuntimeDependency
{
    /// <summary>The program to start, or null when it is not installed.</summary>
    string? BinaryPath();

    /// <summary>The folder the models live in, for the given program.</summary>
    string? ModelsDirectoryFor(string binaryPath);
}
