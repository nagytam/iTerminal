using iTerminal.Application.AI;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;

namespace iTerminal.Application.DevelopmentStudio.Copilot.Test;

[TestClass]
public class OpenAiConnectionTest
{
    private static AiOptions OllamaChat() => new()
    {
        Provider = AiProvider.Ollama,
        ModelId = "qwen3.5:0.8b",
        ApiKeyEnvVar = "OLLAMA_API_KEY",
        ApiBaseUrl = "http://localhost:11434/v1/",
    };

    private static CopilotOptions WithProvider(CopilotProvider provider, string model = "", string baseUrl = "", string apiKeyEnvVar = "") =>
        CopilotOptions.Defaults with { Provider = provider, Model = model, BaseUrl = baseUrl, ApiKeyEnvVar = apiKeyEnvVar };

    [TestMethod]
    public void TheGitHubAccountHasNoOpenAiConnection()
    {
        Assert.IsNull(OpenAiConnection.Resolve(WithProvider(CopilotProvider.GitHubAccount, baseUrl: "http://x/v1/"), OllamaChat()));
    }

    [TestMethod]
    public void TheDefaultFollowsAnOllamaAiChatWithoutAnySetting()
    {
        OpenAiConnection? connection = OpenAiConnection.Resolve(CopilotOptions.Defaults, OllamaChat());

        Assert.IsNotNull(connection, "the default needs no setting: the AI chat's Ollama connection is taken over");
        Assert.AreEqual("http://localhost:11434/v1/", connection.BaseUrl);
        Assert.AreEqual("qwen3.5:0.8b", connection.Model);
    }

    [TestMethod]
    public void TheDefaultStaysOnTheGitHubAccountWhenTheAiChatIsNotOllama()
    {
        var openAi = new AiOptions { Provider = AiProvider.OpenAI, ApiBaseUrl = "https://api.example.test/v1/" };
        var off = new AiOptions { Provider = AiProvider.None };

        Assert.IsNull(OpenAiConnection.Resolve(CopilotOptions.Defaults, openAi), "an AI key is not sent to a provider the user never chose for Copilot");
        Assert.IsNull(OpenAiConnection.Resolve(CopilotOptions.Defaults, off));
    }

    [TestMethod]
    public void AnExplicitGitHubChoiceOverridesTheOllamaAiChat()
    {
        Assert.IsNull(OpenAiConnection.Resolve(WithProvider(CopilotProvider.GitHubAccount), OllamaChat()));
    }

    [TestMethod]
    public void BlankSettingsTakeTheAiChatsEndpointModelAndKey()
    {
        OpenAiConnection? connection = OpenAiConnection.Resolve(WithProvider(CopilotProvider.OpenAiCompatible), OllamaChat());

        Assert.IsNotNull(connection);
        Assert.AreEqual("http://localhost:11434/v1/", connection.BaseUrl);
        Assert.AreEqual("qwen3.5:0.8b", connection.Model);
        Assert.AreEqual("OLLAMA_API_KEY", connection.ApiKeyEnvVar);
        Assert.IsTrue(connection.UsesAiChatKey);
    }

    [TestMethod]
    public void AnEndpointOfItsOwnDoesNotReceiveTheAiChatsKey()
    {
        OpenAiConnection? connection = OpenAiConnection.Resolve(
            WithProvider(CopilotProvider.OpenAiCompatible, model: "gpt-x", baseUrl: "https://example.test/v1/"), OllamaChat());

        Assert.IsNotNull(connection);
        Assert.AreEqual("https://example.test/v1/", connection.BaseUrl);
        Assert.AreEqual("gpt-x", connection.Model);
        Assert.AreEqual(string.Empty, connection.ApiKeyEnvVar, "the AI chat's variable is not sent to an endpoint the user picked");
        Assert.IsFalse(connection.UsesAiChatKey, "nor the AI chat's password store entry");
    }

    [TestMethod]
    public void AnEndpointOfItsOwnStillTakesTheKeyVariableNamed()
    {
        OpenAiConnection? connection = OpenAiConnection.Resolve(
            WithProvider(CopilotProvider.OpenAiCompatible, baseUrl: "https://example.test/v1/", apiKeyEnvVar: " MY_KEY "), OllamaChat());

        Assert.IsNotNull(connection);
        Assert.AreEqual("MY_KEY", connection.ApiKeyEnvVar);
    }

    [TestMethod]
    public void ProviderConfigUsesTheChatCompletionsWireFormatAndAPlaceholderWithoutAKey()
    {
        var connection = new OpenAiConnection("http://localhost:11434/v1/", "qwen3.5:0.8b", "OLLAMA_API_KEY", true);

        var provider = SdkCopilotRuntime.ToProviderConfig(connection, apiKey: null);

        Assert.AreEqual("openai", provider.Type);
        Assert.AreEqual("chat-completions", provider.WireApi);
        Assert.AreEqual("http://localhost:11434/v1/", provider.BaseUrl);
        Assert.AreEqual("no-api-key-configured", provider.ApiKey, "Ollama ignores the key, but the SDK needs one");
        Assert.AreEqual("secret", SdkCopilotRuntime.ToProviderConfig(connection, "secret").ApiKey);
    }
}
