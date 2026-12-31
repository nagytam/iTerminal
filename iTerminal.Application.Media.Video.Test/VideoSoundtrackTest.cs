using iTerminal.Application.Media.Audio;

namespace iTerminal.Application.Media.Video.Test;

[TestClass]
public class VideoSoundtrackTest
{
    private sealed class ToneDecoder(bool silent = false) : IAudioDecoder
    {
        public List<TimeSpan> Seeks { get; } = [];
        public PcmFormat Format { get; } = PcmFormat.Default;
        public TimeSpan Duration => TimeSpan.FromMinutes(1);
        public TimeSpan Position => TimeSpan.Zero;
        public bool CanSeek => true;

        public int Read(Span<byte> buffer)
        {
            if (silent)
            {
                return 0;
            }

            buffer.Fill(1);
            return buffer.Length;
        }

        public bool TrySeek(TimeSpan position)
        {
            lock (Seeks)
            {
                Seeks.Add(position);
            }

            return true;
        }

        public void Interrupt()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingSink : IAudioSink
    {
        private int _writes;
        public int Writes => Volatile.Read(ref _writes);
        public volatile bool Paused;
        public volatile bool Disposed;
        public TimeSpan BufferedDuration => TimeSpan.Zero;

        public void Open(PcmFormat format, string? deviceId)
        {
        }

        public int Write(ReadOnlySpan<byte> pcm)
        {
            Thread.Sleep(5);
            Interlocked.Increment(ref _writes);
            return pcm.Length;
        }

        public void Drain()
        {
        }

        public void Flush()
        {
        }

        public void Stop()
        {
        }

        public void Pause() => Paused = true;

        public void Resume() => Paused = false;

        public void Dispose() => Disposed = true;
    }

    private static async Task WaitForAsync(Func<bool> condition, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (!condition())
        {
            Assert.IsTrue(DateTime.UtcNow < deadline, $"Timed out waiting for {what}.");
            await Task.Delay(10);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Follow_PlaysPausesAndResumesTheSameSink()
    {
        var sinks = new List<RecordingSink>();
        using var sound = new VideoSoundtrack(() => new ToneDecoder(), () =>
        {
            sinks.Add(new RecordingSink());
            return sinks[^1];
        });

        sound.Follow(true, TimeSpan.Zero, 0);
        await WaitForAsync(() => sinks.Count == 1 && sinks[0].Writes > 0, "sound");

        sound.Follow(false, TimeSpan.FromSeconds(1), 0);
        await WaitForAsync(() => sinks[0].Paused, "the pause");

        sound.Follow(true, TimeSpan.FromSeconds(1), 0);
        await WaitForAsync(() => !sinks[0].Paused, "the resume");
        Assert.AreEqual(1, sinks.Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Follow_NewGenerationRestartsAtTheNewPosition()
    {
        var decoder = new ToneDecoder();
        var sinks = new List<RecordingSink>();
        using var sound = new VideoSoundtrack(() => decoder, () =>
        {
            sinks.Add(new RecordingSink());
            return sinks[^1];
        });
        sound.Follow(true, TimeSpan.Zero, 0);
        await WaitForAsync(() => sinks.Count == 1 && sinks[0].Writes > 0, "sound");

        sound.Follow(true, TimeSpan.FromSeconds(30), 1);

        await WaitForAsync(() => sinks.Count == 2 && sinks[1].Writes > 0, "sound at the new position");
        Assert.IsTrue(sinks[0].Disposed);
        CollectionAssert.AreEqual(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(30) }, decoder.Seeks);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Follow_FileWithoutAudioIsUnavailable()
    {
        using var sound = new VideoSoundtrack(() => new ToneDecoder(silent: true), () => new RecordingSink());

        sound.Follow(true, TimeSpan.Zero, 0);

        await WaitForAsync(() => sound.IsUnavailable, "the verdict");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task Follow_NoAudioOutputIsUnavailable()
    {
        using var sound = new VideoSoundtrack(() => new ToneDecoder(), () => null);

        sound.Follow(true, TimeSpan.Zero, 0);

        await WaitForAsync(() => sound.IsUnavailable, "the verdict");
    }
}
