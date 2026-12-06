using iTerminal.Application.Services.BackgroundStart;
using iConsole.Jobs;
using iTerminal.Application.AI;
using iTerminal.Presentation.AI;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// Keeps the llama.cpp server running while the active AI model is a llama.cpp one. When another model is activated, the
/// server it started is stopped once no model is loaded in it and no dialog operation holds it: a model the person loaded
/// stays loaded until they unload it or the application shuts down. A router that already answers is used as it is. The chat
/// availability is checked again whenever the server becomes reachable or stops answering, as the Ollama job does.
/// </summary>
/// <remarks>
/// The active choice is recognised by its source name and base URL together: a remote endpoint that happens to be called
/// <c>llama.cpp</c> does not start the local server.
/// </remarks>
public class LlamaCppServerJob(
    ILlamaCppServer server,
    IAiModelSelection selection,
    IEnumerable<IRuntimeDependency> runtimeDependencies,
    IAiChatService chatService,
    AiChatModel model,
    Serilog.ILogger logger) : Job
{
    internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    internal static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(1);

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        ILlamaCppRuntimeDependency? dependency = runtimeDependencies.OfType<ILlamaCppRuntimeDependency>().FirstOrDefault();
        if (dependency is null || !server.IsLocal)
        {
            return;
        }

        bool? wasReachable = null;
        DateTime retryAt = DateTime.MinValue;
        bool reportedMissing = false;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                bool wanted = IsActiveLlamaCpp();
                string? binary = wanted ? dependency.BinaryPath() : null;
                IReadOnlyList<LlamaCppRouterModel>? router = await server.GetModelsAsync(cancellationToken);
                bool reachable = router is not null;
                bool modelLoaded = router?.Any(model => model.Loaded) == true;

                if (wanted && binary is null && !reportedMissing)
                {
                    reportedMissing = true;
                    logger.Warning("The active AI model is a llama.cpp one, but llama.cpp is not installed");
                }

                if (wanted && binary is not null && !reachable && DateTime.UtcNow >= retryAt)
                {
                    try
                    {
                        // Returns at once when a router already answers, or once the one started answers; it is then asked again.
                        await server.EnsureRunningAsync(binary, dependency.ModelsDirectory, cancellationToken);
                        reachable = await server.GetModelsAsync(cancellationToken) is not null;
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // Not retried for a minute: a program that fails to start would otherwise be started every few seconds.
                        retryAt = DateTime.UtcNow + RetryAfterFailure;
                        logger.Warning(exception, "The llama.cpp server could not be started");
                    }
                }
                else if (!wanted && !modelLoaded)
                {
                    // A load, a download or a delete in the dialog holds the server, and a model still in memory keeps it: the
                    // check and the stop are one step in the server, so an operation that starts meanwhile is not cut off.
                    reportedMissing = false;
                    server.StopIfIdle();
                }

                if (reachable != wasReachable)
                {
                    wasReachable = reachable;
                    await chatService.CheckAvailabilityAsync(model);
                }

                await Task.Delay(PollInterval, cancellationToken);

                // A window in the background does not need the server watched; it is checked again when focus returns.
                await iConsole.Services.TerminalFocus.Current.WaitForFocusAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown.
        }
        finally
        {
            server.Stop();
        }
    }

    private bool IsActiveLlamaCpp()
    {
        AiModelChoice active = selection.Active;
        return active.SourceName == LlamaCppSource.Name && active.BaseUrl == server.BaseUrl;
    }
}
