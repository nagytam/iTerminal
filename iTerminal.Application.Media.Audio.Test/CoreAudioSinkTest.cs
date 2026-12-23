using iTerminal.Application.Media.Audio;
using iTerminal.Application.Media.Audio.Sinks;

namespace iTerminal.Application.Media.Audio.Test;

/// <summary>
/// Plays a quarter second of silence through the real AudioQueue of macOS. Elsewhere there is no CoreAudio to test, so the test
/// is inconclusive there.
/// </summary>
[TestClass]
[DoNotParallelize]
public class CoreAudioSinkTest
{
    [TestMethod]
    public void Write_QueuesSilenceAndDrainsWithoutError()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Assert.Inconclusive("CoreAudio runs on macOS only.");
        }

        var format = new PcmFormat(44100, 2);
        var silence = new byte[format.BytesPerSecond / 4];

        using var sink = new CoreAudioSink();
        sink.Open(format, null);
        int written = sink.Write(silence);
        sink.Drain();

        Assert.AreEqual(silence.Length, written);
        Assert.AreEqual(TimeSpan.Zero, sink.BufferedDuration);
    }

    [TestMethod]
    public void Backend_OffersTheDefaultOutputOnMacOsOnly()
    {
        var devices = new CoreAudioOutputBackend().GetDevices();

        Assert.AreEqual(OperatingSystem.IsMacOS() ? 1 : 0, devices.Count);
    }
}
