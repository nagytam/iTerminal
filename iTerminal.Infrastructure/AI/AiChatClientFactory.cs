using System.ClientModel;
using System.ClientModel.Primitives;
using System.Runtime.CompilerServices;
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
    /// Two Ollama refusals are answered by sending the request again without tools, so the assistant still answers,
    /// just without tool calling:
    /// <list type="bullet">
    /// <item>500: some model templates (qwen3.5 at the time of writing) fail to render tool definitions.</item>
    /// <item>400: the tool definitions push the prompt past the server's context length (Ollama's default is 4096
    /// tokens, and the OpenAI-compatible endpoint cannot raise it per request), so even a short message is refused.</item>
    /// </list>
    /// The streaming path, which the AI bar uses, gets the same fallback as the one-shot path.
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
            catch (ClientResultException exception) when (IsRefusedWithTools(exception, options))
            {
                return await base.GetResponseAsync(messages, WithoutTools(options), cancellationToken);
            }
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            // The refusal arrives on the first read, before any text, so only that first read is guarded.
            await using IAsyncEnumerator<ChatResponseUpdate> updates =
                base.GetStreamingResponseAsync(messages, options, cancellationToken).GetAsyncEnumerator(cancellationToken);

            bool retry = false;
            bool started = false;
            try
            {
                started = await updates.MoveNextAsync();
            }
            catch (ClientResultException exception) when (IsRefusedWithTools(exception, options))
            {
                retry = true;
            }

            if (retry)
            {
                await foreach (ChatResponseUpdate update in base.GetStreamingResponseAsync(messages, WithoutTools(options), cancellationToken))
                {
                    yield return update;
                }

                yield break;
            }

            while (started)
            {
                yield return updates.Current;
                started = await updates.MoveNextAsync();
            }
        }

        private static bool IsRefusedWithTools(ClientResultException exception, ChatOptions? options) =>
            exception.Status is 400 or 500 && options?.Tools is { Count: > 0 };

        private static ChatOptions? WithoutTools(ChatOptions? options)
        {
            if (options is null)
            {
                return null;
            }

            ChatOptions withoutTools = options.Clone();
            withoutTools.Tools = null;
            withoutTools.ToolMode = null;
            return withoutTools;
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
