using Microsoft.Extensions.AI;
using TNagy.AIRuntime;
using TNagy.AIRuntime.OpenAICompatible;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Builds the one chat client every AI feature uses. The endpoint is an OpenAI-compatible <c>/v1</c> server (Ollama, or any
/// remote endpoint), and the client comes from TNagy.AIRuntime: it sends the requests, retries them and answers the tool
/// refusals of Ollama. Tool calls stay here, so the function-invocation layer is added on top.
/// </summary>
public static class AiChatClientFactory
{
    /// <summary>The provider id the library reports under; iTerminal only ever has one endpoint in a client.</summary>
    private const string ProviderId = "iterminal";

    /// <param name="options">The configured provider, endpoint and model.</param>
    /// <param name="apiKey">The key for the endpoint, or null when none is configured.</param>
    /// <param name="httpClient">Only for tests: the transport the requests are sent through.</param>
    public static IChatClient Create(AiOptions options, string? apiKey, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Provider == AiProvider.None)
        {
            return new UnavailableChatClient();
        }

        bool isOllama = options.Provider == AiProvider.Ollama;
        var chatOptions = new ChatClientOptions
        {
            // A local model that is still loading answers 500 at once; retrying it only delays the answer, and the tool
            // fallback needs the first refusal to come back directly.
            MaxRetries = isOllama ? 0 : null,
            RetryWithoutToolsOnServerError = isOllama,
            ReasoningEffort = isOllama && options.DisableThinking ? ReasoningEffort.None : null,
        };

        IChatClient inner = Provider(options, apiKey, httpClient).CreateChatClient(options.ModelId, chatOptions);
        return inner.AsBuilder().UseFunctionInvocation().Build();
    }

    /// <summary>
    /// The embedding generator for the document manager's meaning search, on the same endpoint as the chat client.
    /// Null when AI is off or no embedding model is named: the caller then has no meaning search, and nothing is
    /// sent anywhere.
    /// </summary>
    /// <param name="options">The configured provider, endpoint and embedding model.</param>
    /// <param name="apiKey">The key for the endpoint, or null when none is configured.</param>
    /// <param name="httpClient">Only for tests: the transport the requests are sent through.</param>
    public static IEmbeddingGenerator<string, Embedding<float>>? CreateEmbeddingGenerator(AiOptions options, string? apiKey, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Provider == AiProvider.None || string.IsNullOrWhiteSpace(options.EmbeddingModelId))
        {
            return null;
        }

        return Provider(options, apiKey, httpClient).CreateEmbeddingGenerator(options.EmbeddingModelId);
    }

    /// <summary>
    /// The library's client for the configured endpoint. The library owns the HTTP client only when none is given, and it is
    /// not disposed here: the chat client it returns still sends through it.
    /// </summary>
    private static OpenAICompatibleProvider Provider(AiOptions options, string? apiKey, HttpClient? httpClient)
    {
        var endpoint = new OpenAICompatibleOptions(
            ProviderId,
            ProviderId,
            new Uri(options.ApiBaseUrl),
            string.IsNullOrEmpty(apiKey) ? null : apiKey);
        return new OpenAICompatibleProvider(endpoint, httpClient);
    }

    /// <summary>The client registered when AI is off. Nothing reaches it: the availability check says so first.</summary>
    internal sealed class UnavailableChatClient : IChatClient
    {
        private static string Message => iConsole.Localization.UiText.Get("AI.Off", "AI is off (AI:Provider is None).");

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(Message);

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(Message);

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
