using iTerminal.Application.AI;
using iTerminal.Application.Services.BackgroundStart;
using iTerminal.Presentation.AI;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// The Ollama server the AI bar uses, kept running through TNagy.AIRuntime. It starts when the background start of the local AI
/// server allows it (the AI bar, or as configured), and is wanted whatever model is active.
/// </summary>
public class OllamaServerJob(
    IOllamaAiServer server,
    IAiChatService chatService,
    AiChatModel model,
    IAiModelSelection selection,
    Serilog.ILogger logger,
    IBackgroundStartService backgroundStart) : LocalAiServerJob(server, chatService, model, selection, logger)
{
    protected override bool IsWanted(AiModelChoice active) => true;

    protected override Task BeforeStartAsync(CancellationToken cancellationToken) =>
        backgroundStart.WaitForStartAsync(BackgroundServices.OllamaServer, cancellationToken);
}
