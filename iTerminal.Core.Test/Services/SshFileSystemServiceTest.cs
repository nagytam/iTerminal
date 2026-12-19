using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Infrastructure.Services;
using iTerminal.Core.Services;
using Moq;
using Renci.SshNet;
using Renci.SshNet.Common;
using Serilog;

namespace iTerminal.Core.Test.Services;

[TestClass]
public class SshFileSystemServiceTest
{
    [TestMethod]
    [Ignore("Requires network connectivity and actual SSH server")]
    [Timeout(5000)]
    public void SshFileSystem()
    {
        var mockLogger = new Mock<ILogger>();
        var sshFileSystem = new SshFileSystemService(mockLogger.Object);
        sshFileSystem.Connect("nagy.ovh", "tamas", null, @"c:\users\tamas\.ssh\id_rsa");
    }

    // ── StreamToAsync / StreamFromAsync ──────────────────────────────────────

    /// <summary>
    /// Stands in for the SCP channel. Download writes <see cref="Content"/> in <see cref="ChunkSize"/> pieces and raises
    /// Downloading after each one, as SSH.NET does; Upload reads the source the same way and records what it received.
    /// </summary>
    private sealed class FakeScpTransfer : IScpTransfer
    {
        public byte[] Content { get; set; } = [];
        public int ChunkSize { get; set; } = 2;
        /// <summary>When set, Download throws this exception after that many bytes have been written.</summary>
        public int? DownloadFailsAfterBytes { get; set; }
        /// <summary>When set, Upload throws this exception after that many bytes have been read.</summary>
        public int? UploadFailsAfterBytes { get; set; }
        public List<byte> Uploaded { get; } = [];
        public string? DownloadedPath { get; private set; }
        public string? UploadedPath { get; private set; }
        public bool Disposed { get; private set; }

        public event EventHandler<HostKeyEventArgs>? HostKeyReceived;
        public event EventHandler<ScpDownloadEventArgs>? Downloading;
        public event EventHandler<ScpUploadEventArgs>? Uploading;

        public bool IsConnected => true;

        public void Connect()
        {
        }

        public void Download(string path, Stream destination)
        {
            DownloadedPath = path;
            long downloaded = 0;
            for (var offset = 0; offset < Content.Length; offset += ChunkSize)
            {
                var count = Math.Min(ChunkSize, Content.Length - offset);
                if (DownloadFailsAfterBytes is { } failAt && downloaded >= failAt)
                {
                    throw new IOException("SCP download failed: connection reset");
                }
                destination.Write(Content, offset, count);
                downloaded += count;
                Downloading?.Invoke(this, new ScpDownloadEventArgs(path, Content.Length, downloaded));
            }
        }

        public void Upload(Stream source, string path)
        {
            UploadedPath = path;
            var buffer = new byte[ChunkSize];
            long uploaded = 0;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (UploadFailsAfterBytes is { } failAt && uploaded >= failAt)
                {
                    throw new IOException("SCP upload failed: connection reset");
                }
                Uploaded.AddRange(buffer.AsSpan(0, read).ToArray());
                uploaded += read;
                Uploading?.Invoke(this, new ScpUploadEventArgs(path, source.Length, uploaded));
            }
        }

