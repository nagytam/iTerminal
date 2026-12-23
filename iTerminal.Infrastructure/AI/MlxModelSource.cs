using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The MLX platform's models, through TNagy.AIRuntime: Hugging Face repositories from the mlx-community, downloaded into the
/// Hugging Face cache. The chat reaches a model through the library's own chat client (see the composition root).
/// </summary>
public sealed class MlxModelSource(MlxServer server) : LibraryModelSource(server, AiProvider.OpenAI, Suggested)
{
    private static readonly string[] Suggested =
    [
        LocalAiSources.DefaultMlxModel,
        "mlx-community/Qwen2.5-3B-Instruct-4bit",
        "mlx-community/Qwen2.5-7B-Instruct-4bit",
    ];
}
