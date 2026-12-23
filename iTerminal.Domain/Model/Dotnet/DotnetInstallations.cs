namespace iTerminal.Domain.Model.Dotnet;

/// <summary>
/// Finds the .NET installs on this computer by their folders. An install is a <c>dotnet</c> host with a <c>sdk</c> folder that
/// holds one folder per SDK. The PATH names only one host, and a host lists only the SDKs of its own install, so the install
/// folders are read as well: an SDK installed beside another one is found whichever <c>dotnet</c> comes first on the PATH.
/// </summary>
public static class DotnetInstallations
{
    private const string BundledVersionsFile = "Microsoft.NETCoreSdk.BundledVersions.props";

    private static string HostName => OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";

    /// <summary>
    /// The folders an install may be in, without checking them: <c>DOTNET_ROOT</c>, the folder of every <c>dotnet</c> on the PATH
    /// (a symbolic link is followed to the folder it points at), and the usual install folders of the platform.
    /// </summary>
    public static IReadOnlyList<string> CandidateRoots()
    {
        var roots = new List<string>();
        Add(roots, Environment.GetEnvironmentVariable("DOTNET_ROOT"));

        string? path = Environment.GetEnvironmentVariable("PATH");
        foreach (string folder in (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string host = Path.Combine(folder.Trim('"'), HostName);
            if (File.Exists(host))
            {
                Add(roots, Path.GetDirectoryName(ResolveLink(host)));
            }
        }

        if (OperatingSystem.IsWindows())
        {
            Add(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet"));
            Add(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "dotnet"));
            Add(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "dotnet"));
        }
        else
        {
            Add(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet"));
            string[] usual = OperatingSystem.IsMacOS()
                ? ["/usr/local/share/dotnet", "/usr/local/share/dotnet/x64", "/opt/homebrew/opt/dotnet/libexec", "/usr/local/opt/dotnet/libexec"]
                : ["/usr/share/dotnet", "/usr/lib/dotnet", "/usr/lib64/dotnet", "/usr/local/share/dotnet", "/opt/dotnet"];
            foreach (string root in usual)
            {
                Add(roots, root);
            }
        }

        return roots;
    }

    /// <summary>
    /// The SDKs one install holds: a folder under its <c>sdk</c> folder whose name is a version and that has the SDK's bundled
    /// versions file. Empty when the folder is not an install (no host, or no <c>sdk</c> folder), or cannot be read.
    /// </summary>
    public static IReadOnlyList<DotnetSdk> SdksIn(string root)
    {
        string install = CanonicalFolder(root);
        if (!File.Exists(Path.Combine(install, HostName)))
        {
            return [];
        }

        string sdkFolder = Path.Combine(install, "sdk");
        try
        {
            if (!Directory.Exists(sdkFolder))
            {
                return [];
            }

            return [.. Directory.EnumerateDirectories(sdkFolder)
                .Where(folder => File.Exists(Path.Combine(folder, BundledVersionsFile)) && SdkVersionParts.TryParse(Path.GetFileName(folder), out _))
                .Select(folder => new DotnetSdk(Path.GetFileName(folder), install))];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Every SDK of every install under the candidate folders, without duplicates.</summary>
    public static IReadOnlyList<DotnetSdk> FindAll() =>
        DotnetSdk.Merge(CandidateRoots().SelectMany(SdksIn));

    private static void Add(List<string> roots, string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return;
        string canonical = CanonicalFolder(folder);
        if (!roots.Contains(canonical, OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal))
        {
            roots.Add(canonical);
        }
    }

    /// <summary>The full path of a folder with symbolic links followed and no trailing separator, so one install is one root.</summary>
    private static string CanonicalFolder(string folder) => ResolveLink(folder);

    /// <summary>The path without a trailing separator, except a drive or file-system root, which keeps its own.</summary>
    private static string WithoutTrailingSeparator(string path)
    {
        string root = Path.GetPathRoot(path) ?? string.Empty;
        return path.Length > root.Length ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : path;
    }

    /// <summary>
    /// The real path of a file or folder: every folder above it is followed too, since <c>/bin</c> may link to <c>/usr/bin</c>
    /// and <c>/lib</c> to <c>/usr/lib</c>, and a folder reached through them is the same install.
    /// </summary>
    private static string ResolveLink(string path)
    {
        try
        {
            string full = WithoutTrailingSeparator(Path.GetFullPath(path));
            string? parent = Path.GetDirectoryName(full);
            if (string.IsNullOrEmpty(parent) || parent == full)
            {
                return full;
            }

            string candidate = Path.Combine(ResolveLink(parent), Path.GetFileName(full));
            FileSystemInfo? entry = null;
            if (Directory.Exists(candidate)) entry = new DirectoryInfo(candidate);
            else if (File.Exists(candidate)) entry = new FileInfo(candidate);
            FileSystemInfo? target = entry?.ResolveLinkTarget(returnFinalTarget: true);
            // A link's target is taken as written, and that may run through another link (macOS's /var is one to /private/var, and a
            // temporary folder under it is written as /var/...), so the target is resolved the same way.
            return target is null ? candidate : ResolveLink(WithoutTrailingSeparator(target.FullName));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return Path.GetFullPath(path);
        }
    }
}
