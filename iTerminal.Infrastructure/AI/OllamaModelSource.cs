using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>The Ollama server at the configured address, as an <see cref="IAiModelSource"/> for the AI manager.</summary>
public sealed class OllamaModelSource(OllamaServer server) : IAiModelSource
{
    /// <summary>
    /// The library models offered for download. Ollama does not list its library through the local server, so the
    /// names are fixed here; any other name can still be pulled by typing it (D).
    /// </summary>
    private static readonly string[] Suggested = ["qwen3.5:0.8b", "qwen3", "llama3.2", "gemma3", "nomic-embed-text"];

    public string Name => "Ollama";

    public string Address => server.Address;

    public string BaseUrl => server.Address + "/v1/";

    public string ApiKeyEnvVar => string.Empty;

    public iTerminal.Application.AI.AiProvider Provider => iTerminal.Application.AI.AiProvider.Ollama;

    public bool CanManageModels => true;

    public IReadOnlyList<string> SuggestedModels => Suggested;

    public async Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        OllamaServerInfo? info = await server.GetInfoAsync(cancellationToken);
        return new AiModelSourceStatus(info is not null, info?.Version);
    }

    public Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
        server.ListModelsAsync(cancellationToken);

    public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken) =>
        server.PullAsync(model, progress, cancellationToken);

    public Task DeleteModelAsync(string model, CancellationToken cancellationToken) =>
        server.DeleteModelAsync(model, cancellationToken);

    public Task LoadModelAsync(string model, CancellationToken cancellationToken) =>
        server.LoadModelAsync(model, cancellationToken);

    public Task UnloadModelAsync(string model, CancellationToken cancellationToken) =>
        server.UnloadModelAsync(model, cancellationToken);
}
