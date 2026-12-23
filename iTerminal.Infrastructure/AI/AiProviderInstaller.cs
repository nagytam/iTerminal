using iTerminal.Application.AI;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Installs the local AI providers for the AI model dialog: Ollama and MLX through TNagy.AIRuntime, llama.cpp through its own
/// runtime dependency. Ollama is installed and its server started; MLX is installed (mlx-lm into its own virtual environment),
/// and a model is then downloaded from the dialog, since the server loads one. A server this object started is stopped on shutdown.
/// </summary>
public sealed class AiProviderInstaller(
    IOllamaAiServer ollama,
    // Null off macOS, where MLX is not registered.
    IMlxAiServer? mlx = null,
    // Null on macOS, where llama.cpp is not registered: the llama.cpp source is then not installable.
    ILlamaCppRuntimeDependency? llamaCpp = null,
    ILlamaCppServer? llamaCppServer = null) : IAiProviderInstaller, IDisposable
{
    public bool CanInstall(string sourceName) => sourceName switch
    {
        LocalAiSources.Ollama => ollama.IsLocal && ollama.IsSupported,
        LocalAiSources.Mlx => mlx is { IsLocal: true, IsSupported: true },
        LlamaCppSource.Name => llamaCpp is not null && llamaCppServer is { IsLocal: true },
        _ => false,
    };

    public Task<bool> IsInstalledAsync(string sourceName, CancellationToken cancellationToken) => sourceName switch
    {
        LocalAiSources.Ollama => ollama.IsInstalledAsync(cancellationToken),
        LocalAiSources.Mlx => mlx?.IsInstalledAsync(cancellationToken) ?? Task.FromResult(false),
        LlamaCppSource.Name => Task.FromResult(llamaCpp?.InstalledVersion() is not null),
        _ => Task.FromResult(false),
    };

    public async Task InstallAsync(string sourceName, IProgress<string> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (!CanInstall(sourceName))
        {
            throw new InvalidOperationException($"{sourceName} is not a local provider that can be installed here.");
        }

        if (sourceName == LocalAiSources.Ollama)
        {
            if (!await ollama.IsInstalledAsync(cancellationToken))
            {
                progress.Report("Installing Ollama");
                await ollama.InstallAsync(cancellationToken);
            }

            progress.Report("Starting the Ollama server");
            await ollama.StartAsync(null, cancellationToken);
            return;
        }

        if (sourceName == LocalAiSources.Mlx)
        {
            IMlxAiServer server = mlx!;
            if (!await server.IsInstalledAsync(cancellationToken))
            {
                progress.Report("Installing mlx-lm into its own virtual environment (this can take a few minutes)");
                await server.InstallAsync(cancellationToken);
            }

            progress.Report("mlx-lm is installed. Download a model with D; the first chat with it loads the model.");
            return;
        }

        // CanInstall above has ruled out a missing llama.cpp runtime or server.
        ILlamaCppRuntimeDependency runtime = llamaCpp!;
        if (llamaCpp!.InstalledVersion() is null)
        {
            await runtime.InstallAsync(runtime.ExpectedVersion, progress, cancellationToken);
        }

        runtime.Activate();
        string llamaBinary = runtime.BinaryPath() ?? throw new InvalidOperationException("llama.cpp is not installed.");
        progress.Report("Starting the llama.cpp server");
        await llamaCppServer!.EnsureRunningAsync(llamaBinary, runtime.ModelsDirectory, cancellationToken);
    }

    /// <summary>Stops the llama.cpp server this object started, if it is still running. The library stops its own servers on shutdown.</summary>
    public void Dispose() => llamaCppServer?.Stop();
}
