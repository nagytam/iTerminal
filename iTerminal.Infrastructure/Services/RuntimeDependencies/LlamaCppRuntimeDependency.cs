using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using iTerminal.Application.Services.RuntimeDependencies;

namespace iTerminal.Infrastructure.Services.RuntimeDependencies;

/// <summary>
/// llama.cpp, the server the llama.cpp models are chatted through, from the GitHub release of the build this version is
/// tested against (CPU builds, Windows and Linux). Nothing is installed system-wide, and the models are downloaded
/// separately from the AI model dialog.
/// </summary>
/// <remarks>
/// <para>
/// llama.cpp publishes a build every few minutes, each marked pre-release and tagged <c>bNNNN</c>. A build is mapped to
/// <c>Version(0, 0, NNNN)</c>, and the install line is that one build: a newer build is reported as a note, not installed,
/// as the other libraries are. Updating means building iTerminal against the new one.
/// </para>
/// <para>Layout under <c>&lt;root&gt;</c>: <c>0.0.NNNN/</c> holds the release as unpacked (its wrapper folder is kept), and <c>downloads/</c> the archive while it is installed.</para>
/// </remarks>
public sealed class LlamaCppRuntimeDependency : ILlamaCppRuntimeDependency
{
    public const string DependencyId = "llamacpp";

    /// <summary>The llama.cpp build this version is tested against.</summary>
    internal static readonly Version Built = new(0, 0, 13030);

    internal const string Repository = "ggml-org/llama.cpp";
    internal const string ModelsFolder = "models";

    private const string DownloadsFolder = "downloads";
    private static readonly Regex TagPattern = new(@"^b\d+$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private readonly string _root;
    private readonly GitHubReleaseFeed _feed;
    private readonly Version _expected;
    private readonly Func<bool> _wanted;

    public LlamaCppRuntimeDependency(string rootDirectory, Func<bool> wanted)
        : this(rootDirectory, new GitHubReleaseFeed(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }), Built, wanted)
    {
    }

    /// <param name="wanted">Whether llama.cpp is wanted now (a llama.cpp model is chosen or downloaded): the start-up offer is made only then.</param>
    internal LlamaCppRuntimeDependency(string rootDirectory, GitHubReleaseFeed feed, Version expected, Func<bool> wanted)
    {
        _root = rootDirectory;
        _feed = feed;
        _expected = expected;
        _wanted = wanted;
    }

    public string Id => DependencyId;

    public string Name => "llama.cpp";

    public string Purpose => "Local server for the llama.cpp models in the AI model dialog";

    public string ExpectedVersion => _expected.ToString(3);

    /// <summary>Only the build this version is tested against: a newer build is a note, not an install.</summary>
    public bool IsCompatible(Version version) => version.Equals(_expected);

    public bool OfferAtStartup => _wanted();

    /// <summary>The models folder the router serves.</summary>
    public string ModelsDirectory => Path.Combine(_root, ModelsFolder);

    /// <summary>The installed build, once its <c>llama-server</c> program is in place.</summary>
    public string? InstalledVersion() =>
        CompleteVersions().Select(v => v.ToString(3)).FirstOrDefault();

    /// <summary>The <c>llama-server</c> program of the installed build, or null when it is not installed.</summary>
    public string? BinaryPath() =>
        CompleteVersions().Select(v => FindBinary(VersionDirectory(v.ToString(3)))).FirstOrDefault(binary => binary is not null);

