using System.Net;
using System.Text;
using iTerminal.Core.Test.Helper;
using iTerminal.Application.AI;
using iTerminal.Infrastructure.AI;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class LlamaCppServerTest
{
    private const string Router = """
        { "object": "list", "data": [
          { "id": "tiny", "status": { "value": "loaded" } },
          { "id": "other", "status": { "value": "unloaded" } }
        ] }
        """;

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(string Path, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!.AbsolutePath, body));
            return respond(request);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private static LlamaCppServer Server(HttpMessageHandler handler, string baseUrl = "http://127.0.0.1:9931/v1/") =>
        new(new Uri(baseUrl), new HttpClient(handler));

    [TestMethod]
    public async Task GetModels_ReadsTheRouterAndSaysNothingForAnythingElse()
    {
        var router = Server(new StubHandler(_ => Json(HttpStatusCode.OK, Router)));
        IReadOnlyList<LlamaCppRouterModel>? models = await router.GetModelsAsync(CancellationToken.None);

        Assert.AreEqual("tiny", models![0].Id);
        Assert.IsTrue(models[0].Loaded);
        Assert.IsFalse(models[1].Loaded);

        var notRouter = Server(new StubHandler(_ => Json(HttpStatusCode.OK, """{ "object": "list" }""")));
        Assert.IsNull(await notRouter.GetModelsAsync(CancellationToken.None), "A JSON answer without the router's status is not a router.");

        var missing = Server(new StubHandler(_ => Json(HttpStatusCode.NotFound, "{}")));
        Assert.IsNull(await missing.GetModelsAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task GetModels_KeepsAnEntryWithoutAStatusAsNotLoaded()
    {
        var server = Server(new StubHandler(_ => Json(HttpStatusCode.OK, """{ "data": [ { "id": "tiny" } ] }""")));

        IReadOnlyList<LlamaCppRouterModel>? models = await server.GetModelsAsync(CancellationToken.None);

        Assert.AreEqual("tiny", models![0].Id);
        Assert.IsFalse(models[0].Loaded);
    }

    [TestMethod]
    public async Task EnsureRunning_AdoptsARouterThatAlreadyAnswersAndNeverStopsIt()
    {
        var server = Server(new StubHandler(_ => Json(HttpStatusCode.OK, Router)));

        bool started = await server.EnsureRunningAsync("/opt/llama/llama-server", "/models", CancellationToken.None);

        Assert.IsFalse(started);
        Assert.IsFalse(server.StartedByUs);
        server.Stop();
        Assert.IsFalse(server.StartedByUs);
    }

    [TestMethod]
    public async Task EnsureRunning_ReportsAnotherProgramOnThePortAsTakenAndStartsNothing()
    {
        var handler = new StubHandler(request => request.RequestUri!.AbsolutePath == "/"
            ? Json(HttpStatusCode.OK, "<html/>")
            : Json(HttpStatusCode.NotFound, "{}"));
        var server = Server(handler);

        InvalidOperationException error = await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.EnsureRunningAsync("/opt/llama/llama-server", "/models", CancellationToken.None));

        StringAssert.Contains(error.Message, "Another program");
        Assert.IsFalse(server.StartedByUs);
    }

    [TestMethod]
    public async Task EnsureRunning_NeverStartsAServerOnAnAddressThatIsNotThisComputer()
    {
        var server = Server(new StubHandler(_ => throw new HttpRequestException("unreachable")), "http://192.0.2.10:9931/v1/");

        Assert.IsFalse(server.IsLocal);
        InvalidOperationException error = await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.EnsureRunningAsync("/opt/llama/llama-server", "/models", CancellationToken.None));

        StringAssert.Contains(error.Message, "not this computer");
    }

    [TestMethod]
    public async Task LoadAsync_PostsTheModelIdToTheLoadRoute()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """{ "success": true }"""));
        await Server(handler).LoadAsync("tiny", CancellationToken.None);

        Assert.AreEqual("/models/load", handler.Requests.Single().Path);
        StringAssert.Contains(handler.Requests.Single().Body, "\"model\":\"tiny\"");
    }

    [TestMethod]
    public async Task UnloadAsync_TreatsAModelThatIsNotRunningAsAlreadyUnloaded()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.BadRequest, """{ "error": { "code": 400, "message": "model is not running" } }"""));

        await Server(handler).UnloadAsync("tiny", CancellationToken.None);
    }

    [TestMethod]
    public async Task LoadAsync_ReportsARouterThatRefusesTheModel()
    {
        var server = Server(new StubHandler(_ => Json(HttpStatusCode.NotFound, """{ "error": "unknown model" }""")));

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() => server.LoadAsync("nope", CancellationToken.None));
    }

    [TestMethod]
    public void Stop_WithNothingStartedDoesNothing()
    {
        var server = Server(new StubHandler(_ => Json(HttpStatusCode.OK, Router)));

        server.Stop();

        Assert.IsFalse(server.StartedByUs);
    }
}
