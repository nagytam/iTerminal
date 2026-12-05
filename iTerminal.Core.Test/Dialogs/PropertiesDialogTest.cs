using iTerminal.Application.Services.Labels;
using iTerminal.Presentation.Dialogs;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.Origin;
using iConsole.Controls;
using iConsole.Helper;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Test.Core;
using iTerminal.Core.Dialogs;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using StringAssert = Microsoft.VisualStudio.TestTools.UnitTesting.StringAssert;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>Ctrl+F12: what the disk records, the attributes or mode that can be changed, and the folder total that arrives later.</summary>
[TestClass]
public class PropertiesDialogTest
{
    private static readonly DateTime Stamp = new(2025, 3, 4, 5, 6, 7);
    private static readonly UnixFileMode Octal644 = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    private static FileProperties File(
        FileAttributes attributes = FileAttributes.Archive,
        UnixFileMode? mode = null,
        bool folder = false,
        long? size = 1536,
        string? link = null)
        => new(Path.Combine(Path.GetTempPath(), "dir", "report.txt"), "report.txt", folder, folder ? null : size, Stamp, Stamp.AddDays(1), Stamp.AddDays(2), attributes, mode, link);

    private static IContentModelService Panels(params IContentModel[] models)
    {
        Mock<IContentModelService> panels = new();
        ConcurrentList<IContentModel> list = [];
        foreach (IContentModel model in models)
        {
            list.Add(model);
        }

        panels.SetupGet(p => p.ContentModels).Returns(list);
        return panels.Object;
    }

    private sealed class Rig
    {
        public required PropertiesDialog Dialog { get; init; }

        public required Control Root { get; init; }

        public required Mock<IFilePropertiesService> Service { get; init; }
    }