    public async Task<IReadOnlyList<string>> ListVersionsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> tags = await _feed.ListReleaseTagsAsync(Repository, tag => TagPattern.IsMatch(tag), cancellationToken);
        return tags
            .Select(tag => int.TryParse(tag.AsSpan(1), out int build) ? new Version(0, 0, build).ToString(3) : null)
            .OfType<string>()
            .ToList();
    }

    public async Task InstallAsync(string version, IProgress<string> progress, CancellationToken cancellationToken)
    {
        Version parsed = Version.Parse(version);
        if (!IsCompatible(parsed))
        {
            throw new InvalidOperationException($"llama.cpp {version} is not the build this version of iTerminal is tested against ({ExpectedVersion}).");
        }

        string target = VersionDirectory(version);
        if (FindBinary(target) is not null)
        {
            progress.Report($"llama.cpp {version} is already installed");
            return;
        }

        int build = parsed.Build;
        GitHubRelease release = await _feed.GetReleaseByTagAsync(Repository, $"b{build}", cancellationToken);
        GitHubAsset asset = AssetFor(release, OperatingSystem.IsWindows(), RuntimeInformation.ProcessArchitecture, build)
            ?? throw new InvalidOperationException($"llama.cpp b{build} has no download for {PlatformName()}.");

        string downloads = Path.Combine(_root, DownloadsFolder);
        Directory.CreateDirectory(downloads);
        string package = Path.Combine(downloads, asset.Name);
        try
        {
            // The feed refuses an asset with no published digest, and a download that does not match is deleted.
            await _feed.DownloadAsync(asset, package, progress, cancellationToken);
            progress.Report($"Unpacking llama.cpp {version}");
            string staging = target + ".staging";
            DeleteDirectory(staging);
            ReleaseArchive.Extract(package, staging);

            // The archive's wrapper folder is kept as it is, with the shared libraries beside the program: BinaryPath looks one level down.
            string? binary = FindBinary(staging);
            if (binary is null)
            {
                DeleteDirectory(staging);
                throw new InvalidDataException($"The llama.cpp b{build} download has no llama-server program in it.");
            }

            MakeExecutable(binary);
            DeleteDirectory(target);
            Directory.Move(staging, target);
        }
        finally
        {
            TryDeleteFile(package);
            TryDeleteEmptyDirectory(downloads);
        }

        progress.Report($"llama.cpp {version} is ready");
    }

    /// <summary>Nothing is process-wide: the server is started with its own arguments when it is needed.</summary>
    public void Activate()
    {
    }

    /// <summary>Nothing is cached here: the next check looks at the folder again.</summary>
    public void Invalidate()
    {
    }

    /// <summary>The release asset for a platform and build; null for a platform this build does not carry.</summary>
    internal static GitHubAsset? AssetFor(GitHubRelease release, bool windows, Architecture architecture, int build)
    {
        string? name = AssetName(windows, architecture, build);
        return name is null ? null : release.Assets.FirstOrDefault(asset => asset.Name == name);
    }

    /// <summary>The CPU build's archive name: a zip on Windows, a tar.gz on Linux.</summary>
    internal static string? AssetName(bool windows, Architecture architecture, int build)
    {
        if (windows)
        {
            return architecture switch
            {
                Architecture.X64 => $"llama-b{build}-bin-win-cpu-x64.zip",
                Architecture.Arm64 => $"llama-b{build}-bin-win-cpu-arm64.zip",
                _ => null,
            };
        }

        if (OperatingSystem.IsMacOS())
        {
            return null;
        }

        return architecture switch
        {
            Architecture.X64 => $"llama-b{build}-bin-ubuntu-x64.tar.gz",
            Architecture.Arm64 => $"llama-b{build}-bin-ubuntu-arm64.tar.gz",
            _ => null,
        };
    }

    /// <summary>The <c>llama-server</c> program in an unpacked build: at the top, or in its one wrapper folder; null when there is none.</summary>
    internal static string? FindBinary(string directory)
    {
        string name = OperatingSystem.IsWindows() ? "llama-server.exe" : "llama-server";
        string direct = Path.Combine(directory, name);
        if (File.Exists(direct))
        {
            return direct;
        }

        if (!Directory.Exists(directory))
        {
            return null;
        }

        return Directory.EnumerateDirectories(directory)
            .Select(folder => Path.Combine(folder, name))
            .FirstOrDefault(File.Exists);
    }

    private IEnumerable<Version> CompleteVersions()
    {
        if (!Directory.Exists(_root))
        {
            yield break;
        }

        foreach (string directory in Directory.EnumerateDirectories(_root))
        {
            if (Version.TryParse(Path.GetFileName(directory), out Version? version)
                && IsCompatible(version)
                && FindBinary(directory) is not null)
            {
                yield return version;
            }
        }
    }

    private string VersionDirectory(string version) => Path.Combine(_root, version);

    /// <summary>Sets the executable bit on the program on Linux (a zip carries no mode, a tar.gz keeps its own).</summary>
    private static void MakeExecutable(string binary)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        File.SetUnixFileMode(binary, File.GetUnixFileMode(binary) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }

    private static string PlatformName()
    {
        string system = OperatingSystem.IsWindows() ? "Windows" : "Linux";
        return $"{system} {RuntimeInformation.ProcessArchitecture}";
    }

    private static void DeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // A file in it is in use. The next install tries again.
        }
    }

    private static void TryDeleteEmptyDirectory(string path)
    {
        try
        {
            Directory.Delete(path);
        }
        catch (IOException)
        {
            // Not empty, or in use: the next install reuses it.
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Nothing to do: the next install overwrites it.
        }
    }
}
