using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>The Ollama server at the configured address, as an <see cref="IAiModelSource"/> for the AI manager.</summary>
public sealed class OllamaModelSource(OllamaServer server) : IAiModelSource
{
    public string Name => "Ollama";

    public string Address => server.Address;

    public async Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        OllamaServerInfo? info = await server.GetInfoAsync(cancellationToken);
        return new AiModelSourceStatus(info is not null, info?.Version);
    }

    public Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken) =>
        server.ListModelsAsync(cancellationToken);

    public Task LoadModelAsync(string model, CancellationToken cancellationToken) =>
        server.LoadModelAsync(model, cancellationToken);

    public Task UnloadModelAsync(string model, CancellationToken cancellationToken) =>
        server.UnloadModelAsync(model, cancellationToken);
}
