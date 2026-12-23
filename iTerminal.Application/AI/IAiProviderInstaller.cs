namespace iTerminal.Application.AI;

/// <summary>
/// Installs a local AI provider (Ollama, MLX or llama.cpp) on demand and starts its server, from the AI model dialog. A provider is not
/// a runtime dependency: it is not in the dependency list, the start-up offer or the Tools menu. The dialog offers it for the
/// source that needs it, and its models are listed once the server answers.
/// </summary>
public interface IAiProviderInstaller
{
    /// <summary>
    /// Whether the source is a local provider this can install here: the server is this computer, and the provider has a build for it.
    /// A remote source (an OpenAI-compatible endpoint) is never installable.
    /// </summary>
    bool CanInstall(string sourceName);

    /// <summary>Whether the provider's program is installed, in the data folder or an install that was there before.</summary>
    Task<bool> IsInstalledAsync(string sourceName, CancellationToken cancellationToken);

    /// <summary>
    /// Downloads and sets up the provider when it is not installed, then starts its server and returns once it answers. An
    /// installed provider is only started. Throws when the source cannot be installed here or the install fails.
    /// </summary>
    Task InstallAsync(string sourceName, IProgress<string> progress, CancellationToken cancellationToken);
}

/// <summary>The name of the Ollama model source, as the dialog shows it and the saved choice records it.</summary>
public static class OllamaSource
{
    public const string Name = LocalAiSources.Ollama;
}
