using System.Runtime.InteropServices;

namespace iTerminal.Application.Media.Audio;

/// <summary>Software volume for signed 16-bit PCM, shared by the music player and the video soundtrack.</summary>
public static class PcmVolume
{
    /// <summary>
    /// Scales samples in place, volume 0 to 100. The curve is quadratic rather than linear because loudness is
    /// perceived roughly logarithmically: a linear slider spends most of its travel sounding loud.
    /// </summary>
    public static void Apply(Span<byte> pcm, int volume)
    {
        if (volume >= 100)
        {
            return;
        }

        if (volume <= 0)
        {
            pcm.Clear();
            return;
        }

        var gain = volume / 100.0;
        gain *= gain;

        var samples = MemoryMarshal.Cast<byte, short>(pcm);
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = (short)(samples[i] * gain);
        }
    }
}
