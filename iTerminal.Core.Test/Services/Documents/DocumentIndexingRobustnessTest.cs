using System.IO.Compression;
using System.Text;
using iTerminal.Application.Documents;
using iTerminal.Domain.Data;
using iTerminal.Domain.Data.Documents;
using iTerminal.Infrastructure.Data;
using iTerminal.Infrastructure.Documents;
using iTerminal.Infrastructure.Documents.Extractors;
using iTerminal.Infrastructure.Services;
using iTerminal.Infrastructure.Services.Documents;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace iTerminal.Core.Test.Services.Documents;

[TestClass]
public class DocumentIndexingRobustnessTest
{
    private string _root = string.Empty;
    private string _folder = string.Empty;
    private Factory _factory = null!;
    private SettingsService _settings = null!;

    private sealed class Factory(string databasePath) : IDbContextFactory<iTerminalDbContext>
    {
        private readonly DbContextOptions<iTerminalDbContext> _options =
            new DbContextOptionsBuilder<iTerminalDbContext>().UseSqlite($"Data Source={databasePath}").Options;

        public iTerminalDbContext CreateDbContext() => new(_options);
    }

    private sealed class FakeOcr : IOcrEngine
    {
        public bool IsAvailable { get; set; }

        public string DisplayName => "fake OCR";

        public int Calls { get; private set; }

