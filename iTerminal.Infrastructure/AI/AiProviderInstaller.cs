using iTerminal.Application.AI;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Installs the local Ollama and llama.cpp providers for the AI model dialog, and starts their servers. The programs come from
/// their runtime dependencies (downloaded into the data folder); the servers are the ones the AI model sources use. A server
/// this object started is stopped when the application shuts down, as the start-up jobs stop theirs.
/// </summary>
public sealed class AiProviderInstaller(
    IOllamaRuntimeDependency ollama,
    IOllamaServer ollamaServer,
    // Null on macOS, where llama.cpp is not registered: the llama.cpp source is then not installable.
    ILlamaCppRuntimeDependency? llamaCpp = null,
    ILlamaCppServer? llamaCppServer = null) : IAiProviderInstaller, IDisposable
{
    public bool CanInstall(string sourceName) => sourceName switch
    {
        OllamaSource.Name => ollamaServer.IsLocal,
        LlamaCppSource.Name => llamaCpp is not null && llamaCppServer is { IsLocal: true },
        _ => false,
    };

    public bool IsInstalled(string sourceName) => sourceName switch
    {
        OllamaSource.Name => ollama.InstalledVersion() is not null,
        LlamaCppSource.Name => llamaCpp?.InstalledVersion() is not null,
        _ => false,
    };

    public async Task InstallAsync(string sourceName, IProgress<string> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (!CanInstall(sourceName))
        {
            throw new InvalidOperationException($"{sourceName} is not a local provider that can be installed here.");
        }

        if (sourceName == OllamaSource.Name)
        {
            if (!IsInstalled(sourceName))
            {
                await ollama.InstallAsync(ollama.ExpectedVersion, progress, cancellationToken);
            }

            ollama.Activate();
            string binary = ollama.BinaryPath() ?? throw new InvalidOperationException("Ollama is not installed.");
            progress.Report("Starting the Ollama server");
            await ollamaServer.EnsureRunningAsync(binary, ollama.ModelsDirectoryFor(binary), cancellationToken);
            return;
        }

        // CanInstall above has ruled out a missing llama.cpp runtime or server.
        ILlamaCppRuntimeDependency runtime = llamaCpp!;
        if (!IsInstalled(sourceName))
        {
            await runtime.InstallAsync(runtime.ExpectedVersion, progress, cancellationToken);
        }

        runtime.Activate();
        string llamaBinary = runtime.BinaryPath() ?? throw new InvalidOperationException("llama.cpp is not installed.");
        progress.Report("Starting the llama.cpp server");
        await llamaCppServer!.EnsureRunningAsync(llamaBinary, runtime.ModelsDirectory, cancellationToken);
    }

    /// <summary>Stops the servers this object started, if they are still running. Servers that were already there are left alone.</summary>
    public void Dispose()
    {
        ollamaServer.Stop();
        llamaCppServer?.Stop();
    }
}
