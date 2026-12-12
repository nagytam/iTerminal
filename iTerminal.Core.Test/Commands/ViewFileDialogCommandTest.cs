using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Dialogs.Viewers;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Factories;
using iTerminal.Presentation.Controls.Contents;
using iTerminal.Presentation.Commands;
using iTerminal.Application.Services;
using iTerminal.Application.Formats.Certificates;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Interfaces;
using iTerminal.Application.Formats.Csv;
using iTerminal.Application.Formats.Json;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Commands;
using iTerminal.Core.Model;
using iTerminal.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Serilog;

namespace iTerminal.Core.Test.Commands;

[TestClass]
public class ViewFileDialogCommandTest
{
    private static FileViewerDialog CreateDialog(IThemeService themeService)
    {
        return new FileViewerDialog(
            contentModelService: Mock.Of<IContentModelService>(),
            fileToTextConverterService: Mock.Of<IFileToTextConverterService>(),
            beepService: Mock.Of<IBeepService>(),
            dateTimeProviderService: new DateTimeProviderService(),
            themeService: themeService);
    }

    private static IThemeService CreateThemeService()
    {
        var mock = new Mock<IThemeService>();
        mock.Setup(m => m.CurrentColorScheme).Returns(new ColorScheme());
        return mock.Object;
    }

    // ── constructor ──────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void Constructor_SetsF3Key()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);
        var contentModelService = Mock.Of<IContentModelService>();

        var command = new ViewFileDialogCommand(dialog, contentModelService);

