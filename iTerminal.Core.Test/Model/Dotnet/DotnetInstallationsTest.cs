
using iTerminal.Domain.Model.Dotnet;

namespace iTerminal.Core.Test.Model.Dotnet;

[TestClass]
public class DotnetInstallationsTest
{
    private static string HostName => OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";

    /// <summary>Makes an install folder: a host, and one SDK folder per version (with its bundled versions file when <paramref name="complete"/>).</summary>
    private static void MakeInstall(string root, params (string Version, bool Complete)[] sdks)
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, HostName), "host");
        foreach ((string version, bool complete) in sdks)
        {
            string folder = Path.Combine(root, "sdk", version);
            Directory.CreateDirectory(folder);
            if (complete)
            {
                File.WriteAllText(Path.Combine(folder, "Microsoft.NETCoreSdk.BundledVersions.props"), "<Project />");
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SdksIn_ListsEachCompleteVersionFolderOfAnInstall()
    {
        using var temp = new TempFolder();
        string install = Path.Combine(temp.Path, "dotnet");
        MakeInstall(install, ("10.0.115", true), ("11.0.100", true), ("12.0.100", false));
        Directory.CreateDirectory(Path.Combine(install, "sdk", "notes"));

        List<DotnetSdk> sdks = [.. DotnetInstallations.SdksIn(install)];

        CollectionAssert.AreEqual(new[] { "10.0.115", "11.0.100" }, sdks.Select(sdk => sdk.Version).Order(StringComparer.Ordinal).ToArray(),
            "a folder that is not a version, and an SDK without its bundled versions file, is not an SDK");
        Assert.IsTrue(sdks.All(sdk => Path.GetFileName(sdk.Root) == "dotnet"), "each SDK belongs to the install folder");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SdksIn_IsEmptyForAFolderThatIsNotAnInstall()
    {
        using var temp = new TempFolder();
        string notInstall = Path.Combine(temp.Path, "not-dotnet");
        Directory.CreateDirectory(Path.Combine(notInstall, "sdk", "11.0.100"));
        File.WriteAllText(Path.Combine(notInstall, "sdk", "11.0.100", "Microsoft.NETCoreSdk.BundledVersions.props"), "<Project />");

        Assert.AreEqual(0, DotnetInstallations.SdksIn(notInstall).Count, "a folder without a host is not an install");
        Assert.AreEqual(0, DotnetInstallations.SdksIn(Path.Combine(temp.Path, "missing")).Count, "a missing folder has no SDKs");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SdksIn_FollowsASymbolicLinkToTheInstallItPointsAt()
    {
        if (OperatingSystem.IsWindows()) return;
        using var temp = new TempFolder();
        string install = Path.Combine(temp.Path, "lib-dotnet");
        MakeInstall(install, ("11.0.100", true));
        string link = Path.Combine(temp.Path, "share-dotnet");
        Directory.CreateSymbolicLink(link, install);

        DotnetSdk sdk = DotnetInstallations.SdksIn(link).Single();

        Assert.AreEqual("lib-dotnet", Path.GetFileName(sdk.Root), "the root is the folder the link points at, not the link");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SdksIn_ReachesAnInstallThroughALinkedFolderAbove()
    {
        // /bin is a link to /usr/bin on Linux, so a host found on the PATH under /bin sits in a folder reached through a link.
        if (OperatingSystem.IsWindows()) return;
        using var temp = new TempFolder();
        string real = Path.Combine(temp.Path, "real");
        MakeInstall(Path.Combine(real, "dotnet"), ("11.0.100", true));
        string linked = Path.Combine(temp.Path, "linked");
        Directory.CreateSymbolicLink(linked, real);

        DotnetSdk viaLink = DotnetInstallations.SdksIn(Path.Combine(linked, "dotnet")).Single();
        DotnetSdk direct = DotnetInstallations.SdksIn(Path.Combine(real, "dotnet")).Single();

        Assert.AreEqual(direct.Root, viaLink.Root, "one install reached two ways is one root, so it is listed once");
    }

    /// <summary>A folder under the system temporary folder, deleted when the test ends.</summary>
    private sealed class TempFolder : IDisposable
    {
        public TempFolder()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "iTerminal-dotnet-installations-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, recursive: true);
            }
            catch (IOException)
            {
                // A folder that cannot be removed is left in the temporary folder.
            }
        }
    }
}
