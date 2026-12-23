using iConsole.Jobs;
using iTerminal.Application.AI;
using iTerminal.Presentation.AI;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// Keeps a local AI platform (Ollama, or MLX on a Mac) running while the application runs, through TNagy.AIRuntime. When it is
/// wanted and nothing answers, it is started (when installed) and retried after a minute if that fails. The AI bar is checked
/// again whenever the platform becomes reachable or stops answering, because a server that comes up later would otherwise leave
/// the bar saying it is unreachable. The server this application started is stopped on shutdown; one that was already running
/// is left alone.
/// </summary>
public abstract class LocalAiServerJob(
    ILocalAiServer server,
    IAiChatService chatService,
    AiChatModel model,
    IAiModelSelection selection,
    Serilog.ILogger logger) : Job
{
    internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    internal static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(1);

    /// <summary>Whether the platform should be running for the active choice of model (the choice may name another platform).</summary>
    protected abstract bool IsWanted(AiModelChoice active);

    /// <summary>Waits for whatever gates the start (the Ollama job waits for its configured start). Returns when the job may start.</summary>
    protected virtual Task BeforeStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!server.IsLocal || !server.IsSupported)
        {
            return;
        }

        await BeforeStartAsync(cancellationToken);

        bool? wasReachable = null;
        DateTime retryAt = DateTime.MinValue;
        bool reportedMissing = false;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                AiModelChoice active = selection.Active;
                bool wanted = IsWanted(active);
                bool reachable = await server.IsReachableAsync(cancellationToken);

                if (wanted && !reachable && DateTime.UtcNow >= retryAt)
                {
                    if (await server.IsInstalledAsync(cancellationToken))
                    {
                        try
                        {
                            await server.StartAsync(active.ModelId, cancellationToken);
                            reachable = await server.IsReachableAsync(cancellationToken);
                        }
                        catch (Exception exception) when (exception is not OperationCanceledException)
                        {
                            // Not retried for a minute: a program that fails to start would otherwise be started every few seconds.
                            retryAt = DateTime.UtcNow + RetryAfterFailure;
                            logger.Warning(exception, "The {Server} server could not be started", server.Name);
                        }
                    }
                    else if (!reportedMissing)
                    {
                        reportedMissing = true;
                        logger.Warning("The active AI model is on {Server}, which is not installed", server.Name);
                    }
                }

                if (reachable)
                {
                    reportedMissing = false;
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
            try
            {
                await server.StopAsync(CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.Warning(exception, "The {Server} server could not be stopped", server.Name);
            }
        }
    }
}
