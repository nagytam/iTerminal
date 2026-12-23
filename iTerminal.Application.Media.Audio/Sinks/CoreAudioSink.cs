using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace iTerminal.Application.Media.Audio.Sinks;

/// <summary>macOS output backend: CoreAudio's AudioQueue, the same API the system's own players use. Used on macOS only.</summary>
public sealed class CoreAudioOutputBackend : IAudioOutputBackend
{
    public string Name => "CoreAudio";

    public int Priority => 0;

    public bool IsAvailable() => OperatingSystem.IsMacOS() && CoreAudioSink.IsAvailable();

    /// <summary>
    /// Only the system default output is listed: AudioQueue opens the default device when none is named, and enumerating the others
    /// needs AudioObject calls that are not made here yet.
    /// </summary>
    public IReadOnlyList<AudioDevice> GetDevices() =>
        OperatingSystem.IsMacOS() ? [new AudioDevice(string.Empty, "Default output", Name) { IsDefault = true }] : [];

    public IAudioSink CreateSink()
    {
        if (!OperatingSystem.IsMacOS())
        {
            throw new PlatformNotSupportedException("The CoreAudio backend only runs on macOS.");
        }

        return new CoreAudioSink();
    }
}

/// <summary>
/// Output through an AudioQueue of signed 16-bit linear PCM. The queue's own callback hands back each buffer once it has played; a
/// semaphore counts the free buffers, so <see cref="Write"/> blocks for as long as the device is busy, as the pump expects.
///
/// <para>The buffers are about 80 ms each, four of them. <see cref="Stop"/> may be called from another thread: it stops the queue,
/// which returns every buffer through the callback and so releases a waiting <see cref="Write"/>.</para>
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class CoreAudioSink : IAudioSink
{
    private const string AudioToolbox = "/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";

    private const int BufferCount = 4;
    private const int BufferMilliseconds = 80;
    private const int WaitSliceMilliseconds = 50;

    /// <summary>'lpcm': linear PCM.</summary>
    private const uint LinearPcmFormatId = 0x6C70636D;
    /// <summary>Signed integer, packed: the layout of s16le.</summary>
    private const uint SignedPackedFlags = 0x4 | 0x8;

    // AudioQueueBuffer, 64-bit: the data pointer at 8 and the byte size at 16 (the capacity, at 0, is only read by the queue).
    private const int BufferDataOffset = 8;
    private const int BufferByteSizeOffset = 16;

    /// <summary>The C callback the queue calls when it has finished with a buffer. Held in a static field so it outlives every queue.</summary>
    private static readonly OutputCallback BufferDone = OnBufferDone;

    private readonly Lock _syncLock = new();
    private ConcurrentQueue<IntPtr> _freeList = new();
    private SemaphoreSlim _freeBuffers = new(0, BufferCount);

    private IntPtr _queue;
    private IntPtr _gcHandle;
    private byte[] _staging = [];
    private int _bufferBytes;
    private PcmFormat _format;
    private long _queuedBytes;
    private volatile bool _stopped;
    private bool _started;
    private bool _paused;

    public static bool IsAvailable() => OperatingSystem.IsMacOS() && NativeLibrary.TryLoad(AudioToolbox, out _);

    public TimeSpan BufferedDuration => _format.IsValid ? _format.BytesToTime(Interlocked.Read(ref _queuedBytes)) : TimeSpan.Zero;

    public void Open(PcmFormat format, string? deviceId)
    {
        if (!format.IsValid)
        {
            throw new ArgumentException("Invalid PCM format.", nameof(format));
        }

        Close();

        var description = new AudioStreamBasicDescription
        {
            SampleRate = format.SampleRate,
            FormatId = LinearPcmFormatId,
            FormatFlags = SignedPackedFlags,
            BytesPerPacket = (uint)format.BlockAlign,
            FramesPerPacket = 1,
            BytesPerFrame = (uint)format.BlockAlign,
            ChannelsPerFrame = (uint)format.Channels,
            BitsPerChannel = PcmFormat.BitsPerSample,
        };

        // A null device means the system default output, which is the only one this sink offers.
        _gcHandle = GCHandle.ToIntPtr(GCHandle.Alloc(this));
        int status = AudioQueueNewOutput(ref description, Marshal.GetFunctionPointerForDelegate(BufferDone), _gcHandle, IntPtr.Zero, IntPtr.Zero, 0, out IntPtr queue);
        if (status != 0)
        {
            FreeGcHandle();
            throw new InvalidOperationException($"Could not open the audio output (AudioQueueNewOutput returned {status}).");
        }

        lock (_syncLock)
        {
            _queue = queue;
            _format = format;
            _stopped = false;
            _started = false;
            _paused = false;
            _bufferBytes = Math.Max(format.BlockAlign, format.BytesPerSecond * BufferMilliseconds / 1000);
            _bufferBytes -= _bufferBytes % format.BlockAlign;
            _staging = new byte[_bufferBytes];
            _freeList = new ConcurrentQueue<IntPtr>();
            for (int i = 0; i < BufferCount; i++)
            {
                if (AudioQueueAllocateBuffer(queue, (uint)_bufferBytes, out IntPtr buffer) != 0)
                {
                    AudioQueueDispose(queue, 1);
                    _queue = IntPtr.Zero;
                    FreeGcHandle();
                    throw new InvalidOperationException("Could not allocate an audio buffer.");
                }

                _freeList.Enqueue(buffer);
            }

            _freeBuffers = new SemaphoreSlim(BufferCount, BufferCount);
            Interlocked.Exchange(ref _queuedBytes, 0);
        }
    }

    public int Write(ReadOnlySpan<byte> pcm)
    {
        var written = 0;
        while (written < pcm.Length)
        {
            if (!WaitForFreeBuffer(out IntPtr buffer))
            {
                break;
            }

            int chunk;
            lock (_syncLock)
            {
                chunk = Math.Min(_bufferBytes, pcm.Length - written);
                chunk -= chunk % _format.BlockAlign;
                if (_queue == IntPtr.Zero || chunk <= 0)
                {
                    ReturnFree(buffer);
                    break;
                }

                // Staged through a reusable array, as the Windows sink does: no allocation per write during playback.
                pcm.Slice(written, chunk).CopyTo(_staging);
                Marshal.Copy(_staging, 0, Marshal.ReadIntPtr(buffer, BufferDataOffset), chunk);
                Marshal.WriteInt32(buffer, BufferByteSizeOffset, chunk);

                // Counted before the enqueue: the callback may return the buffer at once, and it takes the count back.
                Interlocked.Add(ref _queuedBytes, chunk);
                if (AudioQueueEnqueueBuffer(_queue, buffer, 0, IntPtr.Zero) != 0)
                {
                    Interlocked.Add(ref _queuedBytes, -chunk);
                    ReturnFree(buffer);
                    break;
                }

                StartIfNeeded();
            }

            written += chunk;
        }

        return written;
    }

    /// <summary>Gives back a buffer taken by <see cref="WaitForFreeBuffer"/> that was not queued.</summary>
    private void ReturnFree(IntPtr buffer)
    {
        _freeList.Enqueue(buffer);
        _freeBuffers.Release();
    }

    /// <summary>Waits for a buffer the queue has finished with. Returns false when the sink was stopped or closed.</summary>
    private bool WaitForFreeBuffer(out IntPtr buffer)
    {
        buffer = IntPtr.Zero;
        SemaphoreSlim free = _freeBuffers;
        while (!_stopped)
        {
            if (free.Wait(WaitSliceMilliseconds))
            {
                if (_freeList.TryDequeue(out buffer))
                {
                    return true;
                }

                free.Release();
                return false;
            }
        }

        return false;
    }

    /// <summary>Starts the queue at the first buffer queued. Called under the lock.</summary>
    private void StartIfNeeded()
    {
        if (!_started && !_paused)
        {
            _started = AudioQueueStart(_queue, IntPtr.Zero) == 0;
        }
    }

    public void Drain()
    {
        // Every buffer comes back through the callback once it has played; all of them back means nothing is left to hear.
        while (!_stopped && _freeBuffers.CurrentCount < BufferCount)
        {
            Thread.Sleep(WaitSliceMilliseconds);
        }
    }

    public void Flush()
    {
        lock (_syncLock)
        {
            if (_queue != IntPtr.Zero)
            {
                AudioQueueReset(_queue);
            }
        }
    }

    public void Stop()
    {
        _stopped = true;
        lock (_syncLock)
        {
            if (_queue != IntPtr.Zero)
            {
                AudioQueueStop(_queue, 1);
            }
        }
    }

    public void Pause()
    {
        lock (_syncLock)
        {
            _paused = true;
            if (_queue != IntPtr.Zero && _started)
            {
                AudioQueuePause(_queue);
            }
        }
    }

    public void Resume()
    {
        lock (_syncLock)
        {
            _paused = false;
            if (_queue != IntPtr.Zero && _started)
            {
                AudioQueueStart(_queue, IntPtr.Zero);
            }
            else if (_queue != IntPtr.Zero)
            {
                StartIfNeeded();
            }
        }
    }

    public void Dispose()
    {
        Close();
    }

    private void Close()
    {
        // A writer waiting for a buffer sees the stop within one wait slice and returns.
        _stopped = true;
        lock (_syncLock)
        {
            if (_queue != IntPtr.Zero)
            {
                // Immediate: the callback is not called again once the queue is disposed, so the handle below can be freed.
                AudioQueueDispose(_queue, 1);
                _queue = IntPtr.Zero;
                _freeList = new ConcurrentQueue<IntPtr>();
                _started = false;
                Interlocked.Exchange(ref _queuedBytes, 0);
            }
        }

        FreeGcHandle();
    }

    private void FreeGcHandle()
    {
        if (_gcHandle != IntPtr.Zero)
        {
            GCHandle.FromIntPtr(_gcHandle).Free();
            _gcHandle = IntPtr.Zero;
        }
    }

    /// <summary>Called by the queue on its own thread when a buffer has played. Returns it to the free list.</summary>
    private static void OnBufferDone(IntPtr userData, IntPtr queue, IntPtr buffer)
    {
        if (userData == IntPtr.Zero || GCHandle.FromIntPtr(userData).Target is not CoreAudioSink sink)
        {
            return;
        }

        // No lock here: the queue may call this while Stop or Dispose holds one and waits for the queue.
        int played = Marshal.ReadInt32(buffer, BufferByteSizeOffset);
        Interlocked.Add(ref sink._queuedBytes, -played);
        sink._freeList.Enqueue(buffer);
        sink._freeBuffers.Release();
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void OutputCallback(IntPtr userData, IntPtr queue, IntPtr buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioStreamBasicDescription
    {
        public double SampleRate;
        public uint FormatId;
        public uint FormatFlags;
        public uint BytesPerPacket;
        public uint FramesPerPacket;
        public uint BytesPerFrame;
        public uint ChannelsPerFrame;
        public uint BitsPerChannel;
        public uint Reserved;
    }

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueNewOutput(ref AudioStreamBasicDescription format, IntPtr callback, IntPtr userData, IntPtr runLoop, IntPtr runLoopMode, uint flags, out IntPtr queue);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueAllocateBuffer(IntPtr queue, uint byteSize, out IntPtr buffer);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueEnqueueBuffer(IntPtr queue, IntPtr buffer, uint packetDescriptionCount, IntPtr packetDescriptions);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueStart(IntPtr queue, IntPtr startTime);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueuePause(IntPtr queue);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueStop(IntPtr queue, byte immediate);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueReset(IntPtr queue);

    [DllImport(AudioToolbox)]
    private static extern int AudioQueueDispose(IntPtr queue, byte immediate);
}
