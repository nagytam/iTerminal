using System.Text.Json;
using iTerminal.Application.AI;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.AI;
using Microsoft.Extensions.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiModelSelectionTest
{
    private static readonly AiOptions Configured = new()
    {
        Provider = AiProvider.Ollama,
        ModelId = "llama3.2:latest",
        ApiBaseUrl = "http://localhost:11434/v1/",
        ApiKeyEnvVar = string.Empty,
    };

    /// <summary>A chat client that does nothing; the tests only check which one is in place.</summary>
    private sealed class NamedClient(string name) : IChatClient
    {
        public string Name { get; } = name;

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private static Mock<ISettingsService> Settings(string? stored = null)
    {
        var settings = new Mock<ISettingsService>();
        settings.Setup(s => s.Get(AiModelSelection.SettingsKey)).Returns(stored);
        return settings;
    }

    [TestMethod]
    public void WithNothingSavedTheConfiguredModelIsActive()
    {
        var settings = Settings();
        var selection = new AiModelSelection(Configured, settings.Object, new SwitchableChatClient(new NamedClient("first")), _ => new NamedClient("unused"));

        // On a Mac the configured Ollama default is replaced by the MLX model the chat starts with.
        string source = OperatingSystem.IsMacOS() ? LocalAiSources.Mlx : "Ollama";
        Assert.AreEqual(OperatingSystem.IsMacOS() ? LocalAiSources.DefaultMlxModel : "llama3.2:latest", selection.Active.ModelId);
        Assert.AreEqual(source, selection.Active.SourceName);
        Assert.AreEqual(selection.Active.ModelId, selection.EffectiveOptions.ModelId);
    }

    [TestMethod]
    public void ActivatingSwapsTheClientKeepsTheChoiceAndSavesIt()
    {
        var settings = Settings();
        var client = new SwitchableChatClient(new NamedClient("first"));
        var selection = new AiModelSelection(Configured, settings.Object, client, choice => new NamedClient(choice.ModelId));
        var choice = new AiModelChoice("Lab", AiProvider.OpenAI, "https://lab.example/v1/", "mistral", "LAB_KEY");

        selection.Activate(choice);

        Assert.AreEqual("mistral", ((NamedClient)client.Current).Name);
        Assert.AreEqual(choice, selection.Active);
        Assert.AreEqual("https://lab.example/v1/", selection.EffectiveOptions.ApiBaseUrl);
        Assert.AreEqual("LAB_KEY", selection.EffectiveOptions.ApiKeyEnvVar);
        settings.Verify(s => s.Set(AiModelSelection.SettingsKey, It.Is<string>(text => text.Contains("mistral"))), Times.Once);
        settings.Verify(s => s.Write(), Times.Once);
    }

    [TestMethod]
    public void TheSavedChoiceIsRestoredAtStartUp()
    {
        var saved = new AiModelChoice("Lab", AiProvider.OpenAI, "https://lab.example/v1/", "mistral", "LAB_KEY");
        var settings = Settings(JsonSerializer.Serialize(saved));

        AiModelChoice initial = AiModelSelection.InitialChoice(Configured, settings.Object);

        Assert.AreEqual(saved, initial);
    }

    [TestMethod]
    public void ADamagedSavedChoiceFallsBackToTheConfiguredModel()
    {
        var settings = Settings("{not json");

        AiModelChoice initial = AiModelSelection.InitialChoice(Configured, settings.Object);

        Assert.AreEqual(OperatingSystem.IsMacOS() ? LocalAiSources.DefaultMlxModel : "llama3.2:latest", initial.ModelId);
    }

    [TestMethod]
    public void ApplyToKeepsTheOptionsTheChoiceDoesNotName()
    {
        var baseOptions = new AiOptions { LocalBaseUrl = "http://other:11434/v1/", EmbeddingModelId = "nomic-embed-text", DisableThinking = true };
        var choice = new AiModelChoice("Ollama", AiProvider.Ollama, "http://localhost:11434/v1/", "qwen3:8b", string.Empty);

        AiOptions effective = choice.ApplyTo(baseOptions);

        Assert.AreEqual("qwen3:8b", effective.ModelId);
        Assert.AreEqual("http://other:11434/v1/", effective.LocalBaseUrl);
        Assert.AreEqual("nomic-embed-text", effective.EmbeddingModelId);
        Assert.IsTrue(effective.DisableThinking);
    }
}
