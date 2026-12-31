using System.Diagnostics;
using iTerminal.Application.Media.Audio;

namespace iTerminal.Application.Media.Video;

/// <summary>
/// The sound of one video. A background thread decodes the audio track into an output sink and follows the picture:
/// <see cref="Follow"/> says whether the video clock is running, where it is and which run of the picture that is.
/// The call only records it, so a UI thread can make it on every idle pass.
///
/// <para>A new generation (a seek, a stop, a resize) starts the audio again at the new position. The time ffmpeg takes
/// to start is skipped in the decoded audio, so the sound does not trail the picture.</para>
/// </summary>
public sealed class VideoSoundtrack : IDisposable
{
    /// <summary>The longest start-up delay that is made up by skipping audio.</summary>
    private static readonly TimeSpan MaxCatchUp = TimeSpan.FromSeconds(2);

    private readonly Func<IAudioDecoder> _openDecoder;
    private readonly Func<IAudioSink?> _createSink;
    private readonly Lock _lock = new();
    private readonly AutoResetEvent _wake = new(false);

    private bool _running;
    private long _generation = -1;
    private TimeSpan _position;
    private long _requestedAt;
    private bool _disposed;
    private volatile int _volume = 100;
    private volatile bool _unavailable;
    private IAudioDecoder? _decoder;
    private IAudioSink? _sink;

    /// <param name="openDecoder">Opens the audio of the file. Called on the soundtrack's thread, once.</param>
    /// <param name="createSink">An unopened sink, or null when the machine has no audio output.</param>
    public VideoSoundtrack(Func<IAudioDecoder> openDecoder, Func<IAudioSink?> createSink)
    {
        _openDecoder = openDecoder ?? throw new ArgumentNullException(nameof(openDecoder));
        _createSink = createSink ?? throw new ArgumentNullException(nameof(createSink));
        new Thread(Run) { IsBackground = true, Name = "VideoSoundtrack", Priority = ThreadPriority.AboveNormal }.Start();
    }

    /// <summary>Output level, 0 to 100.</summary>
    public int Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0, 100);
    }

    /// <summary>True when the file has no audio to play or the machine cannot play it.</summary>
    public bool IsUnavailable => _unavailable;

    public void Follow(bool running, TimeSpan position, long generation)
    {
        lock (_lock)
        {
            if (_disposed || (running == _running && generation == _generation))
            {
                return;
            }

            _running = running;
            _generation = generation;
            _position = position;
            _requestedAt = Stopwatch.GetTimestamp();
        }

        _wake.Set();
    }

    private void Run()
    {
        try
        {
            Pump();
        }
        catch (Exception)
        {
            // A worker thread has no one to throw to; the picture goes on without sound.
            _unavailable = true;
        }
        finally
        {
            Close(ref _sink);
            var decoder = Interlocked.Exchange(ref _decoder, null);
            decoder?.Dispose();
        }
    }

    private void Pump()
    {
        var buffer = Array.Empty<byte>();
        long playing = -1;
        var paused = false;
        var ended = false;
        var heard = false;

        while (true)
        {
            bool running;
            long generation;
            TimeSpan position;
            long requestedAt;
            lock (_lock)
            {
                if (_disposed)
                {
                    return;
                }

                running = _running;
                generation = _generation;
                position = _position;
                requestedAt = _requestedAt;
            }

            if (generation != playing)
            {
                // What is queued belongs to the old place in the video.
                Close(ref _sink);
                playing = -1;
            }

            if (!running || (generation == playing && ended))
            {
                if (!running && _sink is { } held && !paused)
                {
                    held.Pause();
                    paused = true;
                }

                _wake.WaitOne();
                continue;
            }

            if (generation != playing)
            {
                playing = generation;
                paused = false;
                ended = false;
                var sink = Open(position, requestedAt);
                if (sink is null)
                {
                    ended = true;
                    continue;
                }

                var format = _decoder!.Format;
                buffer = new byte[Math.Max(format.BlockAlign, format.BytesPerSecond / 20)];
            }
            else if (paused)
            {
                _sink?.Resume();
                paused = false;
            }

            var read = _decoder!.Read(buffer);
            if (read <= 0)
            {
                _unavailable |= !heard && position == TimeSpan.Zero;
                ended = true;
                continue;
            }

            heard = true;
            PcmVolume.Apply(buffer.AsSpan(0, read), _volume);
            _sink?.Write(buffer.AsSpan(0, read));
        }
    }

    private IAudioSink? Open(TimeSpan position, long requestedAt)
    {
        var sink = _createSink();
        if (sink is null)
        {
            _unavailable = true;
            return null;
        }

        _sink = sink;
        if (_decoder is null)
        {
            _decoder = _openDecoder();
        }

        _decoder.TrySeek(position);
        sink.Open(_decoder.Format, null);
        Skip(_decoder, requestedAt);
        return sink;
    }

    /// <summary>Reads and drops the audio the picture has already passed while the decoder was starting.</summary>
    private static void Skip(IAudioDecoder decoder, long requestedAt)
    {
        var late = Stopwatch.GetElapsedTime(requestedAt);
        if (late > MaxCatchUp)
        {
            late = MaxCatchUp;
        }

        var remaining = decoder.Format.TimeToBytes(late);
        var scratch = new byte[Math.Max(decoder.Format.BlockAlign, 8192)];
        while (remaining > 0)
        {
            var read = decoder.Read(scratch.AsSpan(0, (int)Math.Min(remaining, scratch.Length)));
            if (read <= 0)
            {
                return;
            }

            remaining -= read;
        }
    }

    private static void Close(ref IAudioSink? sink)
    {
        var closing = Interlocked.Exchange(ref sink, null);
        try
        {
            closing?.Stop();
            closing?.Dispose();
        }
        catch (Exception)
        {
            // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        // Ends a write waiting on the device and a read waiting on ffmpeg.
        try
        {
            _sink?.Stop();
            _decoder?.Interrupt();
        }
        catch (Exception)
        {
            // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
        }

        // Not joined: this is called from a key handler, and the thread closes its sink and decoder on the way out.
        _wake.Set();
    }
}
