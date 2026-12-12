using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Services.Updates;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Test.Core;
using iTerminal.Core.Dialogs;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using StringAssert = Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>The update dialog's progress bar, drawn from what the download says in the service's log.</summary>
[TestClass]
public class UpdateDialogProgressTest
{
    private sealed class FakeUpdateService : IUpdateService
    {
        private readonly List<string> _log = [];

        public string CurrentVersion => "1.5.0";

        public UpdateInfo? Available { get; set; } = new("2.0.0", new GitHubAsset("iTerminal-2.0.msi", "https://example.invalid/iTerminal-2.0.msi", 1234, null));

        public bool IsSkipped => false;

        public UpdateInstallKind InstallKind => UpdateInstallKind.Installer;

        public bool CanInstall => true;

        public bool IsBusy { get; set; }

        public TransferProgress? Transfer => null;

        public IReadOnlyList<string> Log => _log;

        public string ReleasesAddress => "https://example.invalid/releases";

        public void AddLog(string line) => _log.Add(line);

        public Task<UpdateInfo?> CheckAsync(CancellationToken cancellationToken) => Task.FromResult(Available);

        public void Skip()
        {
        }

        public Task<bool> InstallAsync(CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private static async Task<(UpdateDialog Dialog, Control Root)> OpenAsync(FakeUpdateService service)
    {
        UpdateDialog dialog = new(service, TestTheme());
        Control root = await ShowAsync(dialog);
        return (dialog, root);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseProgress_ReadsTheNewestDownloadLine()
    {
        UpdateDialog.UpdateProgress? progress = UpdateDialog.ParseProgress(
            ["Downloading iTerminal-2.0.msi: 1.0 of 10.0 MB", "Downloading iTerminal-2.0.msi: 2.5 of 10.0 MB"]);

        Assert.IsNotNull(progress);
        Assert.AreEqual(0.25, progress.Value.Fraction, 1e-9);
        Assert.AreEqual("2.5 of 10.0 MB", progress.Value.Label);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseProgress_AcceptsADecimalComma()
    {
        UpdateDialog.UpdateProgress? progress = UpdateDialog.ParseProgress(["Downloading a.msi: 5,0 of 20,0 MB"]);

        Assert.AreEqual(0.25, progress!.Value.Fraction, 1e-9);
        Assert.AreEqual("5,0 of 20,0 MB", progress.Value.Label);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseProgress_IsCompleteOnceDownloadedOrTheInstallerStarts()
    {
        Assert.AreEqual(1.0, UpdateDialog.ParseProgress(["Downloading a.msi: 1.0 of 10.0 MB", "Downloaded a.msi (10.0 MB, checksum verified)"])!.Value.Fraction);
        Assert.AreEqual(1.0, UpdateDialog.ParseProgress(["Starting the installer. iTerminal closes so its files can be replaced."])!.Value.Fraction);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseProgress_HasNoFraction_ForUnknownSizeNothingYetOrAFailure()
    {
        Assert.IsNull(UpdateDialog.ParseProgress([]));
        Assert.IsNull(UpdateDialog.ParseProgress(["Downloading a.msi: 3.0 MB"]));
        Assert.IsNull(UpdateDialog.ParseProgress(["Downloading a.msi: 3.0 of 0.0 MB"]));
        Assert.IsNull(UpdateDialog.ParseProgress(["Downloading a.msi: 3.0 of 10.0 MB", "The update could not be installed: no space"]));
        Assert.IsNull(UpdateDialog.ParseProgress(["something else entirely"]));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseProgress_NeverExceedsTheWhole()
    {
        Assert.AreEqual(1.0, UpdateDialog.ParseProgress(["Downloading a.msi: 12.0 of 10.0 MB"])!.Value.Fraction);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ProgressBar_FillsInProportion_AndFallsBackToAPercentageWhenNarrow()
    {
        (string filled, string empty, string tail) = UpdateDialog.ProgressBar(new UpdateDialog.UpdateProgress(0.5, "5.0 of 10.0 MB"), 72);
        Assert.AreEqual(15, filled.Count(c => c == '█'));
        Assert.AreEqual(15, empty.Count(c => c == '░'));
        Assert.IsTrue(filled.StartsWith('[') && empty.EndsWith(']'));
        StringAssert.Contains(tail, " 50%");
        StringAssert.Contains(tail, "5.0 of 10.0 MB");

        (string narrowFilled, string narrowEmpty, string narrowTail) = UpdateDialog.ProgressBar(new UpdateDialog.UpdateProgress(0.5, "5.0 of 10.0 MB"), 12);
        Assert.AreEqual(string.Empty, narrowFilled);
        Assert.AreEqual(string.Empty, narrowEmpty);
        Assert.AreEqual("50%", narrowTail);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WhileDownloading_TheDialogDrawsABarFromTheLog_InPlaceOfWorking()
    {
        FakeUpdateService service = new() { IsBusy = true };
        service.AddLog("Downloading iTerminal-2.0.msi: 5.0 of 10.0 MB");
        (UpdateDialog dialog, Control root) = await OpenAsync(service);

        ScreenBuffer screen = Render(root);
        AssertScreenContains(screen, "█");
        AssertScreenContains(screen, "░");
        AssertScreenContains(screen, " 50%");
        AssertScreenContains(screen, "5.0 of 10.0 MB");
        AssertScreenContains(screen, "Downloading iTerminal-2.0.msi");
        AssertScreenDoesNotContain(screen, "Working...");
        AssertScreenDoesNotContain(screen, "msi: 5.0 of 10.0", "the raw console line is replaced by the bar");

        service.AddLog("Downloading iTerminal-2.0.msi: 10.0 of 10.0 MB");
        dialog.OnIdle();
        AssertScreenContains(Render(root), "100%");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BusyWithoutAnyProgressYet_StillSaysWorking_AndWhenIdleNoBarShows()
    {
        FakeUpdateService busy = new() { IsBusy = true };
        (_, Control root) = await OpenAsync(busy);
        AssertScreenContains(Render(root), "Working...");

        FakeUpdateService idle = new();
        idle.AddLog("Downloading a.msi: 5.0 of 10.0 MB");
        (_, Control idleRoot) = await OpenAsync(idle);
        AssertScreenDoesNotContain(Render(idleRoot), "50%");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBar_ReplacesTheLogLines_ButAFailureAfterwardsShowsTheLogAgain()
    {
        FakeUpdateService service = new() { IsBusy = true };
        service.AddLog("Checking the release");
        service.AddLog("Downloading a.msi: 5.0 of 10.0 MB");
        (UpdateDialog dialog, Control root) = await OpenAsync(service);
        ScreenBuffer screen = Render(root);
        AssertScreenDoesNotContain(screen, "Checking the release");
        AssertScreenContains(screen, " 50%");

        service.AddLog("The update could not be installed: no space left");
        service.IsBusy = false;
        dialog.OnIdle();

        screen = Render(root);
        AssertScreenContains(screen, "The update could not be installed: no space left");
        AssertScreenContains(screen, "Downloading a.msi: 5.0 of 10.0 MB");
        AssertScreenDoesNotContain(screen, "█");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task BusyWithLogLinesThatAreNotProgress_StillShowsThem_AndWorking()
    {
        FakeUpdateService service = new() { IsBusy = true };
        service.AddLog("Contacting the server");
        (_, Control root) = await OpenAsync(service);

        ScreenBuffer screen = Render(root);

        AssertScreenContains(screen, "Contacting the server");
        AssertScreenContains(screen, "Working...");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheStage_NamesWhatIsHappening()
    {
        Assert.AreEqual("Downloading a.msi", UpdateDialog.ParseProgress(["Downloading a.msi: 1.0 of 10.0 MB"])!.Value.Stage);
        Assert.AreEqual("Download complete", UpdateDialog.ParseProgress(["Downloaded a.msi (10.0 MB, checksum verified)"])!.Value.Stage);
        Assert.AreEqual("Starting the installer", UpdateDialog.ParseProgress(["Starting the installer. iTerminal closes so its files can be replaced."])!.Value.Stage);
    }
}