    private static async Task<Rig> OpenAsync(FileProperties? properties, Exception? readFailure = null, FolderMeasure? measure = null, Size? screen = null, IFileOriginService? origin = null)
    {
        Mock<IFilePropertiesService> service = new();
        if (readFailure is not null)
        {
            service.Setup(s => s.Read(It.IsAny<string>())).Throws(readFailure);
        }
        else
        {
            service.Setup(s => s.Read(It.IsAny<string>())).Returns(properties!);
        }

        service.Setup(s => s.MeasureAsync(It.IsAny<string>(), It.IsAny<IProgress<FolderMeasure>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(measure ?? new FolderMeasure(3, 2, 4096, 0));
        PropertiesDialog dialog = new(service.Object, Panels(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme(), originService: origin);
        dialog.Load(Path.Combine(Path.GetTempPath(), "dir", "report.txt"));
        Control root = await ShowAsync(dialog, screen);
        await dialog.MeasureTask;
        await dialog.OriginTask;
        dialog.OnIdle();
        return new Rig { Dialog = dialog, Root = root, Service = service };
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFile_ShowsItsFactsAndDates()
    {
        Rig rig = await OpenAsync(File());

        ScreenBuffer screen = Render(rig.Root);
        AssertScreenContains(screen, "Properties of report.txt");
        AssertScreenContains(screen, "Type        File");
        AssertScreenContains(screen, "Size");
        AssertScreenContains(screen, "2025-03-04 05:06:07");
        AssertScreenContains(screen, "2025-03-05 05:06:07");
        AssertScreenContains(screen, "2025-03-06 05:06:07");
        AssertScreenDoesNotContain(screen, "Contains");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InGerman_TheFactsAndTheirCaptionsAreGerman_AndNoCaptionTouchesItsValue()
    {
        iConsole.Localization.Localizer localizer = new(
        [
            new iConsole.Localization.ResourceLocalizationSource(new System.Resources.ResourceManager("iConsole.Localization.Resources.Strings", typeof(iConsole.Localization.Localizer).Assembly)),
            new iConsole.Localization.ResourceLocalizationSource(new System.Resources.ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly)),
        ]);
        Assert.IsTrue(localizer.SetLanguage("de"));
        using IDisposable language = iConsole.Localization.UiText.Scope(localizer);

        Rig rig = await OpenAsync(File(mode: Octal644));

        ScreenBuffer screen = Render(rig.Root);
        AssertScreenContains(screen, "Eigenschaften von report.txt");
        AssertScreenContains(screen, "Typ ");
        AssertScreenContains(screen, "Datei");
        AssertScreenContains(screen, "Größe");
        AssertScreenContains(screen, "Rechte ");
        AssertScreenDoesNotContain(screen, "Location");
        AssertScreenDoesNotContain(screen, "Permissions");
    }

    private static readonly FileOrigin Marked = new(3, "https://example.com/page", "https://example.com/report.txt", null, null);

    private static Mock<IFileOriginService> OriginService(FileOrigin? origin)
    {
        Mock<IFileOriginService> service = new();
        FileOrigin? current = origin;
        service.Setup(s => s.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => current);
        service.Setup(s => s.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => current = null)
            .ReturnsAsync(true);
        return service;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AMarkedFile_ShowsWhereItCameFrom_AndFitsTheDialogWhenDrawnTwice()
    {
        Rig rig = await OpenAsync(File(), origin: OriginService(Marked).Object);
        rig.Dialog.OnIdle();

        Render(rig.Root);
        ScreenBuffer screen = Render(rig.Root);
        AssertScreenContains(screen, "Marked");
        AssertScreenContains(screen, "Internet (zone 3)");
        AssertScreenContains(screen, "https://example.com/report.txt");
        AssertScreenContains(screen, "https://example.com/page");
        AssertScreenContains(screen, "Remove mark");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileWithoutAMark_ShowsNoOriginRows_AndHasNothingToRemove()
    {
        Rig rig = await OpenAsync(File(), origin: OriginService(null).Object);

        AssertScreenDoesNotContain(Render(rig.Root), "Marked");
        rig.Dialog.ArmRemoveMark();
        Assert.IsFalse(rig.Dialog.IsRemoveArmed);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFolder_IsNeverAskedForAMark()
    {
        Mock<IFileOriginService> service = OriginService(Marked);
        Rig rig = await OpenAsync(File(folder: true), origin: service.Object);

        Assert.IsNull(rig.Dialog.Origin);
        service.Verify(s => s.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task RemovingTheMark_AsksFirst_ThenRemovesOnY_AndTheRowsGo()
    {
        Mock<IFileOriginService> service = OriginService(Marked);
        Rig rig = await OpenAsync(File(), origin: service.Object);
        rig.Dialog.OnIdle();
        rig.Dialog.ArmRemoveMark();

        StringAssert.Contains(rig.Dialog.Details, "y/n");
        service.Verify(s => s.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        await rig.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Y, 'y'));
        await rig.Dialog.OriginTask;
        rig.Dialog.OnIdle();

        service.Verify(s => s.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.IsNull(rig.Dialog.Origin);
        Assert.IsFalse(rig.Dialog.IsRemoveArmed);
        Assert.IsFalse(rig.Dialog.Details.Contains("Marked"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnswerN_KeepsTheMark_AndTheKeyIsNotTypedIntoABox()
    {
        Mock<IFileOriginService> service = OriginService(Marked);
        Rig rig = await OpenAsync(File(), origin: service.Object);
        string modified = rig.Dialog.ModifiedText;
        rig.Dialog.ArmRemoveMark();

        await rig.Dialog.HandleKeyEventAsync(Key(ConsoleKey.N, 'n'));

        service.Verify(s => s.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.IsNotNull(rig.Dialog.Origin);
        Assert.IsFalse(rig.Dialog.IsRemoveArmed);
        Assert.AreEqual(modified, rig.Dialog.ModifiedText);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedRemoval_IsReported()
    {
        Mock<IFileOriginService> service = OriginService(Marked);
        service.Setup(s => s.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        Rig rig = await OpenAsync(File(), origin: service.Object);
        rig.Dialog.ArmRemoveMark();

        await rig.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Y, 'y'));
        await rig.Dialog.OriginTask;
        rig.Dialog.OnIdle();

        StringAssert.Contains(rig.Dialog.Details, "could not be removed");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ALink_SaysWhereItPoints_AndIsNotMeasured()
    {
        Rig rig = await OpenAsync(File(folder: true, link: "/elsewhere"));

        StringAssert.Contains(rig.Dialog.Details, "Link to a folder");
        StringAssert.Contains(rig.Dialog.Details, "Points to");
        StringAssert.Contains(rig.Dialog.Details, "/elsewhere");
        Assert.IsFalse(rig.Dialog.Details.Contains("Contains"));
        rig.Service.Verify(s => s.MeasureAsync(It.IsAny<string>(), It.IsAny<IProgress<FolderMeasure>?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFolder_ShowsItsTotalOnceMeasured()
    {
        Rig rig = await OpenAsync(File(folder: true));

        StringAssert.Contains(rig.Dialog.Details, "3 files, 2 folders");
        Assert.IsFalse(rig.Dialog.Details.Contains("so far"));
        Assert.AreEqual(4096, rig.Dialog.Measure!.Bytes);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFolderThatCouldNotBeFullyRead_SaysTheTotalIsALowerBound()
    {
        Rig rig = await OpenAsync(File(folder: true), measure: new FolderMeasure(1, 1, 10, 2));

        StringAssert.Contains(rig.Dialog.Details, "at least");
        StringAssert.Contains(rig.Dialog.Details, "2 folders could not be read");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WhileTheFolderIsStillBeingAdded_ItSaysSoSoFar()
    {
        Mock<IFilePropertiesService> service = new();
        service.Setup(s => s.Read(It.IsAny<string>())).Returns(File(folder: true));
        TaskCompletionSource<FolderMeasure> never = new();
        service.Setup(s => s.MeasureAsync(It.IsAny<string>(), It.IsAny<IProgress<FolderMeasure>?>(), It.IsAny<CancellationToken>())).Returns(never.Task);
        PropertiesDialog dialog = new(service.Object, Panels(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme());
        dialog.Load("x");
        await ShowAsync(dialog);

        StringAssert.Contains(dialog.Details, "so far");
        StringAssert.Contains(dialog.Details, "…");

        dialog.Close();
        never.TrySetCanceled();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnEntryThatCannotBeRead_ShowsTheErrorAndNothingElse()
    {
        Rig rig = await OpenAsync(null, new IOException("gone"));

        Assert.IsNull(rig.Dialog.Properties);
        Assert.AreEqual("Error: gone", rig.Dialog.Error);
        Assert.AreEqual(string.Empty, rig.Dialog.Details);
        AssertScreenContains(Render(rig.Root), "Error: gone");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EscapeClosesWithoutWriting()
    {
        Rig rig = await OpenAsync(File());

        await rig.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Escape));

        Assert.IsFalse(rig.Dialog.IsVisible);
        rig.Service.Verify(s => s.Apply(It.IsAny<string>(), It.IsAny<FileAttributes?>(), It.IsAny<UnixFileMode?>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ApplyingNothingChanged_WritesNothingAndCloses()
    {
        Rig rig = await OpenAsync(File(FileAttributes.Archive, UnixFileMode.UserRead | UnixFileMode.UserWrite));

        Assert.IsTrue(rig.Dialog.Apply());

        Assert.IsFalse(rig.Dialog.IsVisible);
        rig.Service.Verify(s => s.Apply(It.IsAny<string>(), It.IsAny<FileAttributes?>(), It.IsAny<UnixFileMode?>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ApplyingFromAnEntryThatCouldNotBeRead_JustCloses()
    {
        Rig rig = await OpenAsync(null, new IOException("gone"));

        Assert.IsTrue(rig.Dialog.Apply());
        Assert.IsFalse(rig.Dialog.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Attributes_OnWindows_AreTickedFromTheFile_AndWrittenWhenChanged()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Rig rig = await OpenAsync(File(FileAttributes.ReadOnly | FileAttributes.Archive));
        Assert.IsTrue(rig.Dialog.IsReadOnlyChecked);
        Assert.IsTrue(rig.Dialog.IsArchiveChecked);
        Assert.IsFalse(rig.Dialog.IsHiddenChecked);
        AssertScreenContains(Render(rig.Root), "Read-only");

        rig.Dialog.IsReadOnlyChecked = false;
        rig.Dialog.IsHiddenChecked = true;
        Assert.IsTrue(rig.Dialog.Apply());

        rig.Service.Verify(s => s.Apply(It.IsAny<string>(), FileAttributes.Hidden | FileAttributes.Archive, null), Times.Once);
        Assert.IsFalse(rig.Dialog.IsVisible);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterApplies_AndADiskRefusalStaysInTheDialogWithTheReason()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Rig rig = await OpenAsync(File());
        rig.Service.Setup(s => s.Apply(It.IsAny<string>(), It.IsAny<FileAttributes?>(), It.IsAny<UnixFileMode?>())).Throws(new UnauthorizedAccessException("denied"));
        rig.Dialog.IsHiddenChecked = true;

        await rig.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));

        Assert.IsTrue(rig.Dialog.IsVisible);
        Assert.AreEqual("Error: denied", rig.Dialog.Error);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Mode_OffWindows_IsShownAsOctal_ValidatedAndWritten()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Rig rig = await OpenAsync(File(mode: UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead));
        Assert.AreEqual("644", rig.Dialog.Mode);
        StringAssert.Contains(rig.Dialog.Details, "rw-r--r--");

        rig.Dialog.Mode = "9z";
        Assert.IsFalse(rig.Dialog.Apply());
        StringAssert.Contains(rig.Dialog.Error, "octal");
        Assert.IsTrue(rig.Dialog.IsVisible);

        rig.Dialog.Mode = "755";
        Assert.IsTrue(rig.Dialog.Apply());
        rig.Service.Verify(s => s.Apply(It.IsAny<string>(), null, It.IsAny<UnixFileMode?>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClosingStopsTheFolderWalk()
    {
        Mock<IFilePropertiesService> service = new();
        service.Setup(s => s.Read(It.IsAny<string>())).Returns(File(folder: true));
        CancellationToken seen = default;
        TaskCompletionSource<FolderMeasure> never = new();
        service.Setup(s => s.MeasureAsync(It.IsAny<string>(), It.IsAny<IProgress<FolderMeasure>?>(), It.IsAny<CancellationToken>()))
            .Callback<string, IProgress<FolderMeasure>?, CancellationToken>((_, _, token) => seen = token)
            .Returns(never.Task);
        PropertiesDialog dialog = new(service.Object, Panels(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme());
        dialog.Load("x");
        await ShowAsync(dialog);
        await WaitUntilAsync(() => seen.CanBeCanceled, "the walk to start");

        dialog.Close();

        Assert.IsTrue(seen.IsCancellationRequested);
        never.TrySetCanceled();
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnASmallTerminal_TheDialogFitsAndStillDraws()
    {
        Size small = new(56, 24);
        Rig rig = await OpenAsync(File(), screen: small);

        Assert.IsTrue(rig.Dialog.ViewSize.Width <= small.Width);
        AssertScreenContains(Render(rig.Root, small), "Properties of report.txt");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AfterAChange_TheLocalPanelsAreReRead_AndOthersAreLeftAlone()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Mock<IContentModel> local = new();
        local.SetupGet(m => m.Url).Returns(new Url(Path.GetTempPath()));
        Mock<IContentModel> other = new();
        other.SetupGet(m => m.Url).Returns(new Url("memdrive://x/"));
        Mock<IFilePropertiesService> service = new();
        service.Setup(s => s.Read(It.IsAny<string>())).Returns(File());
        PropertiesDialog dialog = new(service.Object, Panels(local.Object, other.Object), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme());
        dialog.Load("x");
        await ShowAsync(dialog);
        dialog.IsHiddenChecked = true;

        Assert.IsTrue(dialog.Apply());

        local.Verify(m => m.Refresh(true), Times.Once);
        other.Verify(m => m.Refresh(It.IsAny<bool>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheDatesAreShownForEditing()
    {
        Rig rig = await OpenAsync(File(mode: Octal644));

        Assert.AreEqual("2025-03-05 05:06:07", rig.Dialog.ModifiedText);
        Assert.AreEqual("2025-03-06 05:06:07", rig.Dialog.AccessedText);
        AssertScreenContains(Render(rig.Root), "2025-03-05 05:06:07");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ChangingTheModifiedDate_WritesOnlyThatDate()
    {
        Rig rig = await OpenAsync(File(mode: Octal644));
        rig.Dialog.ModifiedText = "2020-01-02 03:04:05";

        Assert.IsTrue(rig.Dialog.Apply());

        rig.Service.Verify(s => s.SetTimes(It.IsAny<string>(), null, new DateTime(2020, 1, 2, 3, 4, 5), null), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ADateThatIsNotADate_IsRefused_AndNothingIsWritten()
    {
        Rig rig = await OpenAsync(File(mode: Octal644));
        rig.Dialog.AccessedText = "yesterday";
        rig.Dialog.ModifiedText = "2020-01-02 03:04:05";

        Assert.IsFalse(rig.Dialog.Apply());

        StringAssert.StartsWith(rig.Dialog.Error, "Error: a date is yyyy-MM-dd HH:mm:ss");
        rig.Service.Verify(s => s.SetTimes(It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task UnchangedDates_AreNotWritten()
    {
        Rig rig = await OpenAsync(File(mode: Octal644));

        Assert.IsTrue(rig.Dialog.Apply());

        rig.Service.Verify(s => s.SetTimes(It.IsAny<string>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheColourAndTheTagsAreShown()
    {
        Mock<IFilePropertiesService> service = new();
        service.Setup(s => s.Read(It.IsAny<string>())).Returns(File(mode: Octal644));
        Mock<IFileLabelService> labels = new();
        labels.Setup(l => l.Get(It.IsAny<string>())).Returns(new FileLabel(LabelColour.Red, ["invoice", "2026"]));
        PropertiesDialog dialog = new(service.Object, Panels(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme(), labels.Object);
        dialog.Load(Path.Combine(Path.GetTempPath(), "dir", "report.txt"));
        Control root = await ShowAsync(dialog);
        dialog.OnIdle();

        ScreenBuffer screen = Render(root);
        AssertScreenContains(screen, "Colour      red");
        AssertScreenContains(screen, "Tags        invoice, 2026");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileWithNoLabel_SaysNoneForBoth()
    {
        Mock<IFilePropertiesService> service = new();
        service.Setup(s => s.Read(It.IsAny<string>())).Returns(File(mode: Octal644));
        Mock<IFileLabelService> labels = new();
        labels.Setup(l => l.Get(It.IsAny<string>())).Returns(FileLabel.None);
        PropertiesDialog dialog = new(service.Object, Panels(), Mock.Of<IBeepService>(), Mock.Of<IDateTimeProviderService>(), TestTheme(), labels.Object);
        dialog.Load(Path.Combine(Path.GetTempPath(), "dir", "report.txt"));
        Control root = await ShowAsync(dialog);
        dialog.OnIdle();

        ScreenBuffer screen = Render(root);
        AssertScreenContains(screen, "Colour      none");
        AssertScreenContains(screen, "Tags        none");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InGerman_TheRemoveMarkButtonShowsItsWholeCaption()
    {
        iConsole.Localization.Localizer localizer = new([new iConsole.Localization.ResourceLocalizationSource(new System.Resources.ResourceManager("iTerminal.Application.Localization.Resources.AppStrings", typeof(iTerminal.Application.Hosting.ApplicationInfo).Assembly))]);
        Assert.IsTrue(localizer.SetLanguage("de"));
        using IDisposable language = iConsole.Localization.UiText.Scope(localizer);
        Size screen = new(80, 30);
        Rig rig = await OpenAsync(File(), origin: OriginService(Marked).Object, screen: screen);
        rig.Dialog.OnIdle();

        Render(rig.Root, screen);
        ScreenBuffer drawn = Render(rig.Root, screen);

        AssertScreenContains(drawn, "Markierung entfernen");
    }
}