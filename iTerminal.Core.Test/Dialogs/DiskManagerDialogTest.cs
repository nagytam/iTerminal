using iTerminal.Presentation.Model;
using iTerminal.Presentation.Dialogs;
using iTerminal.Domain.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Data;
using iConsole.Tasks;
using iTerminal.Core.Data;
using iTerminal.Core.Dialogs;
using System.Linq;
using iTerminal.Core.Model;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Dialogs.Test;

[TestClass]
public class DiskManagerDialogTest
{
    [Timeout(60_000)]
    [TestMethod]
    public async Task ListsTheDrives()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel();
        model.Drives.Add(new Drive { Name = "C:", Url = new Url(Path.GetTempPath()) });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return Render(dialog).Contains("C:");
        }, "the drive to be listed");
        Assert.AreEqual("Disk manager", dialog.Title);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task NoDrivesIsSaidRatherThanLeftBlank()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel();
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);

        // Before the first pass an empty list means "not read yet" — saying "none" then is wrong.
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "Reading the drives");

        model.IsLoaded = true;
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "No drives found.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeClosesIt()
    {
        using var taskManager = new TaskManager();
        var dialog = new DiskManagerDialog(taskManager, new DriveInfoModel(), TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        var root = await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedDetailRead_IsSaidOnThePane_NotLeftAsReading()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        model.Drives.Add(new Drive { Name = root, Url = new Url(root), DriveInfo = new System.IO.DriveInfo(root) });
        var drives = new Moq.Mock<iTerminal.Application.Services.Drives.IDriveActionsService>();
        drives.Setup(d => d.GetBitLockerStatusAsync(Moq.It.IsAny<string>(), Moq.It.IsAny<CancellationToken>()))
            .Throws(new InvalidOperationException("BitLocker query refused"));
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), drives.Object);
        await ShowAsync(dialog);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return Render(dialog).Contains("Could not read");
        }, "the failed read to be said on the pane");
        AssertScreenDoesNotContain(Render(dialog), "Reading...");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EachRow_ShowsItsUsageBarAndPercentage()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = "C:".PadRight(Drive.NameColumnWidth) + " Label: Work", Url = new Url(Path.GetTempPath()), UsedFraction = 0.76 });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return Render(dialog).Contains(" 76%");
        }, "the usage bar to be drawn on the row");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheDetailsPane_ShowsTheUsedShareOfTheDrive()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        model.Drives.Add(new Drive { Name = root, Url = new Url(root), DriveInfo = new System.IO.DriveInfo(root), UsedFraction = 0.5 });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return dialog.DetailsText.Contains("50%");
        }, "the used share to be shown in the details");
    }

    [TestMethod]
    public void UsedFraction_IsNullWithoutAVolume_AndTheUsedShareOtherwise()
    {
        Assert.IsNull(Drive.UsedFractionOf(null));

        var root = new System.IO.DriveInfo(Path.GetPathRoot(Path.GetTempPath())!);
        if (root.IsReady && root.TotalSize > 0)
        {
            var fraction = Drive.UsedFractionOf(root);
            Assert.IsNotNull(fraction);
            Assert.IsTrue(fraction is >= 0 and <= 1);
        }
    }

    /// <summary>A cloud row as the job lists it: no DriveInfo, its name carries the "not configured" suffix.</summary>
    private static Drive CloudRow() => new()
    {
        DriveInfo = null,
        Name = Container.ONEDRIVE + " " + iConsole.Localization.UiText.Get("Drive.CloudNotConfigured", "Cloud sign-in not configured"),
        Url = Container.ONEDRIVE,
        IsCloudConfigured = false
    };

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACloudRow_ShowsCloudDetails_NotTheMemoryDriveOnes()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(CloudRow());
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);

        await WaitUntilAsync(() =>
        {
            dialog.OnIdle();
            return Render(dialog).Contains("Cloud drive");
        }, "the cloud details to be shown");
        AssertScreenDoesNotContain(Render(dialog), "saved to its database");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACloudRow_EjectSaysItHasNoMediaToEject()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(CloudRow());
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), Moq.Mock.Of<iTerminal.Application.Services.Drives.IDriveActionsService>());
        await ShowAsync(dialog);
        dialog.OnIdle();

        await dialog.EjectAsync();
        dialog.OnIdle();

        StringAssert.Contains(dialog.Status, "A cloud drive has no media to eject.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ACloudRow_TakesItsRootFromTheUrl_NotFromItsSuffixedName()
    {
        // The name reads "onedrive:// Cloud sign-in not configured"; the root the actions and details use must be the URL.
        var root = typeof(DiskManagerDialog).GetMethod("RootOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Assert.IsNotNull(root);

        Assert.AreEqual(Container.ONEDRIVE, root.Invoke(null, [CloudRow()]));
    }

    [TestMethod]
    public void ColumnsFor_ANarrowTableDropsTheOptionalColumnsFirst_AndKeepsTheUsage()
    {
        var narrow = DiskManagerDialog.ColumnsFor(40);
        CollectionAssert.AreEqual(new[] { DiskManagerDialog.DriveColumn.Drive, DiskManagerDialog.DriveColumn.Total, DiskManagerDialog.DriveColumn.Free, DiskManagerDialog.DriveColumn.Used }, narrow.ToArray());

        var wide = DiskManagerDialog.ColumnsFor(120);
        CollectionAssert.Contains(wide.ToList(), DiskManagerDialog.DriveColumn.Label);
        CollectionAssert.Contains(wide.ToList(), DiskManagerDialog.DriveColumn.Type);
        CollectionAssert.Contains(wide.ToList(), DiskManagerDialog.DriveColumn.FileSystem);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFilter_NarrowsTheRowsByLabel()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = "A:", Url = new Url(Path.GetTempPath()), VolumeLabel = "Backups" });
        model.Drives.Add(new Drive { Name = "B:", Url = new Url(Path.GetTempPath()), VolumeLabel = "Music" });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);
        dialog.OnIdle();
        Assert.AreEqual(2, dialog.ShownCount);

        dialog.FilterForTest.Text = "mus";
        dialog.OnIdle();

        Assert.AreEqual(1, dialog.ShownCount);
        Assert.AreEqual("B:", dialog.SelectedDrive!.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Slash_FocusesTheFilter_AndEscClearsItBeforeClosing()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = "A:", Url = new Url(Path.GetTempPath()) });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        var root = await ShowAsync(dialog);

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Oem2, '/'));
        Assert.IsTrue(dialog.FilterForTest.IsFocused, "/ moves the focus to the filter");

        dialog.FilterForTest.Text = "x";
        Assert.IsTrue(dialog.IsOverlayOpen, "a filter with text is a layer Esc takes down first");
        dialog.CloseOverlay();
        Assert.IsFalse(dialog.IsOverlayOpen);
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog), "clearing the filter leaves the dialog open");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task T_ShowsOneKindOfDriveAndSaysWhich()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = "A:", Url = new Url(Path.GetTempPath()) });
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService());
        await ShowAsync(dialog);
        dialog.OnIdle();
        AssertScreenContains(Render(dialog), "all types");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.T, 't'));
        dialog.OnIdle();

        AssertScreenContains(Render(dialog), "Fixed");
        Assert.AreEqual(0, dialog.ShownCount, "a drive that is not fixed is not shown");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Enter_OpensTheDriveInThePanelAndClosesTheDialog()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = Container.MEMORY_DRIVE, Url = Container.MEMORY_DRIVE });
        var content = new Moq.Mock<iConsole.Interfaces.IContentModelService>();
        content.Setup(c => c.SetUrlAsync(Moq.It.IsAny<Url>())).Returns(Task.CompletedTask);
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(),
            contentModelService: content.Object);
        var root = await ShowAsync(dialog);
        dialog.OnIdle();

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        content.Verify(c => c.SetUrlAsync(Moq.It.Is<Url>(u => u.FullUrl == Container.MEMORY_DRIVE)), Moq.Times.Once);
        Assert.IsFalse(root.Controls.AsSnapshot().Contains(dialog));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Enter_OnACloudRowThatIsNotSetUp_SaysSoAndStaysOpen()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(CloudRow());
        var content = new Moq.Mock<iConsole.Interfaces.IContentModelService>();
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(),
            contentModelService: content.Object);
        var root = await ShowAsync(dialog);
        dialog.OnIdle();

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        StringAssert.Contains(dialog.Status, "not set up");
        content.Verify(c => c.SetUrlAsync(Moq.It.IsAny<Url>()), Moq.Times.Never);
        Assert.IsTrue(root.Controls.AsSnapshot().Contains(dialog));
    }

    private static Moq.Mock<iTerminal.Application.Services.Drives.IDriveActionsService> EjectingDrives()
    {
        var drives = new Moq.Mock<iTerminal.Application.Services.Drives.IDriveActionsService>();
        drives.Setup(d => d.EjectAsync(Moq.It.IsAny<string>(), Moq.It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(new iTerminal.Application.Services.Drives.DriveActionResult(true, "Ejected")));
        return drives;
    }

    private static int EjectCalls(Moq.Mock<iTerminal.Application.Services.Drives.IDriveActionsService> drives) =>
        drives.Invocations.Count(i => i.Method.Name == nameof(iTerminal.Application.Services.Drives.IDriveActionsService.EjectAsync));

    [Timeout(60_000)]
    [TestMethod]
    public async Task EjectOfAFixedDrive_AsksFirst_AndOnlyYEjects()
    {
        using var taskManager = new TaskManager();
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var info = new System.IO.DriveInfo(root);
        if (info.DriveType == System.IO.DriveType.Removable)
        {
            Assert.Inconclusive("the temporary folder is on a removable drive, which ejects without a question");
        }
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = root, Url = new Url(root), DriveInfo = info });
        var drives = EjectingDrives();
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), drives.Object);
        await ShowAsync(dialog);
        dialog.OnIdle();

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.E, 'E'));
        dialog.OnIdle();

        StringAssert.Contains(dialog.Status, "y:yes");
        Assert.AreEqual(0, EjectCalls(drives), "a fixed drive must not be ejected before y");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.Y, 'y'));
        await WaitUntilAsync(() => EjectCalls(drives) == 1, "the eject to run after y");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnEjectQuestion_IsAnsweredNoByN_AndEjectsNothing()
    {
        using var taskManager = new TaskManager();
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var info = new System.IO.DriveInfo(root);
        if (info.DriveType == System.IO.DriveType.Removable)
        {
            Assert.Inconclusive("the temporary folder is on a removable drive, which ejects without a question");
        }
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(new Drive { Name = root, Url = new Url(root), DriveInfo = info });
        var drives = EjectingDrives();
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), drives.Object);
        await ShowAsync(dialog);
        dialog.OnIdle();

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.E, 'E'));
        await dialog.HandleKeyEventAsync(Key(ConsoleKey.N, 'n'));
        dialog.OnIdle();

        Assert.AreEqual(string.Empty, dialog.Status);
        Assert.IsFalse(dialog.IsOverlayOpen, "the question is gone after n");
        Assert.AreEqual(0, EjectCalls(drives));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AMessage_IsClearedByTheNextKey()
    {
        using var taskManager = new TaskManager();
        var model = new DriveInfoModel { IsLoaded = true };
        model.Drives.Add(CloudRow());
        var dialog = new DiskManagerDialog(taskManager, model, TestTheme(), Moq.Mock.Of<iConsole.Services.IBeepService>(), new iConsole.Services.DateTimeProviderService(), Moq.Mock.Of<iTerminal.Application.Services.Drives.IDriveActionsService>());
        await ShowAsync(dialog);
        dialog.OnIdle();
        await dialog.EjectAsync();
        dialog.OnIdle();
        StringAssert.Contains(dialog.Status, "A cloud drive has no media to eject.");

        await dialog.HandleKeyEventAsync(Key(ConsoleKey.DownArrow));
        dialog.OnIdle();

        Assert.AreEqual(string.Empty, dialog.Status);
    }
}
