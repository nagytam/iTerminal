using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// Builds the one chat client every AI feature uses. Each provider is an OpenAI-compatible endpoint reached through
/// <c>Microsoft.Extensions.AI</c>'s OpenAI adapter: Ollama serves <c>/v1</c> itself, so it needs no client of its own.
/// </summary>
public static class AiChatClientFactory
{
    // Ollama ignores the key, but the OpenAI client refuses to send a request without one.
    private const string NoKeyPlaceholder = "no-api-key-configured";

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
        var openAiClient = CreateOpenAiClient(options, apiKey, httpClient);

        IChatClient inner = openAiClient.GetChatClient(options.ModelId).AsIChatClient();
        if (isOllama)
        {
            inner = new ToolFallbackChatClient(inner);
        }

        var builder = inner.AsBuilder();
        if (isOllama && options.DisableThinking)
        {
            builder.ConfigureOptions(chatOptions => chatOptions.Reasoning ??= new ReasoningOptions { Effort = ReasoningEffort.None });
        }

        return builder.UseFunctionInvocation().Build();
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

        return CreateOpenAiClient(options, apiKey, httpClient)
            .GetEmbeddingClient(options.EmbeddingModelId)
            .AsIEmbeddingGenerator();
    }

    private static OpenAIClient CreateOpenAiClient(AiOptions options, string? apiKey, HttpClient? httpClient)
    {
        var clientOptions = new OpenAIClientOptions { Endpoint = new Uri(options.ApiBaseUrl) };
        if (httpClient is not null)
        {
            clientOptions.Transport = new HttpClientPipelineTransport(httpClient);
        }

        if (options.Provider == AiProvider.Ollama)
        {
            // A local model that is still loading answers 500 at once; retrying it three times with back-off only delays
            // the answer, and the fallback below needs the first 500 to come back directly.
            clientOptions.RetryPolicy = new ClientRetryPolicy(maxRetries: 0);
        }

        return new OpenAIClient(
            new ApiKeyCredential(string.IsNullOrEmpty(apiKey) ? NoKeyPlaceholder : apiKey),
            clientOptions);
    }

    /// <summary>
    /// Some Ollama model templates (qwen3.5 at the time of writing) fail to render tool definitions and answer 500.
    /// Such a request is sent again without tools, so the assistant still answers, just without tool calling.
    /// </summary>
    internal sealed class ToolFallbackChatClient(IChatClient inner) : DelegatingChatClient(inner)
    {
        public override async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await base.GetResponseAsync(messages, options, cancellationToken);
            }
            catch (ClientResultException exception) when (exception.Status == 500 && options?.Tools is { Count: > 0 })
            {
                ChatOptions withoutTools = options.Clone();
                withoutTools.Tools = null;
                withoutTools.ToolMode = null;
                return await base.GetResponseAsync(messages, withoutTools, cancellationToken);
            }
        }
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
