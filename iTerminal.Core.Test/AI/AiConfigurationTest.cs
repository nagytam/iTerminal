using iTerminal.Application.AI;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.AI;
using iTerminal.Presentation.AI;
using Microsoft.Extensions.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiConfigurationTest
{
    [TestMethod]
    [DataRow("http://192.168.1.5:8080/v1/", true)]
    [DataRow("http://localhost:11434/v1/", false)]
    [DataRow("https://api.example.com/v1/", false)]
    public void Plain_http_to_another_machine_is_told_apart(string url, bool expected) =>
        Assert.AreEqual(expected, AiEndpoint.IsUnencryptedRemote(url));

    [TestMethod]
    public void Choosing_a_model_keeps_the_configured_llama_server()
    {
        var configured = new AiOptions { LlamaCppBaseUrl = "http://127.0.0.1:1234/v1/" };

        AiOptions effective = new AiModelChoice("Ollama", AiProvider.Ollama, "http://localhost:11434/v1/", "m", "").ApplyTo(configured);

        Assert.AreEqual(configured.LlamaCppBaseUrl, effective.LlamaCppBaseUrl);
    }

    [TestMethod]
    public void A_long_server_answer_is_cut_and_a_short_one_is_left_alone()
    {
        object short_ = new TextContent("fine");

        Assert.AreSame(short_, AiExtensions.Bounded(short_));
        string cut = (string)AiExtensions.Bounded(new string('x', AiExtensions.MaxResultChars + 5))!;
        StringAssert.Contains(cut, "5 more characters");
    }

    [TestMethod]
    public async Task The_availability_check_uses_the_key_in_the_password_store()
    {
        var passwords = new Mock<IPasswordManager>();
        var options = new AiOptions { Provider = AiProvider.OpenAI, ApiBaseUrl = "http://127.0.0.1:1/v1/", ApiKeyEnvVar = "ITERMINAL_TEST_NO_SUCH_KEY" };
        var service = new AiChatService(
            Mock.Of<IChatClient>(), Mock.Of<iConsole.Interfaces.IContentModelService>(), Mock.Of<IUiService>(),
            Microsoft.Extensions.Options.Options.Create(options), passwords: passwords.Object);

        await service.CheckAvailabilityAsync(new AiChatModel());

        passwords.Verify(p => p.GetSecret(AiOptions.ApiKeyPasswordId), Times.Once);
    }
}