        public void Dispose() => Disposed = true;
    }

    private sealed class RecordingProgress : IProgress<long>
    {
        public List<long> Reports { get; } = [];

        public void Report(long value) => Reports.Add(value);
    }

    private static SshFileSystemService CreateService(FakeScpTransfer transfer) =>
        new(new Mock<ILogger>().Object, new Mock<ITrustedHostStore>().Object, () => transfer);

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamToAsync_CopiesTheWholeFile_BytesMatch()
    {
        var content = new byte[] { 10, 20, 30, 40, 50 };
        var transfer = new FakeScpTransfer { Content = content, ChunkSize = 2 };
        var service = CreateService(transfer);
        var url = new Url(Container.SSH + "user@host:/home/user/a.bin");
        using var destination = new MemoryStream();
        var progress = new RecordingProgress();

        await service.StreamToAsync(url, destination, progress, CancellationToken.None);

        CollectionAssert.AreEqual(content, destination.ToArray());
        CollectionAssert.AreEqual(new long[] { 2, 4, 5 }, progress.Reports);
        Assert.AreEqual(url.Path, transfer.DownloadedPath);
        Assert.IsTrue(transfer.Disposed, "The SCP channel must be released after the copy.");
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamToAsync_DownloadFails_ThrowsTheError()
    {
        var transfer = new FakeScpTransfer { Content = [1, 2, 3, 4, 5, 6], ChunkSize = 2, DownloadFailsAfterBytes = 2 };
        var service = CreateService(transfer);
        using var destination = new MemoryStream();

        // A failed transfer must surface as an error, not as a short copy reported as a success.
        var exception = await Assert.ThrowsAsync<IOException>(() =>
            service.StreamToAsync(new Url(Container.SSH + "user@host:/home/user/a.bin"), destination, null, CancellationToken.None));

        StringAssert.Contains(exception.Message, "SCP download failed");
        Assert.IsTrue(transfer.Disposed);
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamToAsync_CancelledDuringTheTransfer_StopsAndThrowsCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var transfer = new FakeScpTransfer { Content = [1, 2, 3, 4, 5, 6, 7, 8], ChunkSize = 2 };
        var service = CreateService(transfer);
        using var destination = new MemoryStream();
        // The progress report after the first chunk cancels the copy, so the rest of the file must not be written.
        var progress = new CancelAfterProgress(cancellation, reportsBeforeCancel: 1);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.StreamToAsync(new Url(Container.SSH + "user@host:/home/user/a.bin"), destination, progress, cancellation.Token));

        // The cancel is seen when the next chunk is announced, so the chunk that was already written stays and nothing after it is.
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, destination.ToArray());
        Assert.IsTrue(transfer.Disposed);
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamToAsync_AlreadyCancelled_DoesNotStartTheTransfer()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var transfer = new FakeScpTransfer { Content = [1, 2, 3] };
        var service = CreateService(transfer);
        using var destination = new MemoryStream();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.StreamToAsync(new Url(Container.SSH + "user@host:/home/user/a.bin"), destination, null, cancellation.Token));

        Assert.IsNull(transfer.DownloadedPath);
        Assert.AreEqual(0, destination.Length);
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamFromAsync_UploadsTheWholeStream_BytesMatch()
    {
        var content = new byte[] { 7, 8, 9, 10, 11 };
        var transfer = new FakeScpTransfer { ChunkSize = 2 };
        var service = CreateService(transfer);
        var url = new Url(Container.SSH + "user@host:/home/user/out.bin");
        using var source = new MemoryStream(content);
        var progress = new RecordingProgress();

        await service.StreamFromAsync(url, source, progress, CancellationToken.None);

        CollectionAssert.AreEqual(content, transfer.Uploaded);
        CollectionAssert.AreEqual(new long[] { 2, 4, 5 }, progress.Reports);
        Assert.AreEqual(url.Path, transfer.UploadedPath);
        Assert.IsTrue(transfer.Disposed);
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamFromAsync_UploadFails_ThrowsTheError()
    {
        var transfer = new FakeScpTransfer { ChunkSize = 2, UploadFailsAfterBytes = 2 };
        var service = CreateService(transfer);
        using var source = new MemoryStream([1, 2, 3, 4, 5]);

        var exception = await Assert.ThrowsAsync<IOException>(() =>
            service.StreamFromAsync(new Url(Container.SSH + "user@host:/home/user/out.bin"), source, null, CancellationToken.None));

        StringAssert.Contains(exception.Message, "SCP upload failed");
        Assert.IsTrue(transfer.Disposed);
    }

    [TestMethod]
    [Timeout(10_000)]
    public async Task StreamFromAsync_CancelledDuringTheUpload_StopsAndThrowsCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var transfer = new FakeScpTransfer { ChunkSize = 2 };
        var service = CreateService(transfer);
        using var source = new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8]);
        var progress = new CancelAfterProgress(cancellation, reportsBeforeCancel: 1);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.StreamFromAsync(new Url(Container.SSH + "user@host:/home/user/out.bin"), source, progress, cancellation.Token));

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, transfer.Uploaded);
        Assert.IsTrue(transfer.Disposed);
    }

    /// <summary>Records progress and cancels the token once the given number of reports has arrived.</summary>
    private sealed class CancelAfterProgress(CancellationTokenSource cancellation, int reportsBeforeCancel) : IProgress<long>
    {
        private int _reports;

        public void Report(long value)
        {
            if (++_reports >= reportsBeforeCancel)
            {
                cancellation.Cancel();
            }
        }
    }
}