        Assert.IsNotNull(command.Key);
        Assert.AreEqual(ConsoleKey.F3, command.Key!.ConsoleKey);
        Assert.IsFalse(command.Key.Shift);
        Assert.IsFalse(command.Key.Alt);
        Assert.IsFalse(command.Key.Control);
    }

    // ── CanExecute ───────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsTextFile_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/readme.txt");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsJson_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/config.json");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ExecuteAsync_WhenFocusedFileIsLocalHtml_OpensItInTheWebBrowser()
    {
        var themeService = CreateThemeService();
        var path = Path.Combine(Path.GetTempPath(), "iterminal-f3-" + Guid.NewGuid().ToString("N") + ".html");
        File.WriteAllText(path, "<html><body>Hi</body></html>");
        try
        {
            var fileUrl = new Url(path);
            var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
            contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
            contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var contentModelService = new Mock<IContentModelService>();
            contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
            contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

            var store = new iTerminal.Application.Services.Web.WebBrowserStore(new Mock<ISettingsService>().Object);
            var webBrowser = new iTerminal.Presentation.Dialogs.Web.WebBrowserDialog(
                new iTerminal.Core.Test.Model.Web.FakeWebFetcher(), store, iTerminal.Core.Test.Helper.UiTestHelper.TestTheme());
            var command = new ViewFileDialogCommand(CreateDialog(themeService), contentModelService.Object, webBrowserDialog: webBrowser);

            await command.ExecuteAsync(null);

            Assert.AreEqual(iTerminal.Presentation.Model.Web.WebAddress.FileUrl(path), webBrowser.StartAddress);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsHtml_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/index.html");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsPdf_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/document.pdf");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsPng_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/image.png");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsMp3_ReturnsFalse()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/song.mp3");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsFalse(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsJpeg_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/photo.jpeg");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsBmp_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/image.bmp");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsJpg_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/photo.jpg");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsGif_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/anim.gif");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsWebp_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/image.webp");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsTiff_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/scan.tiff");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsTrue(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileUrlIsEmpty_ReturnsFalse()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(new Url(string.Empty));

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsFalse(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedModelIsNull_ReturnsFalse()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/readme.txt");

        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns((IContentModel?)null);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsFalse(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFileDoesNotExistInModel_ReturnsFalse()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var fileUrl = new Url("file:///tmp/readme.txt");
        var entry = new Mock<IEntry>();
        entry.Setup(e => e.Url).Returns(fileUrl);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.GetFocusedEntry()).Returns(entry.Object);
        contentModel.Setup(m => m.ExistsFile(fileUrl)).Returns(false);
        contentModel.Setup(m => m.ExistsFileAsync(fileUrl, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);

        var command = new ViewFileDialogCommand(dialog, contentModelService.Object);

        Assert.IsFalse(command.CanExecute());
    }

    // ── ExecuteAsync ─────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public async Task ExecuteAsync_WhenContentModelServiceIsNull_DoesNotThrow()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var command = new ViewFileDialogCommand(dialog, contentModelService: null!);

        // No Control attached — must not throw.
        await command.ExecuteAsync(null);
    }

    // ── Music files ──────────────────────────────────────────────────────────

    private static iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog CreateMusicDialog(IThemeService themeService)
    {
        return new iTerminal.Presentation.Dialogs.Music.MusicFileViewerDialog(
            player: Mock.Of<iTerminal.Application.Services.Music.IMusicPlayerService>(),
            deviceService: Mock.Of<iTerminal.Application.Services.Music.IAudioDeviceService>(),
            metadataService: new iTerminal.Infrastructure.Services.Music.MusicMetadataService(),
            beepService: Mock.Of<iConsole.Services.IBeepService>(),
            dateTimeProviderService: Mock.Of<iConsole.Services.IDateTimeProviderService>(),
            themeService: themeService);
    }

    /// <summary>Wires up a focused model whose selected file is <paramref name="path"/>, which must exist on disk.</summary>
    private static IContentModelService CreateServiceForFile(string path)
    {
        var fileUrl = new Url($"file://{path}");
        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.Setup(m => m.ExistsFile(It.IsAny<Url>())).Returns(true);
        contentModel.Setup(m => m.ExistsFileAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(fileUrl);
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);
        return contentModelService.Object;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenFocusedFileIsMp3AndTheMusicViewerIsAvailable_ReturnsTrue()
    {
        var themeService = CreateThemeService();
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.mp3");
        File.WriteAllBytes(path, new byte[64]);

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                musicFileViewerDialog: CreateMusicDialog(themeService));

            Assert.IsTrue(command.CanExecute(), "F3 must open an audio file when the music viewer is wired up.");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void CanExecute_WhenTheAudioFileIsNotLocal_StaysFalse()
    {
        var themeService = CreateThemeService();

        // Nothing at this path: the player decodes from disk, so a remote track has nothing to open.
        var command = new ViewFileDialogCommand(
            CreateDialog(themeService),
            CreateServiceForFile(Path.Combine(Path.GetTempPath(), $"MissingTrack_{Guid.NewGuid():N}.mp3")),
            solutionDialogFactory: null,
            musicFileViewerDialog: CreateMusicDialog(themeService));

        Assert.IsFalse(command.CanExecute());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExecuteAsync_WithAnAudioFile_PointsTheMusicViewerAtIt()
    {
        var themeService = CreateThemeService();
        var musicDialog = CreateMusicDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.mp3");
        File.WriteAllBytes(path, new byte[64]);

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                musicFileViewerDialog: musicDialog);

            // Control is null here, so the dialog is not actually shown — the routing decision is what matters.
            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, musicDialog.FilePath);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExecuteAsync_WithAnXmlFile_PointsTheXmlViewerAtIt()
    {
        var themeService = CreateThemeService();
        var xmlDialog = new XmlViewerDialog(
            Mock.Of<IContentModelService>(),
            Mock.Of<IFileToTextConverterService>(),
            new iTerminal.Application.Formats.Xml.XmlDocumentParser(),
            new iTerminal.Application.Formats.Xml.XmlTreeBuilder(), new iTerminal.Application.Formats.Xml.XmlQueryRunner(), new iTerminal.Application.Formats.Xml.XmlValidator(),
            Mock.Of<IBeepService>(),
            new DateTimeProviderService(),
            themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, "<root/>");

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                xmlViewerDialog: xmlDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, xmlDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExecuteAsync_WithAJsonFile_PointsTheJsonViewerAtIt()
    {
        var themeService = CreateThemeService();
        var jsonDialog = new JsonViewerDialog(
            Mock.Of<IContentModelService>(),
            Mock.Of<IFileToTextConverterService>(),
            new iTerminal.Application.Formats.Json.JsonValidator(),
            new iTerminal.Application.Formats.Json.JsonTreeBuilder(),
            themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{}");

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                jsonViewerDialog: jsonDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, jsonDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow(".csv")]
    [DataRow(".tsv")]
    public void ExecuteAsync_WithACsvOrTsvFile_PointsTheCsvViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var csvDialog = new CsvViewerDialog(
            Mock.Of<IContentModelService>(),
            Mock.Of<IFileToTextConverterService>(),
            new iTerminal.Application.Formats.Csv.CsvDocumentParser(),
            new iTerminal.Application.Formats.Csv.TableExporter(),
            Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(),
            themeService,
            Mock.Of<IPromptService>());
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        File.WriteAllText(path, "a,b\n1,2\n");

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                csvViewerDialog: csvDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, csvDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithALocalDatabaseFile_PointsTheSqliteViewerAtIt()
    {
        var themeService = CreateThemeService();
        var sqliteDialog = new iTerminal.Presentation.Dialogs.Viewers.SqliteViewerDialog(
            Mock.Of<iTerminal.Application.Formats.Sqlite.ISqliteDatabaseReader>(),
            new iTerminal.Application.Formats.Sqlite.SqlQueryArrayFactory(),
            Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(),
            themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.db");
        File.WriteAllBytes(path, "SQLite format 3\0"u8.ToArray());

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                sqliteViewerDialog: sqliteDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, sqliteDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithADbFileThatIsNotSqlite_UsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var sqliteDialog = new iTerminal.Presentation.Dialogs.Viewers.SqliteViewerDialog(
            Mock.Of<iTerminal.Application.Formats.Sqlite.ISqliteDatabaseReader>(),
            new iTerminal.Application.Formats.Sqlite.SqlQueryArrayFactory(),
            Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(),
            themeService);
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.db");
        File.WriteAllText(path, "Thumbs database, not SQLite");

        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                sqliteViewerDialog: sqliteDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(sqliteDialog.Url, "a .db file without the SQLite header is not handed to the SQLite viewer");
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithADatabaseThatIsNotLocal_LeavesTheSqliteViewerAloneAndUsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var sqliteDialog = new iTerminal.Presentation.Dialogs.Viewers.SqliteViewerDialog(
            Mock.Of<iTerminal.Application.Formats.Sqlite.ISqliteDatabaseReader>(),
            new iTerminal.Application.Formats.Sqlite.SqlQueryArrayFactory(),
            Mock.Of<IBeepService>(),
            Mock.Of<IDateTimeProviderService>(),
            themeService);
        var fileViewer = CreateDialog(themeService);
        // The file does not exist on this machine, which is how a remote path looks to the command.
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.db");

        var command = new ViewFileDialogCommand(
            fileViewer,
            CreateServiceForFile(path),
            solutionDialogFactory: null,
            sqliteViewerDialog: sqliteDialog);

        command.ExecuteAsync(null).GetAwaiter().GetResult();

        Assert.IsNull(sqliteDialog.Url, "a remote database is not handed to the SQLite viewer");
        Assert.AreEqual(path, fileViewer.Url?.Path);
    }

    private static iTerminal.Presentation.Dialogs.Viewers.ParquetViewerDialog CreateParquetDialog(IThemeService themeService) =>
        new(Mock.Of<iTerminal.Application.Formats.Parquet.IParquetFileReader>(), Mock.Of<iConsole.Services.IBeepService>(), Mock.Of<iConsole.Services.IDateTimeProviderService>(), themeService);

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(".parquet")]
    [DataRow(".parq")]
    public void ExecuteAsync_WithALocalParquetFile_PointsTheParquetViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var parquetDialog = CreateParquetDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, [.. iTerminal.Application.Formats.Parquet.ParquetFileTypes.Signature, 0, 0, 0, 0]);

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                parquetViewerDialog: parquetDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, parquetDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAParquetNameThatIsNotParquet_UsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var parquetDialog = CreateParquetDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.parquet");
        File.WriteAllText(path, "name,value\na,1\n");

        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                parquetViewerDialog: parquetDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(parquetDialog.Url, "a file without the PAR1 magic is not handed to the Parquet viewer");
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static iTerminal.Presentation.Dialogs.Viewers.HdfViewerDialog CreateHdfDialog(IThemeService themeService) =>
        new(Mock.Of<iTerminal.Application.Formats.Hdf.IHdfFileReader>(), new iTerminal.Application.Formats.Hdf.HdfGridArrayFactory(), Mock.Of<iConsole.Services.IBeepService>(), Mock.Of<iConsole.Services.IDateTimeProviderService>(), themeService);

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAHarFile_PointsTheHarViewerAtIt()
    {
        var themeService = CreateThemeService();
        var harDialog = new iTerminal.Presentation.Dialogs.Viewers.HarViewerDialog(Mock.Of<IContentModelService>(), Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.Har.HarDocumentParser(), new iTerminal.Application.Formats.Har.HarEntryDetailsBuilder(), themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.har");
        File.WriteAllText(path, """{"log":{"entries":[]}}""");

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                harViewerDialog: harDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, harDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAHarFileAndNoHarViewer_UsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.har");
        File.WriteAllText(path, """{"log":{"entries":[]}}""");

        try
        {
            var command = new ViewFileDialogCommand(fileViewer, CreateServiceForFile(path));

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, fileViewer.Url?.Path, "without a HAR viewer the file is read as text, as before");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(".h5")]
    [DataRow(".hdf5")]
    [DataRow(".hdf")]
    [DataRow(".he5")]
    public void ExecuteAsync_WithALocalHdf5File_PointsTheHdfViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var hdfDialog = CreateHdfDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, [.. iTerminal.Application.Formats.Hdf.HdfFileTypes.Signature, 0, 0, 0, 0]);

        try
        {
            var command = new ViewFileDialogCommand(
                CreateDialog(themeService),
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                hdfViewerDialog: hdfDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, hdfDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAnHdfFileThatIsNotHdf5_UsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var hdfDialog = CreateHdfDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.hdf");
        // HDF4 starts 0x0E 0x03 0x13 0x01 and is a different format.
        File.WriteAllBytes(path, [0x0E, 0x03, 0x13, 0x01, 0, 0, 0, 0, 0, 0, 0, 0]);

        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                hdfViewerDialog: hdfDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(hdfDialog.Url, "an HDF4 file is not handed to the HDF5 viewer");
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAZeroByteH5File_UsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var hdfDialog = CreateHdfDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.h5");
        File.WriteAllBytes(path, []);

        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                hdfViewerDialog: hdfDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(hdfDialog.Url);
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAnHdf5FileThatIsNotLocal_LeavesTheHdfViewerAloneAndUsesTheGenericViewer()
    {
        var themeService = CreateThemeService();
        var hdfDialog = CreateHdfDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        // The file does not exist on this machine, which is how a remote path looks to the command.
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.h5");

        var command = new ViewFileDialogCommand(
            fileViewer,
            CreateServiceForFile(path),
            solutionDialogFactory: null,
            hdfViewerDialog: hdfDialog);

        command.ExecuteAsync(null).GetAwaiter().GetResult();

        Assert.IsNull(hdfDialog.Url, "a remote file is not handed to the HDF5 viewer");
        Assert.AreEqual(path, fileViewer.Url?.Path);
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(".xps")]
    [DataRow(".oxps")]
    [DataRow(".XPS")]
    public void ExecuteAsync_WithAnXpsPackage_PointsTheXpsViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var xpsDialog = new iTerminal.Presentation.Dialogs.Viewers.XpsViewerDialog(Mock.Of<IContentModelService>(), new iTerminal.Application.Formats.Xps.XpsDocumentReader(), themeService);
        var fileViewer = CreateDialog(themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        File.WriteAllBytes(path, [0x50, 0x4B, 0x03, 0x04]);

        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                xpsViewerDialog: xpsDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, xpsDialog.Url?.Path);
            Assert.IsNull(fileViewer.Url, "an XPS package is not handed to the generic viewer");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithACertificateFile_OpensTheCertificateViewerAndNotTheTextViewer()
    {
        var themeService = CreateThemeService();
        var certificateDialog = CreateCertificateDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var control = new Mock<IControl>();
        var path = WriteCertificateFile(".pem");

        try
        {
            var command = new ViewFileDialogCommand(fileViewer, CreateServiceForFile(path), certificateViewerDialog: certificateDialog) { Control = control.Object };

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, certificateDialog.Url?.Path);
            Assert.AreEqual(string.Empty, certificateDialog.Status, "the command does not read the file; the viewer does once it is shown");
            Assert.IsNull(fileViewer.Url, "a certificate file is not handed to the text viewer");
            control.Verify(c => c.ShowDialogAsync(certificateDialog, It.IsAny<IControl?>()), Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WhenTheCertificateViewerFallsBack_OpensTheTextViewerOnTheSameScreen()
    {
        var themeService = CreateThemeService();
        var certificateDialog = CreateCertificateDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var control = new Mock<IControl>();
        var path = WriteCertificateFile(".der");

        try
        {
            var command = new ViewFileDialogCommand(fileViewer, CreateServiceForFile(path), certificateViewerDialog: certificateDialog) { Control = control.Object };
            command.ExecuteAsync(null).GetAwaiter().GetResult();

            certificateDialog.OnFallback!().GetAwaiter().GetResult();

            Assert.AreEqual(path, fileViewer.Url?.Path, "the fallback shows the file as text");
            control.Verify(c => c.ShowDialogAsync(fileViewer, It.IsAny<IControl?>()), Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithACertificateFileAndNoScreen_GoesToTheTextViewer()
    {
        var themeService = CreateThemeService();
        var certificateDialog = CreateCertificateDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var path = WriteCertificateFile(".cer");

        try
        {
            var command = new ViewFileDialogCommand(fileViewer, CreateServiceForFile(path), certificateViewerDialog: certificateDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(certificateDialog.Url, "without a screen the certificate viewer is never started");
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithARemoteCertificateFile_GoesToTheTextViewer()
    {
        var themeService = CreateThemeService();
        var certificateDialog = CreateCertificateDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var control = new Mock<IControl>();
        var contentModelService = new Mock<IContentModelService>();
        contentModelService.Setup(s => s.FocusedFileUrl).Returns(new Url("ftp://example.test/cert.pem"));
        contentModelService.Setup(s => s.GetFocusedModel()).Returns(Mock.Of<IContentModel>());

        var command = new ViewFileDialogCommand(fileViewer, contentModelService.Object, certificateViewerDialog: certificateDialog) { Control = control.Object };
        command.ExecuteAsync(null).GetAwaiter().GetResult();

        Assert.IsNull(certificateDialog.Url, "a remote certificate is not read by the viewer in this change");
        Assert.IsNotNull(fileViewer.Url);
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(".txt")]
    [DataRow(".pfx")]
    public void ExecuteAsync_WithANonCertificateExtension_NeverReachesTheCertificateViewer(string extension)
    {
        var themeService = CreateThemeService();
        var certificateDialog = CreateCertificateDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        var control = new Mock<IControl>();
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        File.WriteAllText(path, "not a certificate");

        try
        {
            var command = new ViewFileDialogCommand(fileViewer, CreateServiceForFile(path), certificateViewerDialog: certificateDialog) { Control = control.Object };

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.IsNull(certificateDialog.Url);
            Assert.AreEqual(path, fileViewer.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static iTerminal.Presentation.Dialogs.Viewers.CertificateViewerDialog CreateCertificateDialog(IThemeService themeService) =>
        new(themeService, Mock.Of<INotificationService>(), new iTerminal.Application.Formats.Certificates.CertificateReader());

    /// <summary>A temp file holding a generated self-signed certificate, PEM or DER by the extension.</summary>
    private static string WriteCertificateFile(string extension)
    {
        using var certificate = iConsole.Test.Core.Certificates.TestCertificates.SelfSignedRsa("route.test");
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");
        if (extension == ".der")
        {
            File.WriteAllBytes(path, certificate.RawData);
        }
        else
        {
            File.WriteAllText(path, certificate.ExportCertificatePem());
        }

        return path;
    }

    private static iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog CreateExecutableDialog(IThemeService themeService) =>
        new(Mock.Of<iTerminal.Application.Formats.Executables.IExecutableAnalyzer>(), new iTerminal.Application.Formats.Services.Disassembly.ExecutableDisassembler(), themeService);

    private static (iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog Executable, FileViewerDialog Viewer) RunExecutableRoute(string path, byte[] content)
    {
        var themeService = CreateThemeService();
        var executableDialog = CreateExecutableDialog(themeService);
        var fileViewer = CreateDialog(themeService);
        File.WriteAllBytes(path, content);
        try
        {
            var command = new ViewFileDialogCommand(
                fileViewer,
                CreateServiceForFile(path),
                solutionDialogFactory: null,
                executableAnalysisDialog: executableDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();
        }
        finally
        {
            File.Delete(path);
        }

        return (executableDialog, fileViewer);
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow(".exe", new byte[] { 0x4D, 0x5A, 0x90, 0, 0, 0, 0, 0 })]
    [DataRow(".dll", new byte[] { 0x4D, 0x5A, 0x90, 0, 0, 0, 0, 0 })]
    [DataRow(".so", new byte[] { 0x7F, 0x45, 0x4C, 0x46, 2, 1, 1, 0 })]
    [DataRow("", new byte[] { 0x7F, 0x45, 0x4C, 0x46, 2, 1, 1, 0 })]
    [DataRow(".dylib", new byte[] { 0xCF, 0xFA, 0xED, 0xFE, 0, 0, 0, 0 })]
    public void ExecuteAsync_WithALocalExecutable_PointsTheAnalysisViewAtIt(string extension, byte[] content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}{extension}");

        var (executable, viewer) = RunExecutableRoute(path, content);

        Assert.AreEqual(path, executable.Url?.Path);
        Assert.IsNull(viewer.Url, "an executable is not handed to the generic viewer");
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithAnExeThatIsAScript_UsesTheGenericViewer()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.exe");

        var (executable, viewer) = RunExecutableRoute(path, "@echo off"u8.ToArray());

        Assert.IsNull(executable.Url, "the magic bytes decide, not the ending");
        Assert.AreEqual(path, viewer.Url?.Path);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithATruncatedExecutable_StillOpensTheAnalysisViewSoItCanSayWhy()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.exe");

        var (executable, _) = RunExecutableRoute(path, [0x4D, 0x5A]);

        Assert.AreEqual(path, executable.Url?.Path);
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithATextFile_NeverProbesTheAnalysisView()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.txt");

        var (executable, viewer) = RunExecutableRoute(path, [0x4D, 0x5A, 0, 0]);

        Assert.IsNull(executable.Url);
        Assert.AreEqual(path, viewer.Url?.Path);
    }

    // ── ContentBrowser integration ───────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void ContentBrowser_WithFileViewerDialog_RegistersViewFileDialogCommand()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var contentModelService = new Mock<IContentModelService>(MockBehavior.Loose);
        var taskManager = new Mock<TaskManager>();
        var terminalModel = new TerminalModel(taskManager.Object, contentModelService.Object);

        var browser = new ContentBrowser(LenientDialogCommands.Factory(), name: "TestBrowser", contentModelService: contentModelService.Object, terminalModel: terminalModel, taskManager: taskManager.Object, themeService: themeService, fileViewerDialog: dialog);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.SetupProperty(m => m.ScrollPosition, new Position(0, 0));
        contentModel.SetupProperty(m => m.CursorPosition, new Position(0, 0));
        contentModel.SetupProperty(m => m.ViewSize, new iConsole.Data.Size(0, 0));
        contentModel.SetupProperty(m => m.ContentBrowser, null!);
        browser.ContentModel = contentModel.Object;

        browser.OnInitializeCommands();

        var hasCommand = browser.Commands.Any(c => c is ViewFileDialogCommand);
        Assert.IsTrue(hasCommand, "ContentBrowser should register ViewFileDialogCommand when a FileViewerDialog is supplied.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ContentBrowser_WithoutFileViewerDialog_DoesNotRegisterViewFileDialogCommand()
    {
        var themeService = CreateThemeService();

        var contentModelService = new Mock<IContentModelService>(MockBehavior.Loose);
        var taskManager = new Mock<TaskManager>();
        var terminalModel = new TerminalModel(taskManager.Object, contentModelService.Object);

        var browser = new ContentBrowser(LenientDialogCommands.Factory(), name: "TestBrowser", contentModelService: contentModelService.Object, terminalModel: terminalModel, taskManager: taskManager.Object, themeService: themeService);

        var contentModel = new Mock<IContentModel>(MockBehavior.Loose);
        contentModel.SetupProperty(m => m.ScrollPosition, new Position(0, 0));
        contentModel.SetupProperty(m => m.CursorPosition, new Position(0, 0));
        contentModel.SetupProperty(m => m.ViewSize, new iConsole.Data.Size(0, 0));
        contentModel.SetupProperty(m => m.ContentBrowser, null!);
        browser.ContentModel = contentModel.Object;

        browser.OnInitializeCommands();

        var hasCommand = browser.Commands.Any(c => c is ViewFileDialogCommand);
        Assert.IsFalse(hasCommand, "ContentBrowser should NOT register ViewFileDialogCommand when no FileViewerDialog is supplied.");
    }

    // ── FilePanelFactory integration ─────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void FilePanelFactory_WithFileViewerDialog_CreatesFilePanel()
    {
        var themeService = CreateThemeService();
        var dialog = CreateDialog(themeService);

        var taskManager = new Mock<TaskManager>();
        var contentModelService = new Mock<IContentModelService>(MockBehavior.Loose);
        var terminalModel = new TerminalModel(taskManager.Object, contentModelService.Object);
        var memoryCacheService = new Mock<IMemoryCacheService>();
        var settingsService = new Mock<ISettingsService>();
        var logger = Mock.Of<ILogger>();

        var factory = new FilePanelFactory(LenientDialogCommands.Factory(), taskManager.Object, contentModelService.Object, terminalModel, memoryCacheService.Object, settingsService.Object, logger, themeService, fileViewerDialog: dialog);

        var panel = factory.Create("PanelWithViewerDialog");

        Assert.IsNotNull(panel);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void FilePanelFactory_WithoutFileViewerDialog_CreatesFilePanel()
    {
        var themeService = CreateThemeService();

        var taskManager = new Mock<TaskManager>();
        var contentModelService = new Mock<IContentModelService>(MockBehavior.Loose);
        var terminalModel = new TerminalModel(taskManager.Object, contentModelService.Object);
        var memoryCacheService = new Mock<IMemoryCacheService>();
        var settingsService = new Mock<ISettingsService>();
        var logger = Mock.Of<ILogger>();

        var factory = new FilePanelFactory(LenientDialogCommands.Factory(), taskManager.Object, contentModelService.Object, terminalModel, memoryCacheService.Object, settingsService.Object, logger, themeService);

        var panel = factory.Create("PanelWithoutViewerDialog");

        Assert.IsNotNull(panel);
    }

    // ── Markdown, YAML, TOML and dBase ──────────────────────────────────────

    [TestMethod]
    [Timeout(60_000)]
    [DataRow("md")]
    [DataRow("markdown")]
    public void ExecuteAsync_WithAMarkdownFile_PointsTheMarkdownViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var markdownDialog = new iTerminal.Presentation.Dialogs.Viewers.MarkdownViewerDialog(Mock.Of<IContentModelService>(), Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.Markdown.MarkdownParser(), themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.{extension}");
        File.WriteAllText(path, "# Title\n");

        try
        {
            var command = new ViewFileDialogCommand(CreateDialog(themeService), CreateServiceForFile(path), markdownViewerDialog: markdownDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, markdownDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    [DataRow("yaml")]
    [DataRow("yml")]
    public void ExecuteAsync_WithAYamlFile_PointsTheYamlViewerAtIt(string extension)
    {
        var themeService = CreateThemeService();
        var yamlDialog = new iTerminal.Presentation.Dialogs.Viewers.YamlViewerDialog(Mock.Of<IContentModelService>(), Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.StructuredDocumentParser(), new iTerminal.Application.Formats.Json.JsonTreeBuilder(), themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.{extension}");
        File.WriteAllText(path, "a: 1\n");

        try
        {
            var command = new ViewFileDialogCommand(CreateDialog(themeService), CreateServiceForFile(path), yamlViewerDialog: yamlDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, yamlDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithATomlFile_PointsTheTomlViewerAtIt()
    {
        var themeService = CreateThemeService();
        var tomlDialog = new iTerminal.Presentation.Dialogs.Viewers.TomlViewerDialog(Mock.Of<IContentModelService>(), Mock.Of<IFileToTextConverterService>(), new iTerminal.Application.Formats.StructuredDocumentParser(), new iTerminal.Application.Formats.Json.JsonTreeBuilder(), themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.toml");
        File.WriteAllText(path, "a = 1\n");

        try
        {
            var command = new ViewFileDialogCommand(CreateDialog(themeService), CreateServiceForFile(path), tomlViewerDialog: tomlDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, tomlDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    [Timeout(60_000)]
    public void ExecuteAsync_WithADbfFile_PointsTheDbfViewerAtIt()
    {
        var themeService = CreateThemeService();
        var dbfDialog = new iTerminal.Presentation.Dialogs.Viewers.DbfViewerDialog(Mock.Of<IContentModelService>(), Mock.Of<iTerminal.Application.Formats.Dbf.IDbfDocumentParser>(), themeService);
        var path = Path.Combine(Path.GetTempPath(), $"ViewCommandTest_{Guid.NewGuid():N}.dbf");
        File.WriteAllBytes(path, new byte[64]);

        try
        {
            var command = new ViewFileDialogCommand(CreateDialog(themeService), CreateServiceForFile(path), dbfViewerDialog: dbfDialog);

            command.ExecuteAsync(null).GetAwaiter().GetResult();

            Assert.AreEqual(path, dbfDialog.Url?.Path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
