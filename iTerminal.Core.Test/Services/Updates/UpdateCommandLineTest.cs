using iTerminal.Infrastructure.Services.Updates;
using iTerminal.Infrastructure.Hosting;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Application.Services.Updates;
using Moq;

namespace iTerminal.Core.Test.Services.Updates;

[TestClass]
public class UpdateCommandLineTest
{
    private static Mock<IUpdateService> Updates(UpdateInfo? available, bool canInstall, bool installed = true, params string[] log)
    {
        var updates = new Mock<IUpdateService>();
        updates.SetupGet(u => u.CurrentVersion).Returns("1.1.0");
        updates.SetupGet(u => u.ReleasesAddress).Returns("https://example.test/releases");
        updates.SetupGet(u => u.CanInstall).Returns(canInstall);
        updates.SetupGet(u => u.Log).Returns(log);
        updates.Setup(u => u.CheckAsync(It.IsAny<CancellationToken>())).ReturnsAsync(available);
        updates.Setup(u => u.InstallAsync(It.IsAny<CancellationToken>())).ReturnsAsync(installed);
        return updates;
    }

    [TestMethod]
    public void TheSwitchIsReadFromTheCommandLine()
    {
        Assert.IsTrue(LaunchOptions.Parse(["--update"]).Update);
        Assert.IsTrue(LaunchOptions.Parse(["--other", "--update"]).Update);
        Assert.IsFalse(LaunchOptions.Parse(["--updates"]).Update);
        Assert.IsFalse(LaunchOptions.Parse([]).Update);
    }

    [TestMethod]
    public void HelpIsRequestedByHelpSwitchesOnly()
    {
        Assert.IsTrue(LaunchOptions.Parse(["--help"]).HelpRequested);
        Assert.IsTrue(LaunchOptions.Parse(["-h"]).HelpRequested);
        Assert.IsTrue(LaunchOptions.Parse(["-?"]).HelpRequested);
        Assert.IsFalse(LaunchOptions.Parse(["--update"]).HelpRequested);
        Assert.IsFalse(LaunchOptions.Parse([]).HelpRequested);
    }

    [TestMethod]
    public void AMistypedSwitchIsReportedAndDoesNotStopTheRead()
    {
        LaunchOptions options = LaunchOptions.Parse(["--udpate", "--wait-for-parent", "12"]);

        CollectionAssert.AreEqual(new[] { "--udpate" }, options.UnknownSwitches().ToArray());
        Assert.IsFalse(options.Update);
        Assert.AreEqual(12, options.ParentProcessId);
    }

    [TestMethod]
    public void KnownSwitchesAndWordsAreNotReportedAsUnknown()
    {
        CollectionAssert.AreEqual(Array.Empty<string>(), LaunchOptions.Parse(["--update", "--help"]).UnknownSwitches().ToArray());
        CollectionAssert.AreEqual(Array.Empty<string>(), LaunchOptions.Parse(["/some/path"]).UnknownSwitches().ToArray());
        CollectionAssert.AreEqual(Array.Empty<string>(), LaunchOptions.Parse([]).UnknownSwitches().ToArray());
    }

    [TestMethod]
    public void TheWaitForParentIdIsRead()
    {
        Assert.AreEqual(1234, LaunchOptions.Parse(["--wait-for-parent", "1234"]).ParentProcessId);
        Assert.IsNull(LaunchOptions.Parse(["--wait-for-parent", "x"]).ParentProcessId);
        Assert.IsNull(LaunchOptions.Parse([]).ParentProcessId);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACancelledCheckIsAFailureNotAnUpToDateAnswer()
    {
        Mock<IUpdateService> updates = Updates(null, canInstall: true);
        using var cancel = new CancellationTokenSource();
        updates.Setup(u => u.CheckAsync(It.IsAny<CancellationToken>()))
            .Callback(() => cancel.Cancel())
            .ReturnsAsync((UpdateInfo?)null);
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, cancel.Token);

        Assert.AreEqual(UpdateCommandLine.Failed, code);
        StringAssert.Contains(output.ToString(), "The update was cancelled");
        updates.Verify(u => u.InstallAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACancelledInstallIsAFailure()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: true);
        using var cancel = new CancellationTokenSource();
        updates.Setup(u => u.InstallAsync(It.IsAny<CancellationToken>()))
            .Callback(() => cancel.Cancel())
            .ThrowsAsync(new OperationCanceledException(cancel.Token));
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, cancel.Token);

