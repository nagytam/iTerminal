namespace iTerminal.Application.AI;

/// <summary>
/// A place AI models come from, such as the Ollama server at an address or a remote OpenAI-compatible endpoint: whether it
/// answers, the models it holds and which of them are loaded into memory. The AI model dialog lists every source that is
/// configured; a source that does not answer is shown as not running, not as an error.
/// <para>
/// Only a local source (<see cref="CanManageModels"/>) downloads, deletes, loads and unloads models. A remote source lists
/// its models and can be selected; the other operations throw.
/// </para>
/// </summary>
public interface IAiModelSource
{
    /// <summary>The source's name as shown to the person, e.g. <c>Ollama</c>.</summary>
    string Name { get; }

    /// <summary>Where the source is, as shown to the person, e.g. <c>http://localhost:11434</c>.</summary>
    string Address { get; }

    /// <summary>The OpenAI-compatible base URL the chat model is reached through when this source is selected.</summary>
    string BaseUrl { get; }

    /// <summary>The environment variable the source's key is in, empty when it needs none.</summary>
    string ApiKeyEnvVar { get; }

    /// <summary>The chat provider a model of this source is reached through: Ollama for the Ollama server, OpenAI for the rest.</summary>
    AiProvider Provider { get; }

    /// <summary>True when iTerminal can download, delete, load and unload the source's models (the local Ollama and llama.cpp servers).</summary>
    bool CanManageModels { get; }

    Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken);

    /// <summary>The models the source holds. Throws when the source stops answering while they are read.</summary>
    Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Models the source offers to download, by the name it installs them under, e.g. <c>llama3.2</c>. Fixed in the
    /// program, not asked of the source, so they show when the source does not answer. Empty for a remote source.
    /// </summary>
    IReadOnlyList<string> SuggestedModels { get; }

    /// <summary>Downloads a model into the source, reporting progress. Throws when the source cannot manage models or the download fails.</summary>
    Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken);

    /// <summary>Deletes a model from the source's disk. Throws when the source cannot manage models.</summary>
    Task DeleteModelAsync(string model, CancellationToken cancellationToken);

    /// <summary>Loads a model into memory, so the first question does not wait for it. Returns when it is loaded.</summary>
    Task LoadModelAsync(string model, CancellationToken cancellationToken);

    /// <summary>Unloads a model from memory at once. The model stays on disk.</summary>
    Task UnloadModelAsync(string model, CancellationToken cancellationToken);
}

/// <summary>Whether a source answers, and its version when it says.</summary>
public sealed record AiModelSourceStatus(bool Reachable, string? Version);

/// <summary>
/// A model a source holds: its name, its size on disk, whether it is loaded into memory now, and, when the source reports
/// them, its details (parameter size, family, quantization and format, joined with commas); null when it reports none.
/// </summary>
public sealed record AiLocalModel(string Name, long SizeBytes, bool Loaded, string? Details = null);
