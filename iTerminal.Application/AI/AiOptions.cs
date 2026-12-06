namespace iTerminal.Application.AI;

public enum AiProvider
{
    /// <summary>No AI at all: the prompt bar says it is off, nothing is started, and Ollama is never offered.</summary>
    None,

    /// <summary>A local Ollama server, reached through its OpenAI-compatible endpoint. Needs no key; iTerminal can download and run it.</summary>
    Ollama,

    /// <summary>Any OpenAI-compatible API, with the key taken from <see cref="AiOptions.ApiKeyEnvVar"/> or the password store.</summary>
    OpenAI,
}

public class AiOptions
{
    public AiProvider Provider { get; set; } = AiProvider.Ollama;
    public string ModelId { get; set; } = "claude-opus-4-5-20251101";

    /// <summary>
    /// The embedding model behind the document manager's meaning search, served by the same endpoint as the chat model
    /// (Ollama: <c>/v1/embeddings</c>, e.g. <c>nomic-embed-text</c>). Empty turns meaning search off; iTerminal never
    /// downloads it, so the model has to be pulled first.
    /// <para>
    /// Once this is set, the text of every document in the documents folder is sent to that endpoint on each scan, not only
    /// what is asked about. Leave it empty unless the endpoint is one you are content to send your documents to. Ollama on
    /// this machine keeps them local.
    /// </para>
    /// </summary>
    public string EmbeddingModelId { get; set; } = string.Empty;
    public string ApiKeyEnvVar { get; set; } = "ANTHROPIC_API_KEY";

    /// <summary>The password manager entry the key is kept under when the environment variable is not set.</summary>
    #pragma warning disable S2068 // Not a credential: an identifier or a fixed placeholder, not a secret.
    public const string ApiKeyPasswordId = "ai:api-key";
    #pragma warning restore S2068
    public string ApiBaseUrl { get; set; } = "https://api.anthropic.com/v1/";

    /// <summary>
    /// The local Ollama server listed as a model source in the AI model dialog, whatever the chat provider is. When the
    /// provider is Ollama, <see cref="ApiBaseUrl"/> is used instead.
    /// </summary>
    public string LocalBaseUrl { get; set; } = "http://localhost:11434/v1/";

    /// <summary>
    /// The llama.cpp server (router mode) the llama.cpp models are chatted through. Started by iTerminal only for a loopback
    /// address, and only while a llama.cpp model is the active one; a server that already answers there is used as it is.
    /// </summary>
    public string LlamaCppBaseUrl { get; set; } = "http://127.0.0.1:9931/v1/";

    /// <summary>
    /// Remote OpenAI-compatible endpoints listed as model sources in the AI model dialog. They can be selected as the chat
    /// model's endpoint; their models are not downloaded, deleted or loaded here.
    /// </summary>
    public List<AiRemoteSourceOptions> Sources { get; set; } = [];
    public int BarHeight { get; set; } = 5;
    // When true, the Ollama provider asks for no reasoning (reasoning_effort "none") so reasoning models
    // (e.g. qwen3.5) don't spend a long time generating chain-of-thought before replying. Ignored by the
    // OpenAI provider, whose models may not accept the parameter.
    public bool DisableThinking { get; set; } = false;
}

/// <summary>A remote OpenAI-compatible endpoint: its name in the dialog, its base URL and the environment variable its key is in.</summary>
public class AiRemoteSourceOptions
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The environment variable holding the key; empty when the endpoint needs none. The password store is asked next, under <c>ai:source:{Name}</c>.</summary>
    public string ApiKeyEnvVar { get; set; } = string.Empty;
}
