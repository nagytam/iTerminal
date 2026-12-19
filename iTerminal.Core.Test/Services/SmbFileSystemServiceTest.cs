using iTerminal.Infrastructure.Services;
using iConsole.Data;
using iTerminal.Core.Services;
using Moq;
using SMBLibrary;
using SMBLibrary.Client;
using FileAttributes = SMBLibrary.FileAttributes;

namespace iTerminal.Core.Test.Services;

[TestClass]
public class SmbFileSystemServiceTest
{
    private static Mock<ISMBClient> CreateConnectedClientMock(Mock<ISMBFileStore>? fileStore = null)
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_SUCCESS);
        client.SetupGet(c => c.IsConnected).Returns(true);
        client.SetupGet(c => c.MaxReadSize).Returns(65536u);
        client.SetupGet(c => c.MaxWriteSize).Returns(65536u);
        var store = fileStore ?? new Mock<ISMBFileStore>();
        client.Setup(c => c.TreeConnect(It.IsAny<string>(), out It.Ref<NTStatus>.IsAny))
            .Returns(new TreeConnectDelegate((string share, out NTStatus status) =>
            {
                status = NTStatus.STATUS_SUCCESS;
                return store.Object;
            }));
        return client;
    }

    private delegate ISMBFileStore TreeConnectDelegate(string shareName, out NTStatus status);

    private static SmbFileSystemService CreateConnectedService(Mock<ISMBFileStore>? fileStore = null, Mock<ISMBClient>? client = null)
    {
        client ??= CreateConnectedClientMock(fileStore);
        var service = new SmbFileSystemService(() => client.Object);
        service.Connect("host", "Share", "user", "pw");
        return service;
    }

    private static void SetupCreateFileSuccess(Mock<ISMBFileStore> fileStore, object handle = null!)
    {
        handle ??= new object();
        var fileStatus = FileStatus.FILE_OPENED;
        fileStore.Setup(fs => fs.CreateFile(
                out handle, out fileStatus,
                It.IsAny<string>(), It.IsAny<AccessMask>(), It.IsAny<FileAttributes>(),
                It.IsAny<ShareAccess>(), It.IsAny<CreateDisposition>(), It.IsAny<CreateOptions>(), null))
            .Returns(NTStatus.STATUS_SUCCESS);
    }

    private static void SetupCreateFileFailure(Mock<ISMBFileStore> fileStore)
    {
        object handle = null!;
        var fileStatus = FileStatus.FILE_DOES_NOT_EXIST;
        fileStore.Setup(fs => fs.CreateFile(
                out handle, out fileStatus,
                It.IsAny<string>(), It.IsAny<AccessMask>(), It.IsAny<FileAttributes>(),
                It.IsAny<ShareAccess>(), It.IsAny<CreateDisposition>(), It.IsAny<CreateOptions>(), null))
            .Returns(NTStatus.STATUS_OBJECT_NAME_NOT_FOUND);
    }

    // ── ListShares ───────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void ListShares_Success_ReturnsShares()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_SUCCESS);
        var listStatus = NTStatus.STATUS_SUCCESS;
        client.Setup(c => c.ListShares(out listStatus)).Returns(["Public", "Users"]);
        var service = new SmbFileSystemService(() => client.Object);

        var shares = service.ListShares("host", "user", "pw").ToList();

        CollectionAssert.AreEqual(new List<string> { "Public", "Users" }, shares);
        client.Verify(c => c.Disconnect(), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListShares_ConnectFails_ReturnsEmpty()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(false);
        var service = new SmbFileSystemService(() => client.Object);

        var shares = service.ListShares("host", "user", "pw");

        Assert.AreEqual(0, shares.Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ListShares_LoginFails_ReturnsEmpty()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_LOGON_FAILURE);
        var service = new SmbFileSystemService(() => client.Object);

        var shares = service.ListShares("host", "user", "wrong-pw");

        Assert.AreEqual(0, shares.Count());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TryListSharesWithVersion_LoginAccepted_ReturnsTheSharesAndAVersionThatIsNotKnownForAMock()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_SUCCESS);
        var listStatus = NTStatus.STATUS_SUCCESS;
        client.Setup(c => c.ListShares(out listStatus)).Returns(["Public"]);
        var service = new SmbFileSystemService(() => client.Object);

        var listing = service.TryListSharesWithVersion("host", "user", "pw");

        Assert.IsNotNull(listing);
        CollectionAssert.AreEqual(new List<string> { "Public" }, listing.Shares.ToList());
        Assert.AreEqual(0, listing.SmbVersion, "A client that is not SMB 2 does not report a dialect.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TryListSharesWithVersion_LoginRefused_ReturnsNull()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_LOGON_FAILURE);
        var service = new SmbFileSystemService(() => client.Object);

        Assert.IsNull(service.TryListSharesWithVersion("host", "user", "wrong-pw"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void SmbVersionOf_SessionThatNegotiatedNoDialect_IsUnknown()
    {
        Assert.AreEqual(0, SmbFileSystemService.SmbVersionOf(new SMB2Client()));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TryListShares_LoginRefused_ReturnsNullSoAHostWithNoSharesCanBeTold()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_LOGON_FAILURE);
        var service = new SmbFileSystemService(() => client.Object);

        Assert.IsNull(service.TryListShares("host", "user", "wrong-pw"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TryListShares_LoginAccepted_ReturnsTheSharesEvenWhenThereAreNone()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_SUCCESS);
        var listStatus = NTStatus.STATUS_SUCCESS;
        client.Setup(c => c.ListShares(out listStatus)).Returns(new List<string>());
        var service = new SmbFileSystemService(() => client.Object);

        var shares = service.TryListShares("host", "user", "pw");

        Assert.IsNotNull(shares);
        Assert.AreEqual(0, shares.Count);
    }

    // ── Connect ──────────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_Success_TreeConnectsToShare()
    {
        var client = CreateConnectedClientMock();

        var service = new SmbFileSystemService(() => client.Object);
        service.Connect("host", "Share", "user", "pw");

        client.Verify(c => c.TreeConnect("Share", out It.Ref<NTStatus>.IsAny), Times.Once);
        Assert.IsTrue(service.IsConnected);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_TransportConnectFails_Throws()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(false);
        var service = new SmbFileSystemService(() => client.Object);

        Assert.ThrowsExactly<IOException>(() => service.Connect("host", "Share", "user", "pw"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_LoginFails_Throws()
    {
        var client = new Mock<ISMBClient>();
        client.Setup(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>())).Returns(true);
        client.Setup(c => c.Login(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(NTStatus.STATUS_LOGON_FAILURE);
        var service = new SmbFileSystemService(() => client.Object);

        Assert.ThrowsExactly<IOException>(() => service.Connect("host", "Share", "user", "wrong-pw"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_ToAnotherHost_ReconnectsInsteadOfReusingTheOldSession()
    {
        // One panel can move from smb://hostA/ to smb://hostB/ without a Disconnect in between; the share
        // must be tree-connected on hostB, not on the session still open to hostA.
        var first = CreateConnectedClientMock();
        var second = CreateConnectedClientMock();
        var clients = new Queue<ISMBClient>([first.Object, second.Object]);
        var service = new SmbFileSystemService(() => clients.Dequeue());
        service.Connect("hostA", "Share", "user", "pw");

        service.Connect("hostB", "Share", "user", "pw");

        second.Verify(c => c.Connect("hostB", It.IsAny<SMBTransportType>()), Times.Once);
        second.Verify(c => c.TreeConnect("Share", out It.Ref<NTStatus>.IsAny), Times.Once);
        first.Verify(c => c.TreeConnect(It.IsAny<string>(), out It.Ref<NTStatus>.IsAny), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_AsAnotherUser_LogsInAgain()
    {
        // The session belongs to the user that logged in; a saved connection for someone else needs its own login.
        var first = CreateConnectedClientMock();
        var second = CreateConnectedClientMock();
        var clients = new Queue<ISMBClient>([first.Object, second.Object]);
        var service = new SmbFileSystemService(() => clients.Dequeue());
        service.Connect("host", "Share", "alice", "pw-a");

        service.Connect("host", "Other", "bob", "pw-b");

        second.Verify(c => c.Login(string.Empty, "bob", "pw-b"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Connect_SameHostAndUser_ReusesTheSession()
    {
        var client = CreateConnectedClientMock();
        var service = new SmbFileSystemService(() => client.Object);
        service.Connect("host", "Share", "user", "pw");

        service.Connect("host", "Other", "user", "pw");

        client.Verify(c => c.Connect(It.IsAny<string>(), It.IsAny<SMBTransportType>()), Times.Once);
        client.Verify(c => c.TreeConnect("Other", out It.Ref<NTStatus>.IsAny), Times.Once);
    }

    // ── List ─────────────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void List_MapsDirectoryEntries_SkippingDotAndDotDot()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var dirList = new List<QueryDirectoryFileInformation>
        {
            new FileDirectoryInformation { FileName = ".", FileAttributes = FileAttributes.Directory },
            new FileDirectoryInformation { FileName = "..", FileAttributes = FileAttributes.Directory },
            new FileDirectoryInformation { FileName = "docs", FileAttributes = FileAttributes.Directory, LastWriteTime = new DateTime(2026, 1, 2) },
            new FileDirectoryInformation { FileName = "readme.txt", FileAttributes = FileAttributes.Normal, EndOfFile = 42, LastWriteTime = new DateTime(2026, 1, 3) },
        };
        fileStore.Setup(fs => fs.QueryDirectory(out dirList, It.IsAny<object>(), "*", FileInformationClass.FileDirectoryInformation))
            .Returns(NTStatus.STATUS_SUCCESS);

        var service = CreateConnectedService(fileStore);
        var entries = service.List(new Url("smb://user@host/Share/sub/")).ToList();

        var names = entries.Select(e => e.DisplayName).ToList();
        CollectionAssert.Contains(names, "..");
        CollectionAssert.Contains(names, "docs");
        CollectionAssert.Contains(names, "readme.txt");
        Assert.AreEqual(3, entries.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void List_AtShareRoot_DoesNotIncludeParentEntry()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var dirList = new List<QueryDirectoryFileInformation>();
        fileStore.Setup(fs => fs.QueryDirectory(out dirList, It.IsAny<object>(), "*", FileInformationClass.FileDirectoryInformation))
            .Returns(NTStatus.STATUS_NO_MORE_FILES);

        var service = CreateConnectedService(fileStore);
        var entries = service.List(new Url("smb://user@host/Share/")).ToList();

        Assert.AreEqual(0, entries.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void List_CreateFileFails_ReturnsOnlyParentEntry()
    {
        // The ".." entry is added before attempting to open the (unreachable) directory, so
        // the user can still navigate back out of a folder that failed to open.
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileFailure(fileStore);

        var service = CreateConnectedService(fileStore);
        var entries = service.List(new Url("smb://user@host/Share/missing/")).ToList();

        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual("..", entries[0].DisplayName);
    }

    // ── Exists ───────────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFile_CreateFileSucceeds_ReturnsTrue()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var service = CreateConnectedService(fileStore);

        Assert.IsTrue(service.ExistsFile(new Url("smb://user@host/Share/a.txt")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ExistsFile_CreateFileFails_ReturnsFalse()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileFailure(fileStore);
        var service = CreateConnectedService(fileStore);

        Assert.IsFalse(service.ExistsFile(new Url("smb://user@host/Share/missing.txt")));
    }

    // ── Delete / Move ────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void DeleteFile_Success_ReturnsTrue()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        fileStore.Setup(fs => fs.SetFileInformation(It.IsAny<object>(), It.IsAny<FileInformation>())).Returns(NTStatus.STATUS_SUCCESS);
        var service = CreateConnectedService(fileStore);

        var result = service.DeleteFile(new Url("smb://user@host/Share/a.txt"), moveToRecycleBin: false);

        Assert.IsTrue(result);
        fileStore.Verify(fs => fs.SetFileInformation(It.IsAny<object>(), It.Is<FileInformation>(i => i is FileDispositionInformation)), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_Success_SetsRenameInformation()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        fileStore.Setup(fs => fs.SetFileInformation(It.IsAny<object>(), It.IsAny<FileInformation>())).Returns(NTStatus.STATUS_SUCCESS);
        var service = CreateConnectedService(fileStore);

        await service.MoveAsync(new Url("smb://user@host/Share/a.txt"), new Url("smb://user@host/Share/b.txt"), true);

        fileStore.Verify(fs => fs.SetFileInformation(It.IsAny<object>(), It.Is<FileInformation>(i => i is FileRenameInformationType2)), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task MoveAsync_OpenFails_Throws()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileFailure(fileStore);
        var service = CreateConnectedService(fileStore);

        await Assert.ThrowsExactlyAsync<IOException>(() =>
            service.MoveAsync(new Url("smb://user@host/Share/missing.txt"), new Url("smb://user@host/Share/b.txt"), true));
    }

    // ── Read / Write ─────────────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_ReadsUntilEndOfFile_ReturnsAllBytes()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var firstChunk = new byte[] { 1, 2, 3 };
        byte[] emptyChunk = [];
        var callCount = 0;
        fileStore.Setup(fs => fs.ReadFile(out It.Ref<byte[]>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<int>()))
            .Returns(new ReadFileDelegate((out byte[] data, object handle, long offset, int maxCount) =>
            {
                callCount++;
                data = callCount == 1 ? firstChunk : emptyChunk;
                return callCount == 1 ? NTStatus.STATUS_SUCCESS : NTStatus.STATUS_END_OF_FILE;
            }));

        var service = CreateConnectedService(fileStore);
        var file = await service.ReadFileAsync(new Url("smb://user@host/Share/a.txt"));

        Assert.IsNotNull(file);
        CollectionAssert.AreEqual(firstChunk, file!.Content);
    }

    private delegate NTStatus ReadFileDelegate(out byte[] data, object handle, long offset, int maxCount);

    [Timeout(60_000)]
    [TestMethod]
    public async Task WriteFileAsync_WritesAllBytes()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var written = 3;
        fileStore.Setup(fs => fs.WriteFile(out written, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<byte[]>()))
            .Returns(NTStatus.STATUS_SUCCESS);
        var service = CreateConnectedService(fileStore);

        using var stream = new MemoryStream([1, 2, 3]);
        await service.WriteFileAsync(new Url("smb://user@host/Share/a.txt"), stream);

        fileStore.Verify(fs => fs.WriteFile(out written, It.IsAny<object>(), 0, It.Is<byte[]>(b => b.Length == 3)), Times.Once);
    }

    // ── StreamToAsync / StreamFromAsync ──────────────────────────────────────

    private delegate NTStatus WriteFileDelegate(out int numberOfBytesWritten, object handle, long offset, byte[] data);

    private sealed class RecordingProgress : IProgress<long>
    {
        public List<long> Reports { get; } = [];

        public void Report(long value) => Reports.Add(value);
    }

    /// <summary>Scripts the ReadFile results in order; the last step repeats once the script runs out.</summary>
    private static void SetupReadSteps(Mock<ISMBFileStore> fileStore, params (NTStatus Status, byte[]? Data)[] steps)
    {
        var index = 0;
        fileStore.Setup(fs => fs.ReadFile(out It.Ref<byte[]>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<int>()))
            .Returns(new ReadFileDelegate((out byte[] data, object handle, long offset, int maxCount) =>
            {
                var step = steps[Math.Min(index++, steps.Length - 1)];
                data = step.Data!;
                return step.Status;
            }));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamToAsync_CopiesEveryChunkInOrder_BytesMatchTheFile()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        SetupReadSteps(fileStore,
            (NTStatus.STATUS_SUCCESS, [1, 2, 3]),
            (NTStatus.STATUS_SUCCESS, [4, 5]),
            (NTStatus.STATUS_END_OF_FILE, null));
        var service = CreateConnectedService(fileStore);
        using var destination = new MemoryStream();
        var progress = new RecordingProgress();

        await service.StreamToAsync(new Url("smb://user@host/Share/a.bin"), destination, progress, CancellationToken.None);

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, destination.ToArray());
        CollectionAssert.AreEqual(new long[] { 3, 5 }, progress.Reports);
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamToAsync_ReadFailsMidFile_ThrowsAndClosesTheHandle()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        SetupReadSteps(fileStore,
            (NTStatus.STATUS_SUCCESS, [1, 2, 3]),
            (NTStatus.STATUS_ACCESS_DENIED, null));
        var service = CreateConnectedService(fileStore);
        using var destination = new MemoryStream();

        // A failed read must surface as an error, not as a short copy reported as a success.
        var exception = await Assert.ThrowsAsync<IOException>(() =>
            service.StreamToAsync(new Url("smb://user@host/Share/a.bin"), destination, null, CancellationToken.None));

        StringAssert.Contains(exception.Message, "SMB read failed");
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamToAsync_OpenFails_Throws()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileFailure(fileStore);
        var service = CreateConnectedService(fileStore);
        using var destination = new MemoryStream();

        await Assert.ThrowsAsync<IOException>(() =>
            service.StreamToAsync(new Url("smb://user@host/Share/missing.bin"), destination, null, CancellationToken.None));

        Assert.AreEqual(0, destination.Length);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamToAsync_CancelledDuringTheCopy_StopsReadingAndThrowsCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var reads = 0;
        fileStore.Setup(fs => fs.ReadFile(out It.Ref<byte[]>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<int>()))
            .Returns(new ReadFileDelegate((out byte[] data, object handle, long offset, int maxCount) =>
            {
                reads++;
                data = [1, 2, 3];
                cancellation.Cancel();
                return NTStatus.STATUS_SUCCESS;
            }));
        var service = CreateConnectedService(fileStore);
        using var destination = new MemoryStream();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.StreamToAsync(new Url("smb://user@host/Share/a.bin"), destination, null, cancellation.Token));

        Assert.AreEqual(1, reads, "No further read may be issued once the copy is cancelled.");
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamFromAsync_WritesEveryChunkInOrder_BytesMatchTheSource()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var written = new List<byte>();
        var offsets = new List<long>();
        fileStore.Setup(fs => fs.WriteFile(out It.Ref<int>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<byte[]>()))
            .Returns(new WriteFileDelegate((out int numberOfBytesWritten, object handle, long offset, byte[] data) =>
            {
                offsets.Add(offset);
                written.AddRange(data);
                numberOfBytesWritten = data.Length;
                return NTStatus.STATUS_SUCCESS;
            }));
        var client = CreateConnectedClientMock(fileStore);
        client.SetupGet(c => c.MaxWriteSize).Returns(2u);
        var service = CreateConnectedService(fileStore, client);
        using var source = new MemoryStream([1, 2, 3, 4, 5]);
        var progress = new RecordingProgress();

        await service.StreamFromAsync(new Url("smb://user@host/Share/out.bin"), source, progress, CancellationToken.None);

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, written.ToArray());
        CollectionAssert.AreEqual(new long[] { 0, 2, 4 }, offsets);
        CollectionAssert.AreEqual(new long[] { 2, 4, 5 }, progress.Reports);
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamFromAsync_WriteFails_ThrowsAndClosesTheHandle()
    {
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        fileStore.Setup(fs => fs.WriteFile(out It.Ref<int>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<byte[]>()))
            .Returns(new WriteFileDelegate((out int numberOfBytesWritten, object handle, long offset, byte[] data) =>
            {
                numberOfBytesWritten = 0;
                return NTStatus.STATUS_DISK_FULL;
            }));
        var service = CreateConnectedService(fileStore);
        using var source = new MemoryStream([1, 2, 3]);

        var exception = await Assert.ThrowsAsync<IOException>(() =>
            service.StreamFromAsync(new Url("smb://user@host/Share/out.bin"), source, null, CancellationToken.None));

        StringAssert.Contains(exception.Message, "SMB write failed");
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StreamFromAsync_CancelledDuringTheCopy_StopsWritingAndThrowsCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var fileStore = new Mock<ISMBFileStore>();
        SetupCreateFileSuccess(fileStore);
        var writes = 0;
        fileStore.Setup(fs => fs.WriteFile(out It.Ref<int>.IsAny, It.IsAny<object>(), It.IsAny<long>(), It.IsAny<byte[]>()))
            .Returns(new WriteFileDelegate((out int numberOfBytesWritten, object handle, long offset, byte[] data) =>
            {
                writes++;
                numberOfBytesWritten = data.Length;
                cancellation.Cancel();
                return NTStatus.STATUS_SUCCESS;
            }));
        var client = CreateConnectedClientMock(fileStore);
        client.SetupGet(c => c.MaxWriteSize).Returns(2u);
        var service = CreateConnectedService(fileStore, client);
        using var source = new MemoryStream([1, 2, 3, 4, 5]);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.StreamFromAsync(new Url("smb://user@host/Share/out.bin"), source, null, cancellation.Token));

        Assert.AreEqual(1, writes, "No further chunk may be written once the copy is cancelled.");
        fileStore.Verify(fs => fs.CloseFile(It.IsAny<object>()), Times.Once);
    }

    // ── GetAvailableDiskSpace ────────────────────────────────────────────────

    [Timeout(60_000)]
    [TestMethod]
    public void GetAvailableDiskSpace_Success_ReturnsNonEmptyString()
    {
        var fileStore = new Mock<ISMBFileStore>();
        FileSystemInformation info = new FileFsFullSizeInformation
        {
            CallerAvailableAllocationUnits = 1000,
            SectorsPerAllocationUnit = 8,
            BytesPerSector = 512,
        };
        fileStore.Setup(fs => fs.GetFileSystemInformation(out info, FileSystemInformationClass.FileFsFullSizeInformation))
            .Returns(NTStatus.STATUS_SUCCESS);
        var service = CreateConnectedService(fileStore);

        var result = service.GetAvailableDiskSpace();

        Assert.IsFalse(string.IsNullOrEmpty(result));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void GetAvailableDiskSpace_NotConnected_ReturnsEmptyString()
    {
        var service = new SmbFileSystemService(() => new Mock<ISMBClient>().Object);

        Assert.AreEqual(string.Empty, service.GetAvailableDiskSpace());
    }
}