        public string Recognize(string imagePath, CancellationToken cancellationToken = default)
        {
            Calls++;
            return "scanned receipt";
        }
    }

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "DocRobust_" + Guid.NewGuid().ToString("N")[..8]);
        _folder = Path.Combine(_root, "Documents");
        Directory.CreateDirectory(_folder);
        _factory = new Factory(Path.Combine(_root, "documents.sqlite"));
        _settings = new SettingsService();
        _settings.Set(Settings.DocumentsFolder, _folder);
    }

    [TestCleanup]
    public void Cleanup()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    private DocumentLibraryService CreateService(IOcrEngine? ocr = null) => new(_factory, _settings, ocr);

    private string Write(string relativePath, string content)
    {
        string path = Path.Combine(_folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ACaseOnlyRenameWithNewText_DoesNotBreakLaterScans()
    {
        string lower = Write("notes.txt", "first");
        DocumentLibraryService service = CreateService();
        await service.RefreshAsync();

        File.Delete(lower);
        Write("Notes.txt", "second version");
        await service.RefreshAsync();
        Write("other.txt", "third");

        Assert.AreEqual(2, await service.RefreshAsync());
        Assert.AreEqual(1, (await service.SearchAsync("second")).Count);
        Assert.AreEqual(0, (await service.SearchAsync("first")).Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SearchAsync_TakesOneWordFromTheNameAndAnotherFromTheText()
    {
        Write("invoice.txt", "Payable to Acme by Friday.");
        Write("letter.txt", "Dear Acme.");
        DocumentLibraryService service = CreateService();
        await service.RefreshAsync();

        IReadOnlyList<DocumentSearchHit> hits = await service.SearchAsync("invoice acme");

        Assert.AreEqual("invoice.txt", hits.Single().Entry.FileName);
        StringAssert.Contains(hits[0].Snippet, "Acme");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SearchAsync_IgnoresAccentsInNames()
    {
        Write("résumé.txt", "text");
        Write("cafe\u0301.txt", "text");
        DocumentLibraryService service = CreateService();
        await service.RefreshAsync();

        Assert.AreEqual(DocumentSearchMatch.Name, (await service.SearchAsync("resume")).Single().Match);
        Assert.AreEqual(DocumentSearchMatch.Name, (await service.SearchAsync("café")).Single().Match);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnIndexOfTheEarlierShape_IsRebuiltFromTheStoredText()
    {
        Write("report.txt", "The turbine passed inspection.");
        await CreateService().RefreshAsync();
        using (iTerminalDbContext context = _factory.CreateDbContext())
        {
            context.Database.ExecuteSqlRaw("DROP TABLE DocumentSearch;");
            context.Database.ExecuteSqlRaw("DROP TABLE DocumentSearchKeys;");
            context.Database.ExecuteSqlRaw("CREATE VIRTUAL TABLE DocumentSearch USING fts5(Path UNINDEXED, Text);");
            context.Database.ExecuteSqlRaw("INSERT INTO DocumentSearch(Path, Text) VALUES ('stale', 'stale');");
        }

        DocumentLibraryService service = CreateService();

        Assert.AreEqual("report.txt", (await service.SearchAsync("report turbine")).Single().Entry.FileName);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MovingTheDocumentsFolderUp_UpdatesTheRelativeFolder()
    {
        Write(Path.Combine("plans", "a.txt"), "text");
        _settings.Set(Settings.DocumentsFolder, Path.Combine(_folder, "plans"));
        DocumentLibraryService service = CreateService();
        await service.RefreshAsync();

        _settings.Set(Settings.DocumentsFolder, _folder);
        await service.RefreshAsync();

        Assert.AreEqual("plans", service.Entries.Single().RelativeFolder);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TurningOcrOn_ReadsAnUnchangedImageOnce()
    {
        File.WriteAllBytes(Path.Combine(_folder, "scan.png"), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        FakeOcr ocr = new();
        DocumentLibraryService service = CreateService(ocr);
        await service.RefreshAsync();

        ocr.IsAvailable = true;
        await service.RefreshAsync();
        await service.RefreshAsync();

        Assert.AreEqual(1, ocr.Calls);
        Assert.AreEqual(1, (await service.SearchAsync("receipt")).Count);
    }

    private sealed class RefusingExtractor : IDocumentTextExtractor
    {
        public int Calls { get; private set; }

        public IReadOnlyCollection<string> Extensions { get; } = [".mat"];

        public DocumentTextResult Extract(string path, CancellationToken cancellationToken = default)
        {
            Calls++;
            return DocumentTextResult.None(DocumentExtractionStatus.Unsupported, "a variant that is not read");
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFileItsExtractorCallsUnsupported_IsReadOnce()
    {
        Write("data.mat", "text");
        RefusingExtractor extractor = new();
        DocumentLibraryService service = new(_factory, _settings, extractorFactory: new DocumentTextExtractorFactory([extractor]));

        await service.RefreshAsync();
        await service.RefreshAsync();

        Assert.AreEqual(1, extractor.Calls);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ALinkBackUpTheTree_IsNotFollowed()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("Creating a symbolic link needs a privilege on Windows.");
        }

        Write("a.txt", "text");
        Directory.CreateSymbolicLink(Path.Combine(_folder, "loop"), _folder);
        Directory.CreateSymbolicLink(Path.Combine(_folder, "up"), _root);

        Assert.AreEqual(1, await CreateService().RefreshAsync());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SpreadsheetNumbers_AreText_AndSharedStringIndexesAreNot()
    {
        string path = Package(
            "book.xlsx",
            ("xl/sharedStrings.xml", "<sst><si><t>Total</t></si></sst>"),
            ("xl/worksheets/sheet1.xml", "<worksheet><sheetData><row><c t=\"s\"><v>0</v></c><c><f>A1*2</f><v>48213</v></c></row></sheetData></worksheet>"));

        string text = new OfficeTextExtractor().Extract(path).Text;

        CollectionAssert.AreEqual(new[] { "Total", "48213" }, text.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OpenDocumentSpacesAndLineBreaks_KeepWordsApart()
    {
        string path = Package(
            "letter.odt",
            ("content.xml", "<d xmlns:text=\"urn:t\"><text:p>alpha<text:s/>beta<text:line-break/>gamma</text:p></d>"));

        Assert.AreEqual("alpha beta\ngamma", new OfficeTextExtractor().Extract(path).Text);
    }

    private string Package(string name, params (string Part, string Xml)[] parts)
    {
        string path = Path.Combine(_folder, name);
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach ((string part, string xml) in parts)
        {
            using StreamWriter writer = new(archive.CreateEntry(part).Open());
            writer.Write(xml);
        }

        return path;
    }
}
