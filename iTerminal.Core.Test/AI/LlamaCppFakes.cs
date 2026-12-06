using iTerminal.Application.AI;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Core.Test.AI;

/// <summary>A llama.cpp server that records what is asked of it and never starts a process.</summary>
internal sealed class FakeLlamaCppServer : ILlamaCppServer
{
    public string Address => "http://127.0.0.1:9931";

    public string BaseUrl => "http://127.0.0.1:9931/v1/";

    public bool IsLocal { get; set; } = true;

    public bool StartedByUs { get; set; }

    /// <summary>The router's models; null while no router answers.</summary>
    public IReadOnlyList<LlamaCppRouterModel>? Models { get; set; }

    public List<string> Calls { get; } = [];

    public bool InUse => _users > 0;

    private int _users;

    public IDisposable Use()
    {
        _users++;
        return new Releaser(() => _users--);
    }

    private sealed class Releaser(Action release) : IDisposable
    {
        public void Dispose() => release();
    }

    public Task<IReadOnlyList<LlamaCppRouterModel>?> GetModelsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Models);

    public Task<bool> EnsureRunningAsync(string binaryPath, string modelsDirectory, CancellationToken cancellationToken)
    {
        Calls.Add("ensure:" + binaryPath);
        Models = [];
        StartedByUs = true;
        return Task.FromResult(true);
    }

    public Task LoadAsync(string model, CancellationToken cancellationToken)
    {
        Calls.Add("load:" + model);
        return Task.CompletedTask;
    }

    public Task UnloadAsync(string model, CancellationToken cancellationToken)
    {
        Calls.Add("unload:" + model);
        return Task.CompletedTask;
    }

    public void Stop()
    {
        Calls.Add("stop");
        StartedByUs = false;
    }

    public bool StopIfIdle()
    {
        if (InUse)
        {
            return false;
        }

        Stop();
        return true;
    }

    public Task RestartIfStartedAsync(CancellationToken cancellationToken)
    {
        if (StartedByUs)
        {
            Calls.Add("restart");
        }

        return Task.CompletedTask;
    }
}

/// <summary>The llama.cpp runtime with a chosen program (or none) and a models folder.</summary>
internal sealed class FakeLlamaCppRuntime(string modelsDirectory) : ILlamaCppRuntimeDependency
{
    public string? Binary { get; set; }

    public string ModelsDirectory => modelsDirectory;

    public string Id => "llamacpp";

    public string Name => "llama.cpp";

    public string Purpose => "A test stand-in";

    public string ExpectedVersion => "0.0.13030";

    public bool IsCompatible(Version version) => version == new Version(0, 0, 13030);

    public string? InstalledVersion() => Binary is null ? null : "0.0.13030";

    public string? BinaryPath() => Binary;

    public Task<IReadOnlyList<string>> ListVersionsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

    public Task InstallAsync(string version, IProgress<string> progress, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The fake does not install.");

    public void Activate()
    {
    }

    public void Invalidate()
    {
    }
}
