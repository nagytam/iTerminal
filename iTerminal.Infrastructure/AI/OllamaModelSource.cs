using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>The Ollama platform's models, through TNagy.AIRuntime. The names offered for download are fixed here.</summary>
public sealed class OllamaModelSource(OllamaServer server) : LibraryModelSource(server, AiProvider.Ollama, Suggested)
{
    private static readonly string[] Suggested = ["qwen3.5:0.8b", "qwen3", "llama3.2", "gemma3", "nomic-embed-text"];
}
