using System.Net;
using iTerminal.Infrastructure.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class OpenAiModelSourceTest
{
    /// <summary>Answers every request with the given body, or fails the request when none is given.</summary>
    private sealed class StubHandler(string? body) : HttpMessageHandler
    {
        public List<Uri> Requested { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requested.Add(request.RequestUri!);
            if (body is null)
            {
                throw new HttpRequestException("no server");
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }

    private static OpenAiModelSource Source(HttpMessageHandler handler) =>
        new("Lab", "https://lab.example/v1/", "LAB_KEY", () => null, new HttpClient(handler));

    [TestMethod]
    public async Task ListsTheIdsOfTheEndpointsModels()
    {
        var handler = new StubHandler("""{"data":[{"id":"mistral"},{"id":"qwen"}]}""");
        var source = Source(handler);

        var models = await source.ListModelsAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "mistral", "qwen" }, models.Select(model => model.Name).ToArray());
        Assert.AreEqual("https://lab.example/v1/models", handler.Requested.Single().ToString());
    }

    [TestMethod]
    public async Task AnEndpointThatDoesNotAnswerIsNotRunning()
    {
        var status = await Source(new StubHandler(null)).GetStatusAsync(CancellationToken.None);

        Assert.IsFalse(status.Reachable);
    }

    [TestMethod]
    public async Task AnEndpointThatAnswersIsRunning()
    {
        var status = await Source(new StubHandler("""{"data":[]}""")).GetStatusAsync(CancellationToken.None);

        Assert.IsTrue(status.Reachable);
    }

    [TestMethod]
    public void ARemoteSourceCannotDownloadDeleteOrLoadModels()
    {
        var source = Source(new StubHandler("{}"));

        Assert.IsFalse(source.CanManageModels);
        Assert.ThrowsExactly<InvalidOperationException>(() => source.DeleteModelAsync("mistral", CancellationToken.None).GetAwaiter().GetResult());
        Assert.ThrowsExactly<InvalidOperationException>(() => source.PullModelAsync("mistral", null, CancellationToken.None).GetAwaiter().GetResult());
        Assert.ThrowsExactly<InvalidOperationException>(() => source.LoadModelAsync("mistral", CancellationToken.None).GetAwaiter().GetResult());
    }
}
