using iTerminal.Application.AI;
using iTerminal.Presentation.AI;

namespace iTerminal.Presentation.Jobs;

/// <summary>
/// The MLX server, kept up while an MLX model is the active one. The server loads that model when it starts; the chat client
/// also switches the model per request, so the job's part is only to start the first load and to report reachability.
/// </summary>
public class MlxServerJob(
    IMlxAiServer server,
    IAiChatService chatService,
    AiChatModel model,
    IAiModelSelection selection,
    Serilog.ILogger logger) : LocalAiServerJob(server, chatService, model, selection, logger)
{
    // Named by its source and by its address together, so a remote endpoint that is only called MLX does not start this server.
    protected override bool IsWanted(AiModelChoice active) => active.SourceName == LocalAiSources.Mlx && active.BaseUrl == server.BaseUrl;
}
