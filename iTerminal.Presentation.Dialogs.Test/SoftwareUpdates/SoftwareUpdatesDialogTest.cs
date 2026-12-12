using iConsole.Controls;
using iConsole.Test.Core;
using iTerminal.Application.Services.SoftwareUpdates;
using iTerminal.Presentation.Dialogs.SoftwareUpdates;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using StringAssert = Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert;

namespace iTerminal.Core.Test.Dialogs.SoftwareUpdates;

/// <summary>The Software updates dialog: what it lists, when it installs, and what it says about it.</summary>
[TestClass]
public class SoftwareUpdatesDialogTest
{
    private sealed class FakeSoftwareUpdateService : ISoftwareUpdateService
    {
        private int _checkCalls;
        private int _installCalls;

        public string DisplayName { get; init; } = "APT";

        public bool IsSupported { get; init; } = true;

        public bool InstallFinishesInline { get; init; } = true;

        public SoftwareUpdateCheck NextCheck { get; set; } = new(
            true,
            [new SoftwareUpdate("bash", "5.1-6", "5.1-7", "APT"), new SoftwareUpdate("libc6", "2.35-1", "2.35-2", "APT")],
            string.Empty,
            false);

        public int CheckCalls => _checkCalls;

        public int InstallCalls => _installCalls;

        public Task<SoftwareUpdateCheck> CheckAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _checkCalls);
            return Task.FromResult(NextCheck);
        }

        public Task<SoftwareUpdateResult> InstallAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _installCalls);
            return Task.FromResult(new SoftwareUpdateResult(true, "The updates were installed."));
        }
    }

    private static async Task<(SoftwareUpdatesDialog Dialog, Control Root)> OpenAsync(FakeSoftwareUpdateService service)
    {
        SoftwareUpdatesDialog dialog = new(service, TestTheme());
        Control root = await ShowAsync(dialog);
        await dialog.CheckTask;
        dialog.OnIdle();
        return (dialog, root);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Open_ListsThePendingUpdatesOfTheService()
    {
        var service = new FakeSoftwareUpdateService();

        (SoftwareUpdatesDialog dialog, Control root) = await OpenAsync(service);

        Assert.AreEqual(1, service.CheckCalls);
        Assert.AreEqual(2, dialog.Updates.Count);
        StringAssert.Contains(dialog.Headline, "2");
        AssertScreenContains(Render(root), "bash  5.1-6 -> 5.1-7  [APT]");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Enter_InstallsEverythingListedAndReadsTheListAgain()
    {
        var service = new FakeSoftwareUpdateService();
        (SoftwareUpdatesDialog dialog, _) = await OpenAsync(service);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await dialog.InstallTask;
        await dialog.CheckTask;
        dialog.OnIdle();

        Assert.AreEqual(1, service.InstallCalls);
        Assert.AreEqual(2, service.CheckCalls);
        StringAssert.Contains(dialog.Result, "installed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Enter_DoesNothingWhenNoUpdatesAreListed()
    {
        var service = new FakeSoftwareUpdateService { NextCheck = new SoftwareUpdateCheck(true, [], string.Empty, false) };
        (SoftwareUpdatesDialog dialog, _) = await OpenAsync(service);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        Assert.AreEqual(0, service.InstallCalls);
        Assert.IsFalse(dialog.IsBusy);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Install_DoesNotReadTheListAgainWhenTheInstallOnlyStartsElsewhere()
    {
        var service = new FakeSoftwareUpdateService { InstallFinishesInline = false };
        (SoftwareUpdatesDialog dialog, _) = await OpenAsync(service);

        dialog.Install();
        await dialog.InstallTask;

        Assert.AreEqual(1, service.InstallCalls);
        Assert.AreEqual(1, service.CheckCalls);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5_ReadsTheUpdatesAgain()
    {
        var service = new FakeSoftwareUpdateService();
        (SoftwareUpdatesDialog dialog, _) = await OpenAsync(service);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));
        await dialog.CheckTask;

        Assert.AreEqual(2, service.CheckCalls);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Open_SaysUpToDateWhenOnlyDeferredUpdatesAreLeft()
    {
        var deferred = new DeferredUpdate(new SoftwareUpdate("apt", "3.3.3ubuntu0.1", "3.3.3ubuntu0.2", "APT"), PhasedRollout: true);
        var service = new FakeSoftwareUpdateService
        {
            NextCheck = new SoftwareUpdateCheck(true, [], string.Empty, false) { Deferred = [deferred] },
        };

        (SoftwareUpdatesDialog dialog, Control root) = await OpenAsync(service);
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        StringAssert.Contains(dialog.Headline, "up to date");
        Assert.AreEqual(0, dialog.Updates.Count);
        Assert.AreEqual(0, service.InstallCalls);
        AssertScreenContains(Render(root), "1 more are not installed by the upgrade yet");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Open_SaysSoWhenTheServiceIsNotSupported()
    {
        var service = new FakeSoftwareUpdateService { IsSupported = false };

        (SoftwareUpdatesDialog dialog, Control root) = await OpenAsync(service);

        Assert.AreEqual(0, service.CheckCalls);
        AssertScreenContains(Render(root), "No supported update service");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Open_ShowsTheFailureOfTheCheck()
    {
        var service = new FakeSoftwareUpdateService { NextCheck = SoftwareUpdateCheck.Fail("apt is locked") };

        (SoftwareUpdatesDialog dialog, _) = await OpenAsync(service);

        StringAssert.Contains(dialog.Headline, "apt is locked");
        Assert.AreEqual(0, dialog.Updates.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void HeadlineFor_SaysWhenTheSystemIsUpToDate()
    {
        string headline = SoftwareUpdatesDialog.HeadlineFor("pacman", new SoftwareUpdateCheck(true, [], string.Empty, false));

        StringAssert.Contains(headline, "pacman");
        StringAssert.Contains(headline, "up to date");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FormatRow_ShowsTheVersionChangeOnlyWhenTheSourceReportsOne()
    {
        Assert.AreEqual("bash  5.1 -> 5.2  [APT]", SoftwareUpdatesDialog.FormatRow(new SoftwareUpdate("bash", "5.1", "5.2", "APT")));
        Assert.AreEqual("kernel  6.5  [DNF]", SoftwareUpdatesDialog.FormatRow(new SoftwareUpdate("kernel", string.Empty, "6.5", "DNF")));
        Assert.AreEqual("KB5040442 cumulative update  [Windows Update]", SoftwareUpdatesDialog.FormatRow(new SoftwareUpdate("KB5040442 cumulative update", string.Empty, string.Empty, "Windows Update")));
    }
}
