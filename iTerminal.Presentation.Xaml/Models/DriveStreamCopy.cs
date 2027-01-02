using System.IO.Pipelines;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Tasks;
using iTerminal.Application.Helper;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Copies one file between two file systems as a stream, so the bytes go from the source to the target as they are read and a file never
/// has to fit in memory. A null side is the local disk, addressed by the <see cref="Url.FullName"/> of its URL. Two drives are joined by a
/// <see cref="Pipe"/>, which lets at most about 64 KB wait between the source's writes and the target's reads.
/// </summary>
public static class DriveStreamCopy
{
    /// <summary>Copies the file at <paramref name="sourceUrl"/> to <paramref name="targetUrl"/>, overwriting the target.</summary>
    /// <param name="progress">Cumulative bytes copied, reported by the stream that reads or writes the bytes.</param>
    /// <param name="gate">When paused, the copy waits before its next chunk; null for no pause.</param>
    public static async Task CopyFileAsync(IFileSystem? source, Url sourceUrl, IFileSystem? target, Url targetUrl,
        IProgress<long>? progress, CancellationToken cancellationToken, PauseGate? gate = null)
    {
        if (source is null && target is null)
        {
            await CopyLocalAsync(sourceUrl.FullName, targetUrl.FullName, progress, cancellationToken, gate);
        }
        else if (source is null)
        {
            await using FileStream input = OpenLocalRead(sourceUrl.FullName);
            await target!.StreamFromAsync(targetUrl, gate is null ? input : new GatedReadStream(input, gate), progress, cancellationToken);
        }
        else if (target is null)
        {
            await WriteLocalAsync(targetUrl.FullName, output => source.StreamToAsync(sourceUrl, gate is null ? output : new GatedStream(output, gate), progress, cancellationToken));
        }
        else
        {
            await CopyBetweenDrivesAsync(source, sourceUrl, target, targetUrl, progress, cancellationToken, gate);
        }
    }

    private static async Task CopyLocalAsync(string sourcePath, string targetPath, IProgress<long>? progress, CancellationToken cancellationToken, PauseGate? gate)
    {
        await using FileStream input = OpenLocalRead(sourcePath);
        await WriteLocalAsync(targetPath, output => StreamCopyHelper.CopyWithProgressAsync(input, gate is null ? output : new GatedStream(output, gate), progress, cancellationToken));
    }

    /// <summary>A read-only stream that waits at its pause gate before each read, so a paused copy stops at its next chunk.</summary>
    private sealed class GatedReadStream(Stream inner, PauseGate gate) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await gate.WaitWhilePausedAsync(cancellationToken);
            return await inner.ReadAsync(buffer, cancellationToken);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static FileStream OpenLocalRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, StreamCopyHelper.DefaultBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);

    /// <summary>
    /// Creates the local file and runs <paramref name="copy"/> into it. A copy that fails or is cancelled removes the partial file, so a
    /// half-written file is never left on the disk looking complete.
    /// </summary>
    private static async Task WriteLocalAsync(string path, Func<Stream, Task> copy)
    {
        try
        {
            await using FileStream output = new(path, FileMode.Create, FileAccess.Write, FileShare.None, StreamCopyHelper.DefaultBufferSize, FileOptions.Asynchronous);
            await copy(output);
        }
        catch
        {
            TryDelete(path);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // The partial file is left where the failure found it; the original error is the one to report.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    /// <summary>
    /// Runs the source's read and the target's write at the same time, joined by a pipe. When either side fails, the pipe carries the
    /// failure to the other side and the shared token stops it, so neither waits forever on the other.
    /// </summary>
    private static async Task CopyBetweenDrivesAsync(IFileSystem source, Url sourceUrl, IFileSystem target, Url targetUrl,
        IProgress<long>? progress, CancellationToken cancellationToken, PauseGate? gate)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pipe = new Pipe();

        async Task ProduceAsync()
        {
            Exception? failure = null;
            try
            {
                Stream writer = pipe.Writer.AsStream(leaveOpen: true);
                await source.StreamToAsync(sourceUrl, gate is null ? writer : new GatedStream(writer, gate), progress, stop.Token);
            }
            catch (Exception ex)
            {
                failure = ex;
                await stop.CancelAsync();
                throw;
            }
            finally
            {
                await pipe.Writer.CompleteAsync(failure);
            }
        }

        async Task ConsumeAsync()
        {
            Exception? failure = null;
            try
            {
                await target.StreamFromAsync(targetUrl, pipe.Reader.AsStream(leaveOpen: true), progress: null, stop.Token);
            }
            catch (Exception ex)
            {
                failure = ex;
                await stop.CancelAsync();
                throw;
            }
            finally
            {
                await pipe.Reader.CompleteAsync(failure);
            }
        }

        await Task.WhenAll(ProduceAsync(), ConsumeAsync());
    }
}

/// <summary>
/// Turns the cumulative byte counts a stream reports into the increments a <see cref="TransferProgressModel"/> takes, and keeps the count
/// so the row can be closed with whatever the stream did not report.
/// </summary>
public sealed class TransferByteCounter(TransferProgressModel? progress) : IProgress<long>
{
    /// <summary>The bytes of the current row reported so far.</summary>
    public long Reported { get; private set; }

    public void Report(long cumulative)
    {
        var delta = cumulative - Reported;
        if (delta <= 0)
        {
            return;
        }
        Reported = cumulative;
        progress?.AddBytes(delta);
    }
}
