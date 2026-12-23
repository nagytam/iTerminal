using iTerminal.Application.AI;
using Microsoft.Extensions.Options;
using TNagy.AIRuntime;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Builds the TNagy.AIRuntime the local AI platforms run through: Ollama on every machine (its program downloaded into the data
/// folder, its server on the configured local address), and MLX (mlx-lm) on Apple silicon Macs, in its own virtual environment.
/// Building the runtime starts nothing: a server starts when a platform is installed and started, or when a chat needs it.
/// </summary>
public static class LocalAiRuntimeFactory
{
    /// <summary>The library's id of the Ollama platform.</summary>
    public const string OllamaProviderId = "ollama";

    /// <summary>The library's id of the mlx-lm platform.</summary>
    public const string MlxProviderId = "mlx-lm";

    /// <summary>The Ollama release the data-folder install is pinned to (the one this build is tested against).</summary>
    internal const string OllamaVersion = "0.40.4";

    /// <summary>The address of the Ollama server: the configured endpoint's authority, the way the chat endpoint is set up.</summary>
    public static string OllamaAddress(AiOptions options)
    {
        string endpoint = options.Provider == AiProvider.Ollama ? options.ApiBaseUrl : options.LocalBaseUrl;
        return new Uri(endpoint).GetLeftPart(UriPartial.Authority);
    }

    /// <param name="options">The configured AI options: the Ollama endpoint comes from them.</param>
    /// <param name="runtimesDirectory">The runtime folder of the application: Ollama goes into <c>ollama</c>, mlx-lm into <c>mlx</c>.</param>
    public static LocalAIRuntime Create(AiOptions options, string runtimesDirectory)
    {
        ArgumentNullException.ThrowIfNull(options);
        string ollamaFolder = Path.Combine(runtimesDirectory, "ollama");
        string address = OllamaAddress(options);

        var builder = LocalAIRuntime.CreateBuilder()
            .AddOllama(o =>
            {
                o.Endpoint = new Uri(address);
                o.ModelsDirectory = Path.Combine(ollamaFolder, "models");
                o.Download = new TNagy.AIRuntime.Ollama.OllamaDownloadOptions(OllamaVersion, ollamaFolder);
                o.AutoStartServer = true;
                o.StopServerOnDispose = true;
                o.StopIfIdleAfter = null;
            });

        if (OperatingSystem.IsMacOS())
        {
            builder.AddMlxLm(o => o.VirtualEnvironmentDirectory = Path.Combine(runtimesDirectory, "mlx"));
        }

        return builder.Build();
    }
}
