using iTerminal.Application.AI;
using Microsoft.Extensions.Options;
using TNagy.AIRuntime;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The Ollama platform, run by TNagy.AIRuntime: the program is downloaded into the data folder (pinned release) and its
/// server started on the configured local address. Models are managed through the library's native API.
/// </summary>
public sealed class OllamaServer(LocalAIRuntime runtime, IOptions<AiOptions> options) : LocalAiServer(runtime, LocalAiRuntimeFactory.OllamaProviderId, LocalAiRuntimeFactory.OllamaAddress(options.Value)), IOllamaAiServer
{
    public override string Name => LocalAiSources.Ollama;

    public override bool IsSupported => true;
}
