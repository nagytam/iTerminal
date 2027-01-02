namespace iTerminal.Application.Services.Transfers;

/// <summary>What a file copy does beyond a plain copy: whether a partial copy is continued, and the rate a copy may not exceed.</summary>
/// <param name="Resume">Continue a copy that stopped part way, when the target already holds the start of the source.</param>
/// <param name="BytesPerSecond">The most a copy may move a second; 0 or less means no limit.</param>
public sealed record TransferCopyOptions(bool Resume, long BytesPerSecond)
{
    /// <summary>The copy with neither option: the transfer takes the plain path.</summary>
    public static TransferCopyOptions Plain { get; } = new(false, 0);

    /// <summary>True when the copy needs the streamed path, that is when either option is set.</summary>
    public bool IsPlain => !Resume && BytesPerSecond <= 0;

    /// <summary>The options the Copy dialog's boxes describe: a limit in KiB a second, where 0 or less is no limit.</summary>
    public static TransferCopyOptions FromBox(bool resume, long kibibytesPerSecond) =>
        new(resume, kibibytesPerSecond <= 0 ? 0 : kibibytesPerSecond * 1024);
}

/// <summary>
/// Copies one file in chunks, so it can be stopped part way, continued from where it stopped, and held to a rate. The copy is a prefix
/// test and an append: a target is continued only when its bytes are the start of the source, byte for byte, so a different file that
/// happens to be shorter is never appended to.
/// </summary>
public static class ResumableFileCopy
{
    private const int ChunkSize = 81920;

    /// <summary>
    /// True when <paramref name="target"/> is a non-empty file shorter than <paramref name="source"/> whose bytes are the source's first
    /// bytes: a copy stopped part way. Reads as far as the target is long.
    /// </summary>
    public static bool IsPartialOf(string source, string target)
    {
        if (!File.Exists(source) || !File.Exists(target))
        {
            return false;
        }
        var targetLength = new FileInfo(target).Length;
        if (targetLength == 0 || targetLength >= new FileInfo(source).Length)
        {
            return false;
        }
        using var sourceStream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, ChunkSize);
        using var targetStream = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, ChunkSize);
        var sourceBuffer = new byte[ChunkSize];
        var targetBuffer = new byte[ChunkSize];
        var remaining = targetLength;
        while (remaining > 0)
        {
            var wanted = (int)Math.Min(ChunkSize, remaining);
            if (ReadFully(sourceStream, sourceBuffer.AsSpan(0, wanted)) != wanted || ReadFully(targetStream, targetBuffer.AsSpan(0, wanted)) != wanted)
            {
                return false;
            }
            if (!sourceBuffer.AsSpan(0, wanted).SequenceEqual(targetBuffer.AsSpan(0, wanted)))
            {
                return false;
            }
            remaining -= wanted;
        }
        return true;
    }

    /// <summary>
    /// Copies <paramref name="source"/> to <paramref name="target"/>. With resume on and the target a partial of the source, the copy
    /// appends the rest; otherwise it writes the whole file, replacing what is there. A copy stopped by <paramref name="token"/> leaves
    /// what it wrote, which a later resumed copy continues.
    /// </summary>
    public static async Task CopyAsync(string source, string target, TransferCopyOptions options, CancellationToken token)
    {
        var start = options.Resume && IsPartialOf(source, target) ? new FileInfo(target).Length : 0L;
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, ChunkSize, useAsync: true);
        await using var output = new FileStream(target, start > 0 ? FileMode.Open : FileMode.Create, FileAccess.Write, FileShare.None, ChunkSize, useAsync: true);
        input.Seek(start, SeekOrigin.Begin);
        output.Seek(start, SeekOrigin.Begin);
        var limiter = new RateLimiter(options.BytesPerSecond);
        var buffer = new byte[ChunkSize];
        long sent = 0;
        while (true)
        {
            var read = await input.ReadAsync(buffer.AsMemory(0, ChunkSize), token);
            if (read == 0)
            {
                break;
            }
            await output.WriteAsync(buffer.AsMemory(0, read), token);
            sent += read;
            await limiter.WaitAsync(sent, token);
        }
        await output.FlushAsync(token);
        // A target longer than the source (it grew since the copy began) is cut to the source's length.
        output.SetLength(input.Length);
    }

    /// <summary>How long a copy that has moved <paramref name="sent"/> bytes in <paramref name="elapsed"/> must still wait to stay at the rate.</summary>
    public static TimeSpan ThrottleDelay(long sent, TimeSpan elapsed, long bytesPerSecond)
    {
        if (bytesPerSecond <= 0 || sent <= 0)
        {
            return TimeSpan.Zero;
        }
        var due = TimeSpan.FromSeconds((double)sent / bytesPerSecond);
        var wait = due - elapsed;
        return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
    }

    private static int ReadFully(Stream stream, Span<byte> buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = stream.Read(buffer[total..]);
            if (read == 0)
            {
                break;
            }
            total += read;
        }
        return total;
    }

    /// <summary>Holds a copy to a rate: it waits, once each chunk, until the time the bytes sent so far are due.</summary>
    private sealed class RateLimiter(long bytesPerSecond)
    {
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

        public async Task WaitAsync(long sent, CancellationToken token)
        {
            var wait = ThrottleDelay(sent, _clock.Elapsed, bytesPerSecond);
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, token);
            }
        }
    }
}
