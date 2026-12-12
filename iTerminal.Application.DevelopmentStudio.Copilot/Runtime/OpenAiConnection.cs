using iTerminal.Application.AI;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Runtime;

/// <summary>
/// The OpenAI-compatible connection the Copilot agent runs on (bring-your-own-key): the endpoint, the model, and where the key comes from.
/// Blank settings take the AI chat's: with Ollama configured for the AI bar, the Copilot agent then runs on the same local model.
/// The AI chat's key is used only when the endpoint is the AI chat's too, so the key never goes to an endpoint the user picked elsewhere.
/// </summary>
/// <param name="BaseUrl">The endpoint, ending in <c>/v1/</c> for Ollama and the OpenAI API.</param>
/// <param name="Model">The model name at the endpoint.</param>
/// <param name="ApiKeyEnvVar">The environment variable holding the key; empty when the endpoint needs none.</param>
/// <param name="UsesAiChatKey">True when the key may also come from the AI chat's password store entry.</param>
public sealed record OpenAiConnection(string BaseUrl, string Model, string ApiKeyEnvVar, bool UsesAiChatKey)
{
    /// <summary>
    /// The connection the options name, or null when the model comes from the GitHub account. <paramref name="ai"/> supplies the blanks.
    /// <see cref="CopilotProvider.FollowAiChat"/> is an OpenAI-compatible connection only when the AI chat runs on Ollama.
    /// </summary>
    public static OpenAiConnection? Resolve(CopilotOptions options, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(ai);
        if (!UsesOpenAiConnection(options.Provider, ai)) return null;

        bool inheritsEndpoint = string.IsNullOrWhiteSpace(options.BaseUrl);
        string baseUrl = inheritsEndpoint ? ai.ApiBaseUrl : options.BaseUrl.Trim();
        string model = string.IsNullOrWhiteSpace(options.Model) ? ai.ModelId : options.Model.Trim();
        string envVar = options.ApiKeyEnvVar.Trim();
        if (envVar.Length == 0 && inheritsEndpoint) envVar = ai.ApiKeyEnvVar;
        return new OpenAiConnection(baseUrl, model, envVar, inheritsEndpoint);
    }

    /// <summary>Whether the session's model is served by an OpenAI-compatible endpoint, given the provider the settings name and the AI chat.</summary>
    public static bool UsesOpenAiConnection(CopilotProvider provider, AiOptions ai) => provider switch
    {
        CopilotProvider.OpenAiCompatible => true,
        CopilotProvider.FollowAiChat => ai.Provider == AiProvider.Ollama,
        _ => false,
    };
}
