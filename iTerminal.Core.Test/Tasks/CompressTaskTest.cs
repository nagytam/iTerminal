using iTerminal.Presentation.Tasks;
using iTerminal.Infrastructure.Services.Archives;
using iTerminal.Presentation.Services;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services.Archives;
using System.IO.Compression;
using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Core.Services;
using iTerminal.Core.Tasks;
using iTerminal.Core.Test.Helper;
using Moq;

namespace iTerminal.Core.Test.Tasks;

/// <summary>Alt+F5's task: the sources walked into entries, and an archive on a drive that is not the local disk.</summary>
[TestClass]
public class CompressTaskTest
{
    private string _root = string.Empty;
    private readonly FileSystemService _fileSystem = new();
    private readonly MemoryDriveService _memory = new();

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "CompressTaskTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Combine(_root, "photos", "2024"));
        File.WriteAllText(Path.Combine(_root, "photos", "2024", "a.jpg"), "jpeg");
        File.WriteAllText(Path.Combine(_root, "notes.txt"), "notes");
    }

    [TestCleanup]
    public void Cleanup()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch
        {
        }
    }

    private IFileSystem Resolve(Url url) => url.ContainerType == ContainerType.MemoryDrive ? _memory : _fileSystem;

    private static IArchiveCompressionService Service() =>
        new ArchiveCompressionService(new FakeProcessRunner(), new SevenZipArchiveWriter(new FakeProcessRunner(), () => null));

    private Url Folder(string name) => new(Path.Combine(_root, name) + Path.DirectorySeparatorChar);

    private Url FileUrl(string name) => new(Path.Combine(_root, name));

    [Timeout(60_000)]
    [TestMethod]
    public void EachSourceIsNamedAfterItselfWithItsContentsBelow()
    {
        var items = CompressTask.CollectItems([Folder("photos"), FileUrl("notes.txt")], Resolve, FileUrl("out.zip"), CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { "photos/", "photos/2024/", "photos/2024/a.jpg", "notes.txt" },
            items.Select(i => i.EntryName).ToArray());
        Assert.AreEqual(4, items.Single(i => i.EntryName == "photos/2024/a.jpg").Size);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheArchiveIsNotPutInsideItself()
    {
        File.WriteAllText(Path.Combine(_root, "photos", "pack.zip"), "an older archive");

        var items = CompressTask.CollectItems([Folder("photos")], Resolve, new Url(Path.Combine(_root, "photos", "pack.zip")), CancellationToken.None);

        Assert.IsFalse(items.Any(i => i.EntryName.EndsWith("pack.zip")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnArchiveOnTheLocalDiskIsWritten()
    {
        var archive = FileUrl("out.zip");
        var task = new CompressTask(Service(), [Folder("photos"), FileUrl("notes.txt")], Resolve, archive, new CompressionOptions(ArchiveFormat.Zip, 6));

        await task.RunAsync();

        Assert.IsNull(task.Error, task.Description);
        using var zip = ZipFile.OpenRead(archive.FullName);
        CollectionAssert.IsSubsetOf(new[] { "photos/2024/a.jpg", "notes.txt" }, zip.Entries.Select(e => e.FullName).ToArray());
        StringAssert.Contains(task.Description, "Compressed 2 file(s) into out.zip");
        Assert.AreEqual(100, task.ProgressPercentage);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnArchiveOnTheMemoryDriveIsBuiltLocallyAndUploadedAndAddedTo()
    {
        var archive = new Url("memdrive://pack.zip");
        await new CompressTask(Service(), [FileUrl("notes.txt")], Resolve, archive, new CompressionOptions(ArchiveFormat.Zip, 6)).RunAsync();

        var second = new CompressTask(Service(), [Folder("photos")], Resolve, archive, new CompressionOptions(ArchiveFormat.Zip, 6));
        await second.RunAsync();

        Assert.IsNull(second.Error, second.Description);
        var file = await _memory.ReadFileAsync(archive);
        using var zip = new ZipArchive(new MemoryStream(file!.Content!));
        CollectionAssert.IsSubsetOf(new[] { "notes.txt", "photos/2024/a.jpg" }, zip.Entries.Select(e => e.FullName).ToArray(),
            "the second run fetched the archive and added to it");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AGzipOnAnotherDriveReplacesTheArchiveWithoutFetchingTheOldOne()
    {
        // GZIP replaces its archive, so the old one is never brought down: only the new file goes up.
        var drive = new Mock<IFileSystem>();
        drive.Setup(d => d.ExistsFile(It.IsAny<Url>())).Returns(true);
        drive.Setup(d => d.ExistsFileAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        drive.Setup(d => d.StreamToAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var uploaded = new MemoryStream();
        drive.Setup(d => d.StreamFromAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()))
            .Callback<Url, Stream, IProgress<long>?, CancellationToken>((_, source, _, _) => source.CopyTo(uploaded))
            .Returns(Task.CompletedTask);
        IFileSystem Route(Url url) => url.ContainerType == ContainerType.MemoryDrive ? drive.Object : _fileSystem;

        var task = new CompressTask(Service(), [FileUrl("notes.txt")], Route, new Url("memdrive://pack.gz"), new CompressionOptions(ArchiveFormat.Gzip, 6));
        await task.RunAsync();

        Assert.IsNull(task.Error, task.Description);
        drive.Verify(d => d.StreamToAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()), Times.Never,
            "the existing archive is not downloaded");
        drive.Verify(d => d.StreamFromAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()), Times.Once);
        uploaded.Position = 0;
        using var gzip = new ICSharpCode.SharpZipLib.GZip.GZipInputStream(uploaded);
        using var text = new StreamReader(gzip);
        Assert.AreEqual("notes", text.ReadToEnd(), "the archive holds the new file alone");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailureIsReportedAndKeepsTheWindowUp()
    {
        var task = new CompressTask(Service(), [FileUrl("notes.txt")], Resolve, FileUrl("out.tar"),
            new CompressionOptions(ArchiveFormat.Tar, 0, Password: "not for tar"));

        await task.RunAsync();

        StringAssert.Contains(task.Error, "cannot be password-protected");
        Assert.IsFalse(File.Exists(Path.Combine(_root, "out.tar")));
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task AFolderLinkBackToAnAncestor_IsNotArchivedAgain()
    {
        // The walk used to follow such a link for ever. A link cannot be made everywhere (Windows without the privilege), so then the test says so.
        var link = Path.Combine(_root, "photos", "up");
        try
        {
            Directory.CreateSymbolicLink(link, _root);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            Assert.Inconclusive($"A symbolic link cannot be created here: {exception.Message}");
        }

        var task = new CompressTask(Service(), [Folder("photos")], Resolve, FileUrl("out.zip"), new CompressionOptions(ArchiveFormat.Zip, 6));
        await task.RunAsync();

        Assert.IsNull(task.Error, task.Description);
        using var zip = ZipFile.OpenRead(Path.Combine(_root, "out.zip"));
        Assert.IsTrue(zip.Entries.Count < 20, "the archive holds the folder once, not the loop");
    }
}
