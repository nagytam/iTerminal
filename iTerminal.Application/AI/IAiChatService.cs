namespace iTerminal.Application.AI;

public interface IAiChatService
{
    Task CheckAvailabilityAsync(AiChatModel model);
    Task SendMessageAsync(AiChatModel model, CancellationToken ct = default);

    /// <summary>The tools iTerminal itself offers the model, whether or not they are turned on.</summary>
    IReadOnlyList<Microsoft.Extensions.AI.AITool> BuiltInTools => [];
}
