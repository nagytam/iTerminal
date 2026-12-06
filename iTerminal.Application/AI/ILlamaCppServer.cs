namespace iTerminal.Application.AI;

/// <summary>
/// The llama.cpp server (<c>llama-server</c> in router mode) the llama.cpp models are chatted through: whether a llama.cpp
/// router answers at the address, starting and stopping one this object started, and loading or unloading a model in it.
/// A server that was already there (another program, or a router the person started) is used as it is and never stopped.
/// </summary>
public interface ILlamaCppServer
{
    /// <summary>The address as shown to the person, e.g. <c>http://127.0.0.1:9931</c>.</summary>
    string Address { get; }

    /// <summary>The OpenAI-compatible base URL the chat model is reached through.</summary>
    string BaseUrl { get; }

    /// <summary>True when the address is this computer: the only place a server is started.</summary>
    bool IsLocal { get; }

    /// <summary>True while the server process this object started is running.</summary>
    bool StartedByUs { get; }

    /// <summary>True while a caller holds the server through <see cref="Use"/> (a load, a download or a delete); it is not stopped then.</summary>
    bool InUse { get; }

    /// <summary>Holds the server for the duration of an operation. Dispose the result when the operation is over.</summary>
    IDisposable Use();

    /// <summary>The models the router holds and whether each is loaded. Null when no llama.cpp router answers at the address.</summary>
    Task<IReadOnlyList<LlamaCppRouterModel>?> GetModelsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Makes sure a router answers: returns false at once when one does; throws when another program holds the port or the
    /// address is not this computer; otherwise starts <paramref name="binaryPath"/> over <paramref name="modelsDirectory"/> and
    /// waits for it. Returns true when this call started it.
    /// </summary>
    Task<bool> EnsureRunningAsync(string binaryPath, string modelsDirectory, CancellationToken cancellationToken);

    /// <summary>Loads a model into memory in the router. Throws when no router answers or the model is unknown to it.</summary>
    Task LoadAsync(string model, CancellationToken cancellationToken);

    /// <summary>Unloads a model from memory. The model stays on disk.</summary>
    Task UnloadAsync(string model, CancellationToken cancellationToken);

    /// <summary>Stops the process this object started, if it is running. A router that was already there is left alone.</summary>
    void Stop();

    /// <summary>
    /// Stops the process this object started, but only when no operation holds the server. The check and the stop are one step,
    /// so an operation that starts after the check finds the router stopped and starts it again. Returns false when it held.
    /// </summary>
    bool StopIfIdle();

    /// <summary>
    /// Restarts the router this object started, so it sees the model files that changed (the router does not rescan its
    /// folder). Does nothing when this object did not start one.
    /// </summary>
    Task RestartIfStartedAsync(CancellationToken cancellationToken);
}

/// <summary>A model the llama.cpp router holds: its id (the file name without <c>.gguf</c>) and whether it is loaded.</summary>
public sealed record LlamaCppRouterModel(string Id, bool Loaded);

/// <summary>The name of the llama.cpp model source, as the dialog shows it and the saved choice records it.</summary>
public static class LlamaCppSource
{
    public const string Name = "llama.cpp";
}
