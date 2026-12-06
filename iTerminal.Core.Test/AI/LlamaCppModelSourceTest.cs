using System.Net;
using System.Security.Cryptography;
using System.Text;
using iTerminal.Application.AI;
using iTerminal.Core.Test.Helper;
using iTerminal.Infrastructure.AI;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class LlamaCppModelSourceTest
{
    private const string Commit = "0123456789abcdef0123456789abcdef01234567";
    private static readonly byte[] Content = "a small model file"u8.ToArray();
    private static readonly string Sha = Convert.ToHexString(SHA256.HashData(Content)).ToLowerInvariant();

    private static readonly LlamaCppModel Tiny = new("tiny", "org/tiny", Commit, "tiny.gguf", Content.Length, Sha, "MIT");

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(respond(request));
        }
    }

    private static string NewModelsFolder()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"iTerminal.LlamaCppModels.{Guid.NewGuid():N}", "models");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static LlamaCppModelSource NewSource(
        FakeLlamaCppServer server,
        FakeLlamaCppRuntime runtime,
        HttpMessageHandler handler,
        IEnumerable<LlamaCppModel>? catalogue = null,
        long freeSpace = long.MaxValue) =>
        new(catalogue ?? [Tiny], server, runtime, new HttpClient(handler), _ => freeSpace);

    private static HttpResponseMessage Bytes(byte[] body) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };

    [TestMethod]
    public void TheSourceIsOpenAiAndManagesItsModels()
    {
        string folder = NewModelsFolder();
        var source = NewSource(new FakeLlamaCppServer(), new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes([])));

        Assert.AreEqual("llama.cpp", source.Name);
        Assert.AreEqual(AiProvider.OpenAI, source.Provider);
        Assert.IsTrue(source.CanManageModels);
        Assert.AreEqual("http://127.0.0.1:9931/v1/", source.BaseUrl);
        CollectionAssert.AreEqual(new[] { "tiny" }, source.SuggestedModels.ToArray());
    }

    [TestMethod]
    public async Task ListModels_ListsTheCatalogueFilesOnDiskAndMarksTheLoadedOnes()
    {
        string folder = NewModelsFolder();
        File.WriteAllBytes(Path.Combine(folder, "tiny.gguf"), Content);
        var server = new FakeLlamaCppServer { Models = [new LlamaCppRouterModel("tiny", Loaded: true)] };
        var source = NewSource(server, new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes([])));

        AiLocalModel model = (await source.ListModelsAsync(CancellationToken.None)).Single();

        Assert.AreEqual("tiny", model.Name);
        Assert.AreEqual(Content.Length, model.SizeBytes);
        Assert.IsTrue(model.Loaded);
    }

    [TestMethod]
    public async Task Pull_RefusesANameOutsideTheCatalogueWithoutAnyRequest()
    {
        var handler = new StubHandler(_ => Bytes(Content));
        var source = NewSource(new FakeLlamaCppServer(), new FakeLlamaCppRuntime(NewModelsFolder()), handler);

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            source.PullModelAsync("org/anything:Q4_K_M", null, CancellationToken.None));

        Assert.AreEqual(0, handler.Requests);
    }

    [TestMethod]
    public async Task Pull_RefusesWhenTheDriveHasLessRoomThanTheModelNeeds()
    {
        string folder = NewModelsFolder();
        var handler = new StubHandler(_ => Bytes(Content));
        var source = NewSource(new FakeLlamaCppServer(), new FakeLlamaCppRuntime(folder), handler, freeSpace: 1);

        await AssertAsync.ThrowsAsync<IOException>(() => source.PullModelAsync("tiny", null, CancellationToken.None));

        Assert.AreEqual(0, handler.Requests);
        Assert.IsFalse(File.Exists(Path.Combine(folder, "tiny.gguf")));
    }

    [TestMethod]
    public async Task Pull_DownloadsThePinnedFileAndRestartsARouterItStarted()
    {
        string folder = NewModelsFolder();
        var server = new FakeLlamaCppServer { StartedByUs = true };
        var source = NewSource(server, new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes(Content)));

        await source.PullModelAsync("tiny", null, CancellationToken.None);

        CollectionAssert.AreEqual(Content, File.ReadAllBytes(Path.Combine(folder, "tiny.gguf")));
        CollectionAssert.Contains(server.Calls, "restart", "The router reads its folder only at start-up.");
    }

    [TestMethod]
    public async Task Pull_DeletesAFileThatDoesNotMatchItsDigest()
    {
        string folder = NewModelsFolder();
        var server = new FakeLlamaCppServer { StartedByUs = true };
        var tampered = new LlamaCppModel("tiny", "org/tiny", Commit, "tiny.gguf", Content.Length, new string('0', 64), "MIT");
        var source = NewSource(server, new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes(Content)), [tampered]);

        await AssertAsync.ThrowsAsync<InvalidDataException>(() => source.PullModelAsync("tiny", null, CancellationToken.None));

        Assert.IsFalse(File.Exists(Path.Combine(folder, "tiny.gguf")));
        CollectionAssert.DoesNotContain(server.Calls, "restart");
    }

    [TestMethod]
    public async Task Delete_UnloadsALoadedModelBeforeItsFileGoes()
    {
        string folder = NewModelsFolder();
        File.WriteAllBytes(Path.Combine(folder, "tiny.gguf"), Content);
        var server = new FakeLlamaCppServer { Models = [new LlamaCppRouterModel("tiny", Loaded: true)] };
        var source = NewSource(server, new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes([])));

        await source.DeleteModelAsync("tiny", CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "unload:tiny" }, server.Calls.Where(call => call.StartsWith("unload", StringComparison.Ordinal)).ToArray());
        Assert.IsFalse(File.Exists(Path.Combine(folder, "tiny.gguf")));
    }

    [TestMethod]
    public async Task Load_RefusesAModelThatIsNotDownloaded()
    {
        var server = new FakeLlamaCppServer { Models = [] };
        var source = NewSource(server, new FakeLlamaCppRuntime(NewModelsFolder()), new StubHandler(_ => Bytes([])));

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() => source.LoadModelAsync("tiny", CancellationToken.None));

        CollectionAssert.DoesNotContain(server.Calls, "load:tiny");
    }

    [TestMethod]
    public async Task Load_StartsTheInstalledRouterWhenItIsDown()
    {
        string folder = NewModelsFolder();
        File.WriteAllBytes(Path.Combine(folder, "tiny.gguf"), Content);
        var server = new FakeLlamaCppServer { Models = null };
        var source = NewSource(server, new FakeLlamaCppRuntime(folder) { Binary = "/opt/llama/llama-server" }, new StubHandler(_ => Bytes([])));

        await source.LoadModelAsync("tiny", CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "ensure:/opt/llama/llama-server", "load:tiny" }, server.Calls.ToArray());
    }

    [TestMethod]
    public async Task Status_IsReachableWhenTheRuntimeIsInstalledEvenWithTheRouterStopped()
    {
        string folder = NewModelsFolder();
        var installed = NewSource(new FakeLlamaCppServer { Models = null }, new FakeLlamaCppRuntime(folder) { Binary = "/opt/llama/llama-server" }, new StubHandler(_ => Bytes([])));
        var missing = NewSource(new FakeLlamaCppServer { Models = null }, new FakeLlamaCppRuntime(folder), new StubHandler(_ => Bytes([])));

        Assert.IsTrue((await installed.GetStatusAsync(CancellationToken.None)).Reachable);
        Assert.IsFalse((await missing.GetStatusAsync(CancellationToken.None)).Reachable);
    }
}
