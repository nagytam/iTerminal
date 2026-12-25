using iTerminal.Infrastructure.Services.RuntimeDependencies;
using TNagy.Webwright;

namespace iTerminal.Core.Test.Services.RuntimeDependencies;

[TestClass]
[DoNotParallelize] // Activate writes a process-wide environment variable.
public class ChromiumRuntimeDependencyTest
{
    private string _root = string.Empty;
    private string? _previousVariable;

    [TestInitialize]
    public void CreateRoot()
    {
        _root = Path.Combine(Path.GetTempPath(), $"iTerminal.Runtimes.{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
        _previousVariable = Environment.GetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable);
        Environment.SetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable, null);
    }

    [TestCleanup]
    public void DeleteRoot()
    {
        Environment.SetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable, _previousVariable);
        Directory.Delete(_root, recursive: true);
    }

    private string MakeExecutable(params string[] parts)
    {
        string path = Path.Combine([_root, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "chrome");
        return path;
    }

    private ChromiumRuntimeDependency NewDependency(string executable, Func<string, CancellationToken, Task>? verify = null) =>
        new(_root, (_, _, _) => Task.FromResult(executable), verify ?? ((_, _) => Task.CompletedTask));

    private static Task InstallAsync(ChromiumRuntimeDependency dependency) =>
        dependency.InstallAsync(dependency.ExpectedVersion, new Progress<string>(), CancellationToken.None);

    [Timeout(60_000)]
    [TestMethod]
    public void NothingInstalledMeansNoInstalledVersion()
    {
        var dependency = NewDependency("unused");

        Assert.IsNull(dependency.InstalledVersion());
        Assert.IsFalse(dependency.IsExistingInstall);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnInstalledBrowserIsUsedAsItIsAndExported()
    {
        string chrome = MakeExecutable("system", "chrome");
        var dependency = NewDependency(chrome);

        await InstallAsync(dependency);

        Assert.AreEqual(ChromiumRuntimeDependency.SystemVersion, dependency.InstalledVersion());
        Assert.AreEqual(chrome, Environment.GetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ADownloadReportsItsVersion()
    {
        string chrome = MakeExecutable("chromium", "chrome", "stable-linux64-140.0.7339.80", "chrome-linux64", "chrome");
        var dependency = NewDependency(chrome);

        await InstallAsync(dependency);

        Assert.AreEqual("140.0.7339.80", dependency.InstalledVersion());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnInstalledBrowserThatCannotBeDrivenIsReplacedByADownload()
    {
        string system = MakeExecutable("system", "chrome");
        string downloaded = MakeExecutable("chromium", "chrome", "stable-linux64-140.0.7339.80", "chrome-linux64", "chrome");
        var dependency = new ChromiumRuntimeDependency(
            _root,
            (options, _, _) => Task.FromResult(options.UseInstalledChrome ? system : downloaded),
            (path, _) => path == system ? Task.FromException(new BrowserLaunchException("no")) : Task.CompletedTask);

        await InstallAsync(dependency);

        Assert.AreEqual("140.0.7339.80", dependency.InstalledVersion());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InvalidatingReportsTheBrowserMissingAndTakesTheExportBack()
    {
        var dependency = NewDependency(MakeExecutable("system", "chrome"));
        await InstallAsync(dependency);

        dependency.Invalidate();

        Assert.IsNull(dependency.InstalledVersion());
        Assert.IsNull(Environment.GetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePersonsOwnVariableIsLeftAlone()
    {
        Environment.SetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable, "/opt/mine/chrome");
        var dependency = NewDependency(MakeExecutable("system", "chrome"));

        await InstallAsync(dependency);

        Assert.AreEqual("/opt/mine/chrome", Environment.GetEnvironmentVariable(ChromiumRuntimeDependency.ExecutableVariable));
    }

    /// <summary>Starts the Chrome of this machine, or downloads one, so it is kept off the regular run.</summary>
    [Timeout(300_000)]
    [TestMethod]
    [Ignore("Needs a Chrome or downloads one (about 150 MB); run it by hand.")]
    public async Task InstallAsyncSetsUpARealBrowser()
    {
        var dependency = new ChromiumRuntimeDependency(_root);

        await InstallAsync(dependency);

        Assert.IsNotNull(dependency.InstalledVersion());
    }
}