        Assert.AreEqual(UpdateCommandLine.Failed, code);
        StringAssert.Contains(output.ToString(), "The update was cancelled");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ANewReleaseIsInstalledAndTheRunSucceeds()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: true, installed: true, "Starting the update.");
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        Assert.AreEqual(UpdateCommandLine.Success, code);
        updates.Verify(u => u.InstallAsync(It.IsAny<CancellationToken>()), Times.Once);
        StringAssert.Contains(output.ToString(), "Installing iTerminal 1.2.0");
        StringAssert.Contains(output.ToString(), "Starting the update.");
        StringAssert.Contains(output.ToString(), "a few seconds after this command exits");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AWinGetInstallIsNotUpdatedByThisCopy()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: false);
        updates.SetupGet(u => u.InstallKind).Returns(UpdateInstallKind.PackageManager);
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        Assert.AreEqual(UpdateCommandLine.Failed, code);
        updates.Verify(u => u.InstallAsync(It.IsAny<CancellationToken>()), Times.Never);
        StringAssert.Contains(output.ToString(), "winget upgrade TamasNagy.iTerminal");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithNoNewerReleaseNothingIsInstalled()
    {
        Mock<IUpdateService> updates = Updates(available: null, canInstall: true);
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        Assert.AreEqual(UpdateCommandLine.Success, code);
        updates.Verify(u => u.InstallAsync(It.IsAny<CancellationToken>()), Times.Never);
        StringAssert.Contains(output.ToString(), "up to date");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AReleaseThisCopyCannotInstallFailsWithTheReleasesAddress()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: false);
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        Assert.AreEqual(UpdateCommandLine.Failed, code);
        updates.Verify(u => u.InstallAsync(It.IsAny<CancellationToken>()), Times.Never);
        StringAssert.Contains(output.ToString(), "https://example.test/releases");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnInstallThatDoesNotStartFails()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: true, installed: false, "The installer was not started.");
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        Assert.AreEqual(UpdateCommandLine.Failed, code);
        StringAssert.Contains(output.ToString(), "The installer was not started.");
    }

    [TestMethod]
    public void TheBarShowsThePercentageTheSizesAndTheRate()
    {
        string line = UpdateCommandLine.TransferBar.Frame(new TransferProgress(512 * 1048576L, 1024 * 1048576L), TimeSpan.FromSeconds(2), "Downloading iTerminal 1.2.0", 80);

        StringAssert.Contains(line, "Downloading iTerminal 1.2.0 [");
        StringAssert.Contains(line, " 50%  512.0 of 1024.0 MB  256.0 MB/s");
        StringAssert.Contains(line, "[" + new string('#', 6) + new string('-', 7) + "]");
    }

    [TestMethod]
    public void TheBarIsNeverWiderThanTheTerminalLessOne()
    {
        foreach (int columns in new[] { 80, 120 })
        {
            string line = UpdateCommandLine.TransferBar.Frame(new TransferProgress(99 * 1048576L, 100 * 1048576L), TimeSpan.FromSeconds(3), "Downloading iTerminal 1.2.0", columns);

            Assert.IsTrue(line.Length <= columns - 1, $"{line.Length} characters on a {columns}-column terminal");
        }
    }

    [TestMethod]
    public void AnUnknownSizeShowsOnlyTheBytesReceived()
    {
        string line = UpdateCommandLine.TransferBar.Frame(new TransferProgress(3 * 1048576L, null), TimeSpan.FromSeconds(1), "Downloading iTerminal 1.2.0", 80);

        Assert.AreEqual("Downloading iTerminal 1.2.0: 3.0 MB  3.0 MB/s", line);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ADownloadIsDrawnAsABarRedrawnInPlace()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: true, installed: true);
        updates.SetupGet(u => u.Transfer).Returns(new TransferProgress(1048576, 2097152));
        var output = new StringWriter();

        int code = await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None, barColumns: 80);

        Assert.AreEqual(UpdateCommandLine.Success, code);
        StringAssert.Contains(output.ToString(), "\rDownloading iTerminal 1.2.0 [");
        StringAssert.Contains(output.ToString(), " 50%  1.0 of 2.0 MB");
        Assert.IsTrue(output.ToString().EndsWith(Environment.NewLine, StringComparison.Ordinal), "The bar's line is ended once the install finishes.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WithRedirectedOutputTheDownloadIsReportedALineATenth()
    {
        Mock<IUpdateService> updates = Updates(new UpdateInfo("1.2.0", null), canInstall: true, installed: true);
        updates.SetupGet(u => u.Transfer).Returns(new TransferProgress(10485760, 10485760));
        var output = new StringWriter();

        await UpdateCommandLine.RunAsync(updates.Object, output, CancellationToken.None);

        StringAssert.Contains(output.ToString(), "Downloading iTerminal 1.2.0: 100% (10.0 of 10.0 MB)");
        Assert.IsFalse(output.ToString().Replace(Environment.NewLine, "").Contains('\r'), "Redirected output has no line to redraw; its only carriage returns are the line endings.");
    }
}
