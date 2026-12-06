using iTerminal.Infrastructure.Services.RuntimeDependencies;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Core.Test.Helper;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace iTerminal.Core.Test.Services.RuntimeDependencies;

[TestClass]
public class GitHubReleaseFeedTest
{
    private const string Api = "https://api.github.com/";

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private static readonly string Releases = """
        [
          { "tag_name": "v0.40.4", "draft": false, "prerelease": false, "assets": [] },
          { "tag_name": "v0.41.0-rc1", "draft": false, "prerelease": true, "assets": [] },
          { "tag_name": "v0.39.9", "draft": true, "prerelease": false, "assets": [] },
          { "tag_name": "nightly", "draft": false, "prerelease": false, "assets": [] },
          { "tag_name": "v0.40.3", "draft": false, "prerelease": false, "assets": [] }
        ]
        """;

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListVersions_KeepsStableReleasesOnly()
    {
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Json(Releases))), Api);

        IReadOnlyList<string> versions = await feed.ListVersionsAsync("ollama/ollama", CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "0.40.4", "0.40.3" }, versions.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListVersions_SendsTheUserAgentGitHubRequires()
    {
        string? userAgent = null;
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(request =>
        {
            userAgent = request.Headers.UserAgent.ToString();
            return Json("[]");
        })), Api);

        await feed.ListVersionsAsync("ollama/ollama", CancellationToken.None);

        StringAssert.Contains(userAgent, "iTerminal");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task GetRelease_ReadsEachAssetWithItsDigest()
    {
        const string release = """
            { "tag_name": "v0.40.4", "assets": [
              { "name": "ollama-linux-amd64.tar.zst", "browser_download_url": "https://downloads.test/a", "size": 12, "digest": "sha256:ABCDEF" },
              { "name": "sha256sum.txt", "browser_download_url": "https://downloads.test/b", "size": 3 }
            ] }
            """;
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Json(release))), Api);

        GitHubRelease published = await feed.GetReleaseAsync("ollama/ollama", "0.40.4", CancellationToken.None);

        Assert.AreEqual("v0.40.4", published.Tag);
        Assert.AreEqual("ollama-linux-amd64.tar.zst", published.Assets[0].Name);
        Assert.AreEqual("abcdef", published.Assets[0].Sha256);
        Assert.AreEqual(12, published.Assets[0].Size);
        Assert.IsNull(published.Assets[1].Sha256);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Download_KeepsTheFileWhenItMatchesItsDigest()
    {
        byte[] content = [1, 2, 3, 4];
        var asset = new GitHubAsset("ollama.zip", "https://downloads.test/ollama.zip", content.Length, Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant());
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Bytes(content))), Api);
        string destination = Path.Combine(Path.GetTempPath(), $"iTerminal.Feed.{Guid.NewGuid():N}.zip");
        try
        {
            await feed.DownloadAsync(asset, destination, null, CancellationToken.None);

            CollectionAssert.AreEqual(content, File.ReadAllBytes(destination));
        }
        finally
        {
            File.Delete(destination);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Download_DeletesAFileThatDoesNotMatchItsDigest()
    {
        var asset = new GitHubAsset("ollama.zip", "https://downloads.test/ollama.zip", 4, new string('0', 64));
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Bytes([1, 2, 3, 4]))), Api);
        string destination = Path.Combine(Path.GetTempPath(), $"iTerminal.Feed.{Guid.NewGuid():N}.zip");

        await AssertAsync.ThrowsAsync<InvalidDataException>(() =>
            feed.DownloadAsync(asset, destination, null, CancellationToken.None));

        Assert.IsFalse(File.Exists(destination));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Download_RefusesAnAssetWithoutAPublishedDigest()
    {
        var asset = new GitHubAsset("ollama.zip", "https://downloads.test/ollama.zip", 4, Sha256: null);
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Bytes([1, 2, 3, 4]))), Api);

        await AssertAsync.ThrowsAsync<InvalidDataException>(() =>
            feed.DownloadAsync(asset, Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.zip"), null, CancellationToken.None));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ListReleaseTags_KeepsPreReleasesThatTheFilterTakes()
    {
        const string releases = """
            [
              { "tag_name": "b13030", "draft": false, "prerelease": true, "assets": [] },
              { "tag_name": "v1.0.0", "draft": false, "prerelease": false, "assets": [] },
              { "tag_name": "b13029", "draft": false, "prerelease": true, "assets": [] },
              { "tag_name": "b13028", "draft": true, "prerelease": true, "assets": [] }
            ]
            """;
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Json(releases))), Api);

        IReadOnlyList<string> tags = await feed.ListReleaseTagsAsync("ggml-org/llama.cpp", tag => tag.StartsWith('b'), CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "b13030", "b13029" }, tags.ToArray());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task GetReleaseByTag_AsksForTheExactTag()
    {
        string? path = null;
        var feed = new GitHubReleaseFeed(new HttpClient(new StubHandler(request =>
        {
            path = request.RequestUri!.AbsolutePath;
            return Json("""{ "tag_name": "b13030", "assets": [] }""");
        })), Api);

        GitHubRelease release = await feed.GetReleaseByTagAsync("ggml-org/llama.cpp", "b13030", CancellationToken.None);

        Assert.AreEqual("/repos/ggml-org/llama.cpp/releases/tags/b13030", path);
        Assert.AreEqual("b13030", release.Tag);
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private static HttpResponseMessage Bytes(byte[] body) => new(HttpStatusCode.OK)
    {
        Content = new ByteArrayContent(body),
    };
}
