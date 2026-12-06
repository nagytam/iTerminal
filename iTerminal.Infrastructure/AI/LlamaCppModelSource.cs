using iTerminal.Application.AI;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Infrastructure.Services.RuntimeDependencies;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The llama.cpp models as an <see cref="IAiModelSource"/>: the catalogue's GGUF files in the models folder, downloaded with a
/// size and SHA-256 check, deleted, and loaded or unloaded in the router. A name outside the catalogue is refused, never fetched.
/// The chat reaches a model through the OpenAI provider at the server's base URL.
/// </summary>
public sealed class LlamaCppModelSource : IAiModelSource
{
    private readonly IReadOnlyList<LlamaCppModel> _catalogue;
    private readonly ILlamaCppServer _server;
    private readonly ILlamaCppRuntimeDependency _runtime;
    private readonly HttpClient _http;
    private readonly Func<string, long> _freeSpace;

    /// <summary>The source the application registers: the catalogue, and a plain HTTP client with no timeout (downloads take minutes).</summary>
    public LlamaCppModelSource(ILlamaCppServer server, ILlamaCppRuntimeDependency runtime)
        : this(LlamaCppModelCatalog.Models, server, runtime, new HttpClient { Timeout = Timeout.InfiniteTimeSpan })
    {
    }

    internal LlamaCppModelSource(
        IEnumerable<LlamaCppModel> catalogue,
        ILlamaCppServer server,
        ILlamaCppRuntimeDependency runtime,
        HttpClient http,
        Func<string, long>? freeSpace = null)
    {
        _catalogue = catalogue.ToList();
        SuggestedModels = _catalogue.Select(model => model.Id).ToList();
        _server = server;
        _runtime = runtime;
        _http = http;
        _freeSpace = freeSpace ?? FreeSpaceOf;
    }

    public string Name => LlamaCppSource.Name;

    public string Address => _server.Address;

    public string BaseUrl => _server.BaseUrl;

    public string ApiKeyEnvVar => string.Empty;

    public AiProvider Provider => AiProvider.OpenAI;

    public bool CanManageModels => true;

    public IReadOnlyList<string> SuggestedModels { get; }

    /// <summary>
    /// Reachable when a router answers or the installed runtime can be started: the server runs only while a llama.cpp model
    /// is the active one, so a source with the runtime installed is usable (download, delete, load) with the server stopped.
    /// </summary>
    public async Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        bool reachable = await _server.GetModelsAsync(cancellationToken) is not null || _runtime.BinaryPath() is not null;
        return new AiModelSourceStatus(reachable, _runtime.InstalledVersion());
    }

    /// <summary>The catalogue models on disk, each marked loaded when the router holds it loaded. Works while the server is down.</summary>
    public async Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<LlamaCppRouterModel>? router = await _server.GetModelsAsync(cancellationToken);
        List<AiLocalModel> models = [];
        foreach (LlamaCppModel entry in _catalogue)
        {
            string path = PathOf(entry);
            if (File.Exists(path))
            {
                bool loaded = router?.Any(model => model.Id == entry.Id && model.Loaded) == true;
                models.Add(new AiLocalModel(entry.Id, new FileInfo(path).Length, loaded));
            }
        }

        return models;
    }

    public async Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        using IDisposable hold = _server.Use();
        LlamaCppModel entry = Entry(model);
        string path = PathOf(entry);
        if (File.Exists(path))
        {
            progress?.Report($"{model} is already downloaded");
            return;
        }

        string folder = _runtime.ModelsDirectory;
        Directory.CreateDirectory(folder);
        long needed = entry.Size + entry.Size / 10;
        long free = _freeSpace(folder);
        if (free < needed)
        {
            throw new IOException($"{model} needs {Megabytes(needed)} MB free on the models drive, and {Megabytes(free)} MB are free.");
        }

        progress?.Report($"Downloading {model} ({entry.Licence})");
        await VerifiedDownload.DownloadAsync(_http, entry.Address, path, entry.Size, entry.Sha256, progress, cancellationToken);

        // The router reads its folder only at start-up, so a server iTerminal started is restarted to see the new file. The
        // file is in place already: a restart that fails is reported, and the next start of the router picks the file up.
        try
        {
            await RestartKeepingLoadedAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            progress?.Report($"{model} is downloaded, but llama.cpp did not restart: {exception.Message}");
        }
    }

    public async Task DeleteModelAsync(string model, CancellationToken cancellationToken)
    {
        using IDisposable hold = _server.Use();
        LlamaCppModel entry = Entry(model);
        await UnloadIfLoadedAsync(model, cancellationToken);
        string path = PathOf(entry);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        // The file is gone already; a router that does not restart is left stopped, and the next load starts it again.
        try
        {
            await RestartKeepingLoadedAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Deliberately quiet: the delete succeeded, and the router is started again on the next load.
        }
    }

    public async Task LoadModelAsync(string model, CancellationToken cancellationToken)
    {
        using IDisposable hold = _server.Use();
        LlamaCppModel entry = Entry(model);
        if (!File.Exists(PathOf(entry)))
        {
            throw new InvalidOperationException($"{model} is not downloaded: download it first.");
        }

        if (await _server.GetModelsAsync(cancellationToken) is null)
        {
            string binary = _runtime.BinaryPath()
                ?? throw new InvalidOperationException("llama.cpp is not installed: install it from Tools > Runtime Dependencies.");
            await _server.EnsureRunningAsync(binary, _runtime.ModelsDirectory, cancellationToken);
        }

        await _server.LoadAsync(model, cancellationToken);
    }

    public async Task UnloadModelAsync(string model, CancellationToken cancellationToken)
    {
        using IDisposable hold = _server.Use();
        Entry(model);
        await _server.UnloadAsync(model, cancellationToken);
    }

    /// <summary>
    /// Restarts the router iTerminal started, then loads again the models that were loaded: a restart must not drop a model the
    /// person loaded. A router the person started is not restarted, so nothing is reloaded.
    /// </summary>
    private async Task RestartKeepingLoadedAsync(CancellationToken cancellationToken)
    {
        if (!_server.StartedByUs)
        {
            return;
        }

        IReadOnlyList<LlamaCppRouterModel>? router = await _server.GetModelsAsync(cancellationToken);
        string[] loaded = router?.Where(model => model.Loaded).Select(model => model.Id).ToArray() ?? [];
        await _server.RestartIfStartedAsync(cancellationToken);
        // One model that cannot be loaded again does not keep the others from it; the first failure is raised after them all.
        Exception? failure = null;
        foreach (string model in loaded)
        {
            try
            {
                await _server.LoadAsync(model, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failure ??= exception;
            }
        }

        if (failure is not null)
        {
            throw failure;
        }
    }

    private async Task UnloadIfLoadedAsync(string model, CancellationToken cancellationToken)
    {
        IReadOnlyList<LlamaCppRouterModel>? router = await _server.GetModelsAsync(cancellationToken);
        if (router?.Any(item => item.Id == model && item.Loaded) == true)
        {
            await _server.UnloadAsync(model, cancellationToken);
        }
    }

    private LlamaCppModel Entry(string model) =>
        _catalogue.FirstOrDefault(entry => string.Equals(entry.Id, model, StringComparison.Ordinal))
        ?? throw new InvalidOperationException($"{model} is not in the llama.cpp model list, so it is not downloaded.");

    private string PathOf(LlamaCppModel entry) => Path.Combine(_runtime.ModelsDirectory, entry.FileName);

    private static long FreeSpaceOf(string folder) =>
        new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder)) ?? folder).AvailableFreeSpace;

    private static string Megabytes(long bytes) => (bytes / 1048576.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
}
