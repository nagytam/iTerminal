namespace iTerminal.Application.AI;

/// <summary>
/// A local AI platform that the application runs through TNagy.AIRuntime: Ollama everywhere, and MLX (mlx-lm) on Apple silicon
/// Macs. It answers whether the platform is installed and reachable, installs and starts it, and stops the server it started.
/// </summary>
public interface ILocalAiServer
{
    /// <summary>The name the model source and the saved choice record it under, e.g. <c>Ollama</c> or <c>MLX</c>.</summary>
    string Name { get; }

    /// <summary>The address as shown to the person, e.g. <c>http://127.0.0.1:11434</c>.</summary>
    string Address { get; }

    /// <summary>The OpenAI-compatible base URL, with the version path, e.g. <c>http://127.0.0.1:11434/v1/</c>.</summary>
    string BaseUrl { get; }

    /// <summary>True when the platform can run on this machine at all (MLX: macOS on Apple silicon only).</summary>
    bool IsSupported { get; }

    /// <summary>True when the address is this computer: the only place the platform is started from here.</summary>
    bool IsLocal { get; }

    Task<bool> IsInstalledAsync(CancellationToken cancellationToken);

    /// <summary>Whether the server answers at the address.</summary>
    Task<bool> IsReachableAsync(CancellationToken cancellationToken);

    /// <summary>Installs the platform with the library when it is missing. Returns at once when it is installed.</summary>
    Task InstallAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Makes the server answer. Ollama starts its server; MLX loads <paramref name="model"/> into its server, which the model
    /// source needs before a chat can go to it.
    /// </summary>
    Task StartAsync(string? model, CancellationToken cancellationToken);

    /// <summary>Stops the server this application started. A server that was already running is left alone.</summary>
    Task StopAsync(CancellationToken cancellationToken);
}

/// <summary>The Ollama platform. Its own interface, so the composition root and the jobs can tell it from MLX by type.</summary>
public interface IOllamaAiServer : ILocalAiServer
{
}

/// <summary>The MLX platform. Its own interface, so the composition root and the jobs can tell it from Ollama by type.</summary>
public interface IMlxAiServer : ILocalAiServer
{
}

/// <summary>The names of the local platforms as the AI model dialog and the saved choice record them.</summary>
public static class LocalAiSources
{
    public const string Ollama = "Ollama";
    public const string Mlx = "MLX";

    /// <summary>The MLX model the chat starts with on a Mac, a Hugging Face repository. Downloaded on first use.</summary>
    public const string DefaultMlxModel = "mlx-community/Llama-3.2-3B-Instruct-4bit";

    /// <summary>The address mlx_lm.server listens on when the library starts it (its default port).</summary>
    public const string MlxAddress = "http://127.0.0.1:8080";

    /// <summary>The OpenAI-compatible base URL of the MLX server, with the version path.</summary>
    public const string MlxBaseUrlWithVersion = MlxAddress + "/v1/";
}
