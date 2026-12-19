using iTerminal.Application.AI;
using iTerminal.Infrastructure.AI;
using iTerminal.Core.Test.Helper;
using System.Net;
using System.Text;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class OllamaServerTest
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class RecordingProgress : IProgress<string>
    {
        private readonly List<string> _lines = [];

        public IReadOnlyList<string> Lines
        {
            get
            {
                lock (_lines)
                {
                    return _lines.ToList();
                }
            }
        }

        public void Report(string value)
        {
            lock (_lines)
            {
                _lines.Add(value);
            }
        }
    }

    private static OllamaServer NewServer(Func<HttpRequestMessage, HttpResponseMessage> respond, string address = "http://localhost:11434/v1/") =>
        new(new Uri(address), new HttpClient(new StubHandler(respond)));

    private static HttpResponseMessage Ndjson(params string[] lines) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(string.Join("\n", lines) + "\n", Encoding.UTF8, "application/x-ndjson"),
    };

    [Timeout(60_000)]
    [TestMethod]
    public async Task IsReachable_IsTrueWhenTheVersionAnswers()
    {
        OllamaServer server = NewServer(request => request.RequestUri!.AbsolutePath == "/api/version"
            ? new HttpResponseMessage(HttpStatusCode.OK)
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        Assert.IsTrue(await server.IsReachableAsync(CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task IsReachable_IsFalseWhenNothingListens()
    {
        OllamaServer server = NewServer(_ => throw new HttpRequestException("connection refused"));

        Assert.IsFalse(await server.IsReachableAsync(CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnsureRunning_DoesNotStartAServerThatAlreadyAnswers()
    {
        OllamaServer server = NewServer(_ => new HttpResponseMessage(HttpStatusCode.OK));

        bool started = await server.EnsureRunningAsync("/does/not/exist/ollama", "/tmp/models", CancellationToken.None);

        Assert.IsFalse(started, "A server that is already there is used, not replaced.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnsureRunning_RefusesToStartAServerAtAnotherComputer()
    {
        OllamaServer server = NewServer(_ => throw new HttpRequestException("connection refused"), "http://ollama.example.net:11434/v1/");

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.EnsureRunningAsync("/does/not/exist/ollama", "/tmp/models", CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IsLocal_OnlyForThisComputer()
    {
        Assert.IsTrue(NewServer(_ => throw new InvalidOperationException()).IsLocal);
        Assert.IsFalse(NewServer(_ => throw new InvalidOperationException(), "http://ollama.example.net:11434/").IsLocal);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Pull_ReportsProgressAndEndsAtSuccess()
    {
        OllamaServer server = NewServer(request =>
        {
            Assert.AreEqual("/api/pull", request.RequestUri!.AbsolutePath);
            return Ndjson(
                "{\"status\":\"pulling manifest\"}",
                "{\"status\":\"downloading\",\"total\":2000000,\"completed\":1000000}",
                "{\"status\":\"success\"}");
        });
        var progress = new RecordingProgress();

        await server.PullAsync("qwen3.5:0.8b", progress, CancellationToken.None);

        CollectionAssert.Contains(progress.Lines.ToList(), "pulling manifest");
        Assert.AreEqual("success", progress.Lines[^1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Pull_RaisesTheErrorOllamaReports()
    {
        OllamaServer server = NewServer(_ => Ndjson("{\"error\":\"pull model manifest: file does not exist\"}"));

        InvalidOperationException error = await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.PullAsync("nope:1b", null, CancellationToken.None));

        StringAssert.Contains(error.Message, "file does not exist");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Pull_FailsWhenTheDownloadEndsWithoutSuccess()
    {
        OllamaServer server = NewServer(_ => Ndjson("{\"status\":\"downloading\"}"));

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.PullAsync("qwen3.5:0.8b", null, CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListModels_MarksTheModelsThatAreLoaded()
    {
        OllamaServer server = NewServer(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Json("{\"models\":[{\"name\":\"qwen3.5:0.8b\",\"size\":1000},{\"name\":\"llama3.2:latest\",\"size\":2000}]}"),
            "/api/ps" => Json("{\"models\":[{\"name\":\"llama3.2:latest\"}]}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var models = await server.ListModelsAsync(CancellationToken.None);

        Assert.AreEqual(2, models.Count);
        Assert.AreEqual(new AiLocalModel("qwen3.5:0.8b", 1000, false), models[0]);
        Assert.AreEqual(new AiLocalModel("llama3.2:latest", 2000, true), models[1]);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListModels_ReportsTheDetailsTheServerGives()
    {
        OllamaServer server = NewServer(request => request.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Json("{\"models\":[{\"name\":\"qwen3.5:0.8b\",\"size\":1000,\"details\":{\"parameter_size\":\"0.8B\",\"family\":\"qwen3\",\"quantization_level\":\"Q4_K_M\",\"format\":\"gguf\"}},{\"name\":\"bare:1b\",\"size\":2000,\"details\":{}}]}"),
            "/api/ps" => Json("{\"models\":[]}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var models = await server.ListModelsAsync(CancellationToken.None);

        Assert.AreEqual("0.8B, qwen3, Q4_K_M, gguf", models[0].Details);
        Assert.IsNull(models[1].Details);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListModels_ListsEveryModelAsNotLoadedWhenTheServerHasNoRunningList()
    {
        OllamaServer server = NewServer(request => request.RequestUri!.AbsolutePath == "/api/tags"
            ? Json("{\"models\":[{\"name\":\"qwen3.5:0.8b\",\"size\":1000}]}")
            : new HttpResponseMessage(HttpStatusCode.NotFound));

        var models = await server.ListModelsAsync(CancellationToken.None);

        Assert.IsFalse(models.Single().Loaded);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListModels_ThrowsWhenTheServerDoesNotAnswerTheModelList()
    {
        OllamaServer server = NewServer(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await AssertAsync.ThrowsAsync<HttpRequestException>(() => server.ListModelsAsync(CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task LoadModel_SendsAGenerateRequestWithoutKeepAlive()
    {
        string? body = null;
        OllamaServer server = NewServer(request =>
        {
            body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.AreEqual(HttpMethod.Post, request.Method);
            Assert.AreEqual("/api/generate", request.RequestUri!.AbsolutePath);
            return Json("{\"done\":true}");
        });

        await server.LoadModelAsync("llama3.2", CancellationToken.None);

        StringAssert.Contains(body!, "\"model\":\"llama3.2\"");
        Assert.IsFalse(body!.Contains("keep_alive"), "a load keeps the server's default keep-alive");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UnloadModel_SendsKeepAliveZero()
    {
        string? body = null;
        OllamaServer server = NewServer(request =>
        {
            body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return Json("{\"done\":true}");
        });

        await server.UnloadModelAsync("llama3.2", CancellationToken.None);

        StringAssert.Contains(body!, "\"keep_alive\":0");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UnloadModel_RaisesTheReasonOllamaGives()
    {
        OllamaServer server = NewServer(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("{\"error\":\"model not found\"}", Encoding.UTF8, "application/json"),
        });

        InvalidOperationException error = await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            server.UnloadModelAsync("nope:1b", CancellationToken.None));

        StringAssert.Contains(error.Message, "model not found");
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };
}
