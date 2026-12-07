using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Core.Test.Helper;
using iTerminal.Infrastructure.Services.RuntimeDependencies;

namespace iTerminal.Core.Test.Services.RuntimeDependencies;

[TestClass]
public class LlamaCppRuntimeDependencyTest
{
    private const string Api = "https://api.github.com/";
    private const string Downloads = "https://downloads.test/";
    private static readonly Version Built = new(0, 0, 13030);
    private static readonly string BinaryName = OperatingSystem.IsWindows() ? "llama-server.exe" : "llama-server";

    private static readonly List<string> Roots = [];

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private static string NewRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), $"iTerminal.LlamaCpp.{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        lock (Roots)
        {
            Roots.Add(root);
        }

        return root;
    }

    [ClassCleanup]
    public static void DeleteRoots()
    {
        lock (Roots)
        {
            foreach (string root in Roots)
            {
                try
                {
                    Directory.Delete(root, recursive: true);
                }
                catch (IOException)
                {
                    // Left for the temporary folder to clear.
                }
            }
        }
    }

    private static LlamaCppRuntimeDependency NewDependency(string root, HttpMessageHandler handler, bool wanted = true) =>
        new(root, new GitHubReleaseFeed(new HttpClient(handler), Api), Built, () => wanted);

    [TestMethod]
    public void AssetNames_AreTheCpuBuildsOfTheBuildForWindowsAndLinux()
    {
        Assert.AreEqual("llama-b13030-bin-win-cpu-x64.zip", LlamaCppRuntimeDependency.AssetName(windows: true, Architecture.X64, 13030));
        Assert.AreEqual("llama-b13030-bin-win-cpu-arm64.zip", LlamaCppRuntimeDependency.AssetName(windows: true, Architecture.Arm64, 13030));
        Assert.IsNull(LlamaCppRuntimeDependency.AssetName(windows: true, Architecture.X86, 13030));

        if (OperatingSystem.IsLinux())
        {
            Assert.AreEqual("llama-b13030-bin-ubuntu-x64.tar.gz", LlamaCppRuntimeDependency.AssetName(windows: false, Architecture.X64, 13030));
            Assert.AreEqual("llama-b13030-bin-ubuntu-arm64.tar.gz", LlamaCppRuntimeDependency.AssetName(windows: false, Architecture.Arm64, 13030));
        }
    }

    [TestMethod]
    public async Task ListVersions_MapsTheBuildTagsOfPreReleasesAndIgnoresOtherTags()
    {
        const string releases = """
            [
              { "tag_name": "b13030", "draft": false, "prerelease": true, "assets": [] },
              { "tag_name": "b13029", "draft": false, "prerelease": true, "assets": [] },
              { "tag_name": "nightly", "draft": false, "prerelease": false, "assets": [] },
              { "tag_name": "v1.1.1", "draft": false, "prerelease": false, "assets": [] },
              { "tag_name": "b13031", "draft": true, "prerelease": true, "assets": [] }
            ]
            """;
        var dependency = NewDependency(NewRoot(), new StubHandler(_ => Json(releases)));

        IReadOnlyList<string> versions = await dependency.ListVersionsAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "0.0.13030", "0.0.13029" }, versions.ToArray());
    }

    [TestMethod]
    public void IsCompatible_OnlyTheBuildItIsTestedAgainst()
    {
        var dependency = NewDependency(NewRoot(), new StubHandler(_ => Json("[]")));

        Assert.IsTrue(dependency.IsCompatible(new Version(0, 0, 13030)));
        Assert.IsFalse(dependency.IsCompatible(new Version(0, 0, 13031)), "A newer build is a note, not an install.");
        Assert.AreEqual("0.0.13030", dependency.ExpectedVersion);
    }

    [TestMethod]
    public void OfferAtStartup_FollowsWhetherLlamaCppIsWanted()
    {
        bool wanted = false;
        var dependency = new LlamaCppRuntimeDependency(NewRoot(), new GitHubReleaseFeed(new HttpClient(new StubHandler(_ => Json("[]")))), Built, () => wanted);

        Assert.IsFalse(dependency.OfferAtStartup);
        wanted = true;
        Assert.IsTrue(dependency.OfferAtStartup);
    }

    [TestMethod]
    public async Task InstallAsync_RefusesAnotherBuildBeforeAnyRequest()
    {
        int requests = 0;
        var dependency = NewDependency(NewRoot(), new StubHandler(_ =>
        {
            requests++;
            return Json("{}");
        }));

        await AssertAsync.ThrowsAsync<InvalidOperationException>(() =>
            dependency.InstallAsync("0.0.13031", new Progress<string>(), CancellationToken.None));

        Assert.AreEqual(0, requests);
    }

    [TestMethod]
    public void BinaryPath_FindsTheProgramInItsWrapperFolderAndKeepsTheArchiveFolder()
    {
        string root = NewRoot();
        string wrapper = Path.Combine(root, "0.0.13030", "llama-b13030");
        Directory.CreateDirectory(wrapper);
        File.WriteAllText(Path.Combine(wrapper, BinaryName), "program");
        File.WriteAllText(Path.Combine(wrapper, "libllama.so"), "library");
        var dependency = NewDependency(root, new StubHandler(_ => Json("[]")));

        Assert.AreEqual(Path.Combine(wrapper, BinaryName), dependency.BinaryPath());
        Assert.AreEqual("0.0.13030", dependency.InstalledVersion());
        Assert.IsTrue(File.Exists(Path.Combine(wrapper, "libllama.so")), "The shared libraries beside the program are kept.");
    }

    [TestMethod]
    public async Task InstallAsync_UnpacksTheArchiveAndMakesTheProgramExecutable()
    {
        string? name = LlamaCppRuntimeDependency.AssetName(OperatingSystem.IsWindows(), RuntimeInformation.ProcessArchitecture, 13030);
        if (name is null)
        {
            Assert.Inconclusive("This platform has no llama.cpp build in the catalogue.");
        }

        byte[] archive = Archive(name, ($"llama-b13030/{BinaryName}", "program"), ("llama-b13030/libllama.so", "library"));
        string root = NewRoot();
        var dependency = NewDependency(root, Release(name, archive, Sha256Of(archive)));

        await dependency.InstallAsync("0.0.13030", new Progress<string>(), CancellationToken.None);

        string? binary = dependency.BinaryPath();
        Assert.IsNotNull(binary);
        Assert.IsTrue(File.Exists(Path.Combine(Path.GetDirectoryName(binary)!, "libllama.so")));
        if (!OperatingSystem.IsWindows())
        {
            Assert.IsTrue(File.GetUnixFileMode(binary).HasFlag(UnixFileMode.UserExecute), "The program is executable after the install.");
        }
    }

    [TestMethod]
    public async Task InstallAsync_RefusesAnAssetWithNoPublishedDigest()
    {
        string? name = LlamaCppRuntimeDependency.AssetName(OperatingSystem.IsWindows(), RuntimeInformation.ProcessArchitecture, 13030);
        if (name is null)
        {
            Assert.Inconclusive("This platform has no llama.cpp build in the catalogue.");
        }

        string root = NewRoot();
        byte[] archive = Archive(name, ("llama-b13030/llama-server", "program"));
        var dependency = NewDependency(root, Release(name, archive, digest: null));

        await AssertAsync.ThrowsAsync<InvalidDataException>(() =>
            dependency.InstallAsync("0.0.13030", new Progress<string>(), CancellationToken.None));

        Assert.IsNull(dependency.BinaryPath());
    }

    [TestMethod]
    public async Task InstallAsync_RefusesADownloadThatDoesNotMatchItsDigest()
    {
        string? name = LlamaCppRuntimeDependency.AssetName(OperatingSystem.IsWindows(), RuntimeInformation.ProcessArchitecture, 13030);
        if (name is null)
        {
            Assert.Inconclusive("This platform has no llama.cpp build in the catalogue.");
        }

        string root = NewRoot();
        byte[] archive = Archive(name, ("llama-b13030/llama-server", "program"));
        var dependency = NewDependency(root, Release(name, archive, new string('0', 64)));

        await AssertAsync.ThrowsAsync<InvalidDataException>(() =>
            dependency.InstallAsync("0.0.13030", new Progress<string>(), CancellationToken.None));

        Assert.IsNull(dependency.BinaryPath());
        Assert.IsFalse(Directory.Exists(Path.Combine(root, "0.0.13030")));
    }

    /// <summary>A handler that answers the release lookup with one asset, and the download with the archive.</summary>
    private static StubHandler Release(string assetName, byte[] archive, string? digest) =>
        new(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/releases/tags/b13030", StringComparison.Ordinal))
            {
                string digestJson = digest is null ? string.Empty : $", \"digest\": \"sha256:{digest}\"";
                return Json($$"""
                    { "tag_name": "b13030", "assets": [
                      { "name": "{{assetName}}", "browser_download_url": "{{Downloads}}{{assetName}}", "size": {{archive.Length}}{{digestJson}} }
                    ] }
                    """);
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(archive) };
        });

    private static string Sha256Of(byte[] content) => Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    /// <summary>An archive of the given files, in the format the platform's asset uses (zip on Windows, tar.gz elsewhere).</summary>
    private static byte[] Archive(string assetName, params (string Path, string Content)[] files)
    {
        using var memory = new MemoryStream();
        if (assetName.EndsWith(".zip", StringComparison.Ordinal))
        {
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach ((string path, string content) in files)
                {
                    using Stream entry = zip.CreateEntry(path).Open();
                    entry.Write(Encoding.UTF8.GetBytes(content));
                }
            }

            return memory.ToArray();
        }

        using (var gzip = new GZipStream(memory, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach ((string path, string content) in files)
            {
                var entry = new PaxTarEntry(TarEntryType.RegularFile, path)
                {
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),

                    // The program is written without its executable bit, as an archive may carry it.
                    Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead,
                };
                tar.WriteEntry(entry);
            }
        }

        return memory.ToArray();
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };
}
