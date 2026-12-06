namespace iTerminal.Application.AI;

/// <summary>
/// A place local AI models come from, such as the Ollama server at an address: whether it answers, the models it
/// holds and which of them are loaded into memory, and loading or unloading one. The AI manager lists every source
/// that is configured; a source that does not answer is shown as not running, not as an error.
/// </summary>
public interface IAiModelSource
{
    /// <summary>The source's name as shown to the person, e.g. <c>Ollama</c>.</summary>
    string Name { get; }

    /// <summary>Where the source is, as shown to the person, e.g. <c>http://localhost:11434</c>.</summary>
    string Address { get; }

    Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken);

    /// <summary>The models the source holds. Throws when the source stops answering while they are read.</summary>
    Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken);

    /// <summary>Loads a model into memory, so the first question does not wait for it. Returns when it is loaded.</summary>
    Task LoadModelAsync(string model, CancellationToken cancellationToken);

    /// <summary>Unloads a model from memory at once. The model stays on disk.</summary>
    Task UnloadModelAsync(string model, CancellationToken cancellationToken);
}

/// <summary>Whether a source answers, and its version when it says.</summary>
public sealed record AiModelSourceStatus(bool Reachable, string? Version);

/// <summary>A model a source holds: its name, its size on disk and whether it is loaded into memory now.</summary>
public sealed record AiLocalModel(string Name, long SizeBytes, bool Loaded);
