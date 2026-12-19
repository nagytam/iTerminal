using System.Diagnostics;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Application.Services.Shell;
using Moq;

namespace iTerminal.Core.Test.Services.FileAssociations;

/// <summary>
/// The Linux opener path of <see cref="FileLauncher"/>: a fake xdg-open, first on the PATH, stands in for the desktop's, so no real
/// program is started. The PATH is changed for the process, so the class does not run beside other tests.
/// </summary>
[TestClass]
[DoNotParallelize]
public class FileLauncherOpenerTest
{
    private string _folder = string.Empty;
    private string _file = string.Empty;
    private string _originalPath = string.Empty;

    [TestInitialize]
    public void Start()
    {
        _folder = Path.Combine(Path.GetTempPath(), "opener-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(_folder);
        _file = Path.Combine(_folder, "notes.txt");
        File.WriteAllText(_file, "text");
        _originalPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
    }

    [TestCleanup]
    public void Stop()
    {
        Environment.SetEnvironmentVariable("PATH", _originalPath);
        Directory.Delete(_folder, recursive: true);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenerMissing_IsAFailure_NamingTheOpener()
    {
        RequireLinux();
        // Only the empty folder on the PATH: nothing there is xdg-open.
        Environment.SetEnvironmentVariable("PATH", _folder);

        LaunchOutcome outcome = await new FileLauncher(Mock.Of<IInteractiveShellService>()).OpenWithSystemDefaultAsync(_file);

        Assert.IsFalse(outcome.Started);
        StringAssert.Contains(outcome.Failure ?? string.Empty, "xdg-open is not installed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenerThatExitsWithAnError_IsAFailure_WithItsExitCodeAndMessage()
    {
        RequireLinux();
        UseOpener("echo 'xdg-open: no method available for opening' >&2\nexit 3");

        LaunchOutcome outcome = await new FileLauncher(Mock.Of<IInteractiveShellService>()).OpenWithSystemDefaultAsync(_file);

        Assert.IsFalse(outcome.Started, "an opener that exits non-zero did not open the file");
        StringAssert.Contains(outcome.Failure ?? string.Empty, "exit code 3");
        StringAssert.Contains(outcome.Failure ?? string.Empty, "no method available");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenerThatExitsCleanly_IsStarted()
    {
        RequireLinux();
        UseOpener("exit 0");

        LaunchOutcome outcome = await new FileLauncher(Mock.Of<IInteractiveShellService>()).OpenWithSystemDefaultAsync(_file);

        Assert.IsTrue(outcome.Started, outcome.Failure);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenerStillRunningAfterTheWait_IsStarted_AndDoesNotBlockTheCaller()
    {
        RequireLinux();
        // An opener may stay until the program it started exits; the caller is not kept waiting for that.
        UseOpener("exec sleep 10");
        var watch = Stopwatch.StartNew();

        LaunchOutcome outcome = await new FileLauncher(Mock.Of<IInteractiveShellService>()).OpenWithSystemDefaultAsync(_file);

        Assert.IsTrue(outcome.Started, outcome.Failure);
        Assert.IsTrue(watch.Elapsed < TimeSpan.FromSeconds(8), $"the caller waited {watch.Elapsed} for the opener");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OpenUrl_WithAnOpenerThatExitsWithAnError_IsAFailure()
    {
        RequireLinux();
        UseOpener("exit 3");

        LaunchOutcome outcome = await new FileLauncher(Mock.Of<IInteractiveShellService>()).OpenUrlAsync("https://example.com/");

        Assert.IsFalse(outcome.Started);
        StringAssert.Contains(outcome.Failure ?? string.Empty, "exit code 3");
    }

    /// <summary>Puts a fake xdg-open with the given shell body first on the PATH.</summary>
    private void UseOpener(string body)
    {
        var bin = Path.Combine(_folder, "bin");
        Directory.CreateDirectory(bin);
        var script = Path.Combine(bin, "xdg-open");
        File.WriteAllText(script, "#!/bin/sh\n" + body + "\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Environment.SetEnvironmentVariable("PATH", bin + Path.PathSeparator + _originalPath);
    }

    private static void RequireLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Inconclusive("The opener is xdg-open on Linux; this test needs it.");
        }
    }
}
