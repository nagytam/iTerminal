using iTerminal.Application.AI;
using TNagy.AIRuntime;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// A local platform's models as an <see cref="IAiModelSource"/>: the library lists, downloads, deletes, loads and unloads them.
/// Each local platform is one concrete subclass, so the composition root and the test host can tell them apart by type.
/// </summary>
public abstract class LibraryModelSource(LocalAiServer server, AiProvider provider, IReadOnlyList<string> suggested) : IAiModelSource
{
    public string Name => server.Name;

    public string Address => server.Address;

    public string BaseUrl => server.BaseUrl;

    public string ApiKeyEnvVar => string.Empty;

    public AiProvider Provider => provider;

    public bool CanManageModels => true;

    public IReadOnlyList<string> SuggestedModels => suggested;

    public async Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        ProviderStatus status = await server.Provider.GetStatusAsync(cancellationToken);
        return new AiModelSourceStatus(status.IsRunning, status.Version);
    }

    public async Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<LocalModelInfo> models = await server.Provider.ListModelsAsync(cancellationToken);
        HashSet<string> loaded = await LoadedNamesAsync(cancellationToken);
        return models
            .Select(model => new AiLocalModel(model.Name, model.SizeBytes, loaded.Contains(model.Name), DetailsOf(model)))
            .ToList();
    }

    public async Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        await foreach (PullProgress step in server.Provider.PullModelAsync(model, cancellationToken))
        {
            progress?.Report(step.Fraction is { } fraction ? $"{model}: {step.Status} {fraction:P0}" : $"{model}: {step.Status}");
        }
    }

    public Task DeleteModelAsync(string model, CancellationToken cancellationToken) =>
        server.Provider.DeleteModelAsync(model, cancellationToken);

    public Task LoadModelAsync(string model, CancellationToken cancellationToken) =>
        Lifecycle().LoadModelAsync(model, null, cancellationToken);

    public Task UnloadModelAsync(string model, CancellationToken cancellationToken) =>
        Lifecycle().UnloadModelAsync(model, cancellationToken);

    private IModelLifecycle Lifecycle() =>
        server.Lifecycle ?? throw new InvalidOperationException($"{Name} cannot load models into memory.");

    private async Task<HashSet<string>> LoadedNamesAsync(CancellationToken cancellationToken)
    {
        if (server.Lifecycle is not { } lifecycle)
        {
            return [];
        }

        try
        {
            return (await lifecycle.ListLoadedModelsAsync(cancellationToken)).Select(model => model.Name).ToHashSet();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A server that stopped between the two reads has no loaded models to show.
            return [];
        }
    }

    /// <summary>The family, parameter size, quantization and format, joined; null when the platform reports none.</summary>
    private static string? DetailsOf(LocalModelInfo model)
    {
        string details = string.Join(", ", new[] { model.Family, model.ParameterSize, model.Quantization }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
        return details.Length == 0 ? null : details;
    }
}
