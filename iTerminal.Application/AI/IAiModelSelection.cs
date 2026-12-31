namespace iTerminal.Application.AI;

/// <summary>
/// The model the chat and the AI bar use. It is chosen in the AI model dialog: a source (local Ollama or a remote
/// OpenAI-compatible endpoint) and one of its models. The choice is kept across restarts and takes effect at once.
/// </summary>
public interface IAiModelSelection
{
    /// <summary>The choice in effect now.</summary>
    AiModelChoice Active { get; }

    /// <summary>The configured options with the active choice's provider, endpoint, model and key variable applied.</summary>
    AiOptions EffectiveOptions { get; }

    /// <summary>Makes the choice the active one, rebuilds the chat client on it and keeps it for the next start.</summary>
    void Activate(AiModelChoice choice);
}

/// <summary>
/// One selectable model: the source it is on (its name), the provider that reaches it, the endpoint, the model's name
/// and the environment variable of the endpoint's key.
/// </summary>
public sealed record AiModelChoice(string SourceName, AiProvider Provider, string BaseUrl, string ModelId, string ApiKeyEnvVar)
{
    /// <summary>The options with this choice's provider, endpoint, model and key variable; everything else is kept.</summary>
    public AiOptions ApplyTo(AiOptions baseOptions)
    {
        ArgumentNullException.ThrowIfNull(baseOptions);
        return new AiOptions
        {
            Provider = Provider,
            ModelId = ModelId,
            ApiBaseUrl = BaseUrl,
            ApiKeyEnvVar = ApiKeyEnvVar,
            LocalBaseUrl = baseOptions.LocalBaseUrl,
            LlamaCppBaseUrl = baseOptions.LlamaCppBaseUrl,
            Sources = baseOptions.Sources,
            EmbeddingModelId = baseOptions.EmbeddingModelId,
            BarHeight = baseOptions.BarHeight,
            DisableThinking = baseOptions.DisableThinking,
        };
    }
}
