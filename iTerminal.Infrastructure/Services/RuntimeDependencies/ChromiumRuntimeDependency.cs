using iConsole.Localization;
using iTerminal.Application.Services.RuntimeDependencies;
using TNagy.Webwright;

namespace iTerminal.Infrastructure.Services.RuntimeDependencies;

/// <summary>
/// The Chrome or Chromium the quote indicator drives with TNagy.Webwright. A browser that is installed already is
/// used as it is; otherwise Chrome for Testing is downloaded into <c>&lt;root&gt;/chromium</c>.
/// </summary>
/// <remarks>
/// <c>&lt;root&gt;/chromium/browser.path</c> names the executable that was set up and could be started. The library
/// finds it through <c>WEBWRIGHT_CHROME</c>; a value of that variable set by the person is left alone.
/// </remarks>
public sealed class ChromiumRuntimeDependency : IRuntimeDependency
{
    public const string DependencyId = "chromium";

    internal const string ExecutableVariable = "WEBWRIGHT_CHROME";
    internal const string MarkerFile = "browser.path";

    /// <summary>What a browser outside the data folder is reported as: asking it for its version would start it.</summary>
    internal const string SystemVersion = "system";

    private readonly string _directory;
    private readonly Func<ChromeInstallerOptions, IProgress<ChromeInstallProgress>, CancellationToken, Task<string>> _ensure;
    private readonly Func<string, CancellationToken, Task> _verify;

    /// <summary>The value <see cref="Activate"/> put into the variable, so that only that one is ever replaced.</summary>
    private string? _exported;

    public ChromiumRuntimeDependency(string rootDirectory)
        : this(rootDirectory, ChromeInstaller.EnsureInstalledAsync, VerifyAsync)
    {
    }

    internal ChromiumRuntimeDependency(
        string rootDirectory,
        Func<ChromeInstallerOptions, IProgress<ChromeInstallProgress>, CancellationToken, Task<string>> ensure,
        Func<string, CancellationToken, Task> verify)
    {
        _directory = Path.Combine(rootDirectory, "chromium");
        _ensure = ensure;
        _verify = verify;
    }

    public string Id => DependencyId;

    public string Name => "Chromium";

    public string Purpose => UiText.Get("Dep.ChromiumPurpose", "Browser for the quote indicator (Swissquote)");

    /// <summary>Nothing is pinned: the library drives any current Chrome.</summary>
    public string ExpectedVersion => "1.0.0";

    public bool IsCompatible(Version version) => true;

    /// <summary>The browser is used as it is: an installed one is updated by the system, and a download is not replaced.</summary>
    public bool IsExistingInstall => InstalledExecutable() is not null;

    public string? ExistingInstallNote =>
        InstalledExecutable() is { } path ? string.Format(UiText.Get("Dep.UsingChromium", "Using {0}."), path) : null;

    public string? InstalledVersion()
    {
        if (InstalledExecutable() is not { } path)
        {
            return null;
        }

        if (!IsDownloaded(path))
        {
            return SystemVersion;
        }

        // A download sits in <channel>-<platform>-<version>.
        string folder = Path.GetRelativePath(_directory, path).Split(Path.DirectorySeparatorChar).ElementAtOrDefault(1) ?? string.Empty;
        return Version.TryParse(folder[(folder.LastIndexOf('-') + 1)..], out Version? version) ? version.ToString() : SystemVersion;
    }

    /// <summary>Nothing is published to look up.</summary>
    public Task<IReadOnlyList<string>> ListVersionsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>([]);

    public async Task InstallAsync(string version, IProgress<string> progress, CancellationToken cancellationToken)
    {
        Invalidate();
        progress.Report(UiText.Get("Dep.ChromiumFinding", "Looking for Chrome or Chromium, downloading it when there is none"));
        var download = new DownloadProgress(progress);
        var options = new ChromeInstallerOptions { CacheDirectory = _directory };
        string executable = await _ensure(options, download, cancellationToken);
        try
        {
            await _verify(executable, cancellationToken);
        }
        catch (WebwrightException exception) when (!IsDownloaded(executable))
        {
            // The browser on this machine cannot be driven: download one that can.
            progress.Report(exception.Message);
            options.UseInstalledChrome = false;
            executable = await _ensure(options, download, cancellationToken);
            await _verify(executable, cancellationToken);
        }

        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, MarkerFile), executable, cancellationToken);
        Activate();
        progress.Report(UiText.Get("Dep.ChromiumReady", "Chromium is ready"));
    }

    public void Activate()
    {
        string? current = Environment.GetEnvironmentVariable(ExecutableVariable);
        if (!string.IsNullOrEmpty(current) && current != _exported)
        {
            return;
        }

        _exported = InstalledExecutable();
        Environment.SetEnvironmentVariable(ExecutableVariable, _exported);
    }

    public void Invalidate()
    {
        try
        {
            File.Delete(Path.Combine(_directory, MarkerFile));
        }
        catch (IOException)
        {
            // No marker, or it is in use: there is nothing else to do.
        }

        Activate();
    }

    /// <summary>
    /// Starts the browser headless. A machine that refuses the Chromium sandbox (root in a container, or a
    /// distribution that restricts user namespaces) gets one more attempt without it.
    /// </summary>
    public static async Task<Browser> LaunchAsync(Playwright playwright, string? executablePath, CancellationToken cancellationToken)
    {
        var options = new BrowserTypeLaunchOptions { ExecutablePath = executablePath };
        try
        {
            return await playwright.Chromium.LaunchAsync(options, cancellationToken);
        }
        catch (BrowserLaunchException)
        {
            options.ChromiumSandbox = false;
            return await playwright.Chromium.LaunchAsync(options, cancellationToken);
        }
    }

    private static async Task VerifyAsync(string executable, CancellationToken cancellationToken)
    {
        await using Playwright playwright = await Playwright.CreateAsync();
        await using Browser browser = await LaunchAsync(playwright, executable, cancellationToken);
    }

    /// <summary>The executable the marker names, while it is still there.</summary>
    private string? InstalledExecutable()
    {
        try
        {
            string path = File.ReadAllText(Path.Combine(_directory, MarkerFile)).Trim();
            return File.Exists(path) ? path : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private bool IsDownloaded(string executable) =>
        Path.GetFullPath(executable).StartsWith(Path.GetFullPath(_directory) + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    /// <summary>One line for every tenth of the download: the dialog's log is short.</summary>
    private sealed class DownloadProgress(IProgress<string> progress) : IProgress<ChromeInstallProgress>
    {
        private int _reported = -1;

        public void Report(ChromeInstallProgress value)
        {
            if (value.Fraction is { } fraction && (int)(fraction * 10) is var tenth && tenth > _reported)
            {
                _reported = tenth;
                progress.Report(string.Format(UiText.Get("Dep.ChromiumDownloading", "Downloading Chrome: {0}%"), tenth * 10));
            }
        }
    }
}
