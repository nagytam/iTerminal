using iTerminal.Application.AI;
using TNagy.AIRuntime;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// A local platform of TNagy.AIRuntime as an <see cref="ILocalAiServer"/>: install, status, start and stop go to the library's
/// provider. The provider is looked up once in the runtime, so a missing one fails at start-up rather than on first use.
/// </summary>
public abstract class LocalAiServer(LocalAIRuntime runtime, string providerId, string address) : ILocalAiServer
{
    /// <summary>The library's provider for this platform: the chat client, the model operations and the status.</summary>
    public ILocalModelProvider Provider { get; } = runtime.GetProvider(providerId);

    /// <summary>The provider's model lifecycle (load, unload, stop), when the platform has one.</summary>
    public IModelLifecycle? Lifecycle => Provider as IModelLifecycle;

    public abstract string Name { get; }

    public string Address { get; } = address;

    public string BaseUrl { get; } = address.TrimEnd('/') + "/v1/";

    public abstract bool IsSupported { get; }

    public bool IsLocal => new Uri(Address).IsLoopback;

    public async Task<bool> IsInstalledAsync(CancellationToken cancellationToken) =>
        (await Provider.GetStatusAsync(cancellationToken)).IsInstalled;

    public async Task<bool> IsReachableAsync(CancellationToken cancellationToken) =>
        (await Provider.GetStatusAsync(cancellationToken)).IsRunning;

    public Task InstallAsync(CancellationToken cancellationToken) => Provider.InstallAsync(cancellationToken);

    public virtual Task StartAsync(string? model, CancellationToken cancellationToken) => Provider.StartAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) =>
        Lifecycle is { } lifecycle ? lifecycle.StopAsync(cancellationToken) : Task.CompletedTask;
}
