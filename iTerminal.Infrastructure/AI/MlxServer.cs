using TNagy.AIRuntime;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The MLX platform (mlx-lm), run by TNagy.AIRuntime on Apple silicon Macs: mlx-lm is installed into its own virtual environment,
/// and <c>mlx_lm.server</c> serves one model at a time. Loading a model starts the server with it.
/// </summary>
public sealed class MlxServer(LocalAIRuntime runtime) : LocalAiServer(runtime, LocalAiRuntimeFactory.MlxProviderId, LocalAiSources.MlxAddress), IMlxAiServer
{
    public override string Name => LocalAiSources.Mlx;

    public override bool IsSupported => OperatingSystem.IsMacOS() && System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.Arm64;

    /// <summary>
    /// Loads the model into the server, which starts it with the model. A model that is not downloaded yet is not loaded here:
    /// the start-up job does not fetch gigabytes on its own, so the model is downloaded from the AI model dialog first.
    /// </summary>
    public override async Task StartAsync(string? model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException("An MLX model is named when the server starts.");
        }

        IReadOnlyList<LocalModelInfo> downloaded = await Provider.ListModelsAsync(cancellationToken);
        if (!downloaded.Any(info => string.Equals(info.Name, model, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"{model} is not downloaded: download it from the AI model dialog first.");
        }

        IModelLifecycle lifecycle = Lifecycle ?? throw new InvalidOperationException("The MLX platform cannot load models.");
        await lifecycle.LoadModelAsync(model, null, cancellationToken);
    }
}
