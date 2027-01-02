using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Tasks;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Xaml.Test;

[TestClass]
public class DriveStreamCopyTest
{
    private const int Chunk = 64 * 1024;

    private static byte[] Pattern(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
        {
            bytes[i] = (byte)(i * 31 + i / 256);
        }
        return bytes;
    }

    /// <summary>A source drive whose file is <paramref name="content"/>, written in chunks as a real drive streams it.</summary>
    private static Mock<IFileSystem> SourceDrive(byte[] content, Action<int>? afterChunk = null, Exception? failAfter = null, long[]? written = null)
    {
        var drive = new Mock<IFileSystem>();
        drive.Setup(d => d.StreamToAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()))
            .Returns(async (Url _, Stream destination, IProgress<long>? progress, CancellationToken token) =>
            {
                var sent = 0;
                while (sent < content.Length)
                {
                    if (failAfter is not null && sent >= 256 * 1024)
                    {
                        throw failAfter;
                    }
                    var count = Math.Min(Chunk, content.Length - sent);
                    await destination.WriteAsync(content.AsMemory(sent, count), token);
                    sent += count;
                    if (written is not null)
                    {
                        Interlocked.Exchange(ref written[0], sent);
                    }
                    progress?.Report(sent);
                    afterChunk?.Invoke(sent);
                }
            });
        return drive;
    }

    /// <summary>A target drive that reads its file to the end, recording the bytes and how far it reads.</summary>
    private static Mock<IFileSystem> TargetDrive(MemoryStream received, long[]? read = null)
    {
        var drive = new Mock<IFileSystem>();
        drive.Setup(d => d.StreamFromAsync(It.IsAny<Url>(), It.IsAny<Stream>(), It.IsAny<IProgress<long>?>(), It.IsAny<CancellationToken>()))
            .Returns(async (Url _, Stream source, IProgress<long>? _, CancellationToken token) =>
            {
                var buffer = new byte[Chunk];
                int count;
                while ((count = await source.ReadAsync(buffer.AsMemory(), token)) > 0)
                {
                    await received.WriteAsync(buffer.AsMemory(0, count), token);
                    if (read is not null)
                    {
                        Interlocked.Add(ref read[0], count);
                    }
                }
            });
        return drive;
    }

    [TestMethod]
    public async Task CopyBetweenTwoDrives_StreamsTheFile_WithoutLettingTheSourceRunFarAhead()
    {
        var content = Pattern(4 * 1024 * 1024);
        var written = new long[1];
        var read = new long[1];
        var maxAhead = 0L;
        var source = SourceDrive(content, afterChunk: _ =>
        {
            var ahead = Interlocked.Read(ref written[0]) - Interlocked.Read(ref read[0]);
            maxAhead = Math.Max(maxAhead, ahead);
        }, written: written);
        var received = new MemoryStream();
        var target = TargetDrive(received, read);
        var reported = new List<long>();
        var progress = new SyncProgress(reported.Add);

        await DriveStreamCopy.CopyFileAsync(source.Object, new Url("source://a.bin"), target.Object, new Url("target://a.bin"), progress, CancellationToken.None);

        CollectionAssert.AreEqual(content, received.ToArray(), "the target receives the file byte for byte");
        Assert.AreEqual(content.Length, reported.Last(), "the progress ends at the file's size");
        Assert.IsTrue(reported.Count > 4, "progress moves per chunk, not once per file");
        Assert.IsTrue(maxAhead < 1024 * 1024, $"the source ran at most {maxAhead} bytes ahead of the target, where the whole file is 4 MB");
    }

    [TestMethod]
    public async Task CopyBetweenTwoDrives_Cancelled_StopsTheSourceEarly()
    {
        var content = Pattern(4 * 1024 * 1024);
        using var cancellation = new CancellationTokenSource();
        var written = 0;
        var source = SourceDrive(content, afterChunk: sent =>
        {
            written = sent;
            if (sent >= 1024 * 1024)
            {
                cancellation.Cancel();
            }
        });
        var target = TargetDrive(new MemoryStream());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            DriveStreamCopy.CopyFileAsync(source.Object, new Url("source://a.bin"), target.Object, new Url("target://a.bin"), null, cancellation.Token));

        Assert.IsTrue(written < content.Length, "a cancelled copy stops before the end of the file");
    }

    [TestMethod]
    public async Task CopyBetweenTwoDrives_SourceFails_TheCopyFailsAndDoesNotHang()
    {
        var content = Pattern(4 * 1024 * 1024);
        var source = SourceDrive(content, failAfter: new IOException("the share dropped"));
        var target = TargetDrive(new MemoryStream());

        var copy = DriveStreamCopy.CopyFileAsync(source.Object, new Url("source://a.bin"), target.Object, new Url("target://a.bin"), null, CancellationToken.None);
        var finished = await Task.WhenAny(copy, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.AreSame(copy, finished, "the copy ends when the source fails, rather than waiting for the target forever");
        await Assert.ThrowsAsync<IOException>(() => copy);
    }

    [TestMethod]
    public async Task CopyFromDiskToDrive_StreamsTheFileIntoTheTarget()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dsc-{Guid.NewGuid():N}.bin");
        var content = Pattern(1024 * 1024 + 17);
        try
        {
            await File.WriteAllBytesAsync(path, content);
            var received = new MemoryStream();
            var target = TargetDrive(received);

            await DriveStreamCopy.CopyFileAsync(null, new Url(path), target.Object, new Url("target://a.bin"), null, CancellationToken.None);

            CollectionAssert.AreEqual(content, received.ToArray());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public async Task CopyFromDriveToDisk_WritesTheFile_AndAFailedCopyLeavesNoPartialFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"dsc-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var content = Pattern(1024 * 1024);
        try
        {
            var path = Path.Combine(directory, "ok.bin");
            await DriveStreamCopy.CopyFileAsync(SourceDrive(content).Object, new Url("source://a.bin"), null, new Url(path), null, CancellationToken.None);
            CollectionAssert.AreEqual(content, File.ReadAllBytes(path));

            var partial = Path.Combine(directory, "partial.bin");
            var failing = SourceDrive(content, failAfter: new IOException("the drive went away"));
            await Assert.ThrowsAsync<IOException>(() =>
                DriveStreamCopy.CopyFileAsync(failing.Object, new Url("source://a.bin"), null, new Url(partial), null, CancellationToken.None));
            Assert.IsFalse(File.Exists(partial), "a failed copy removes what it had written");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void TransferByteCounter_ReportsOnlyTheIncrements_AndKeepsTheCount()
    {
        var model = new TransferProgressModel("Copy", "Copying");
        model.SetTotals(1, 300);
        var counter = new TransferByteCounter(model);

        ((IProgress<long>)counter).Report(100);
        ((IProgress<long>)counter).Report(100);
        ((IProgress<long>)counter).Report(250);

        Assert.AreEqual(250, counter.Reported);
        model.RowDone(1, Math.Max(0, 300 - counter.Reported));
        model.Tick();
        Assert.AreEqual(100, model.Percent);
        StringAssert.Contains(model.Stats, "Files: 1/1");
    }

    /// <summary>An <see cref="IProgress{T}"/> that calls back on the calling thread, unlike <see cref="Progress{T}"/>.</summary>
    private sealed class SyncProgress(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }

    /// <summary>A paused streamed copy stops at its next chunk, and goes on, to the end, once it is resumed.</summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task CopyToDisk_Paused_StopsAtTheNextChunk_AndGoesOnWhenResumed()
    {
        var content = Pattern(8 * Chunk);
        var gate = new PauseGate();
        var folder = Path.Combine(Path.GetTempPath(), "drive-copy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var target = Path.Combine(folder, "copy.bin");
            var drive = SourceDrive(content, afterChunk: sent =>
            {
                if (sent == Chunk)
                {
                    gate.Pause();
                }
            });

            var copy = DriveStreamCopy.CopyFileAsync(drive.Object, new Url("/source.bin"), null, new Url(target), null, CancellationToken.None, gate);
            await Task.Delay(300);
            Assert.IsFalse(copy.IsCompleted, "The copy ran on while it was paused.");

            gate.Resume();
            await copy.WaitAsync(TimeSpan.FromSeconds(20));
            CollectionAssert.AreEqual(content, File.ReadAllBytes(target));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
