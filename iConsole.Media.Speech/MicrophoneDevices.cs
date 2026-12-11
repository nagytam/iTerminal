namespace iConsole.Media.Speech;

/// <summary>A recording device of this machine. The name is what a setting keeps: the index changes when another device is plugged in.</summary>
public sealed record MicrophoneDevice(int Index, string Name);

/// <summary>
/// The recording devices of this machine. waveIn lists them on Windows. The other systems record through the default device
/// only (parecord, arecord, ffmpeg), so they list none, and the recorder uses the default.
/// </summary>
public static class MicrophoneDevices
{
    /// <summary>The devices, in the order the system numbers them. Reads the driver's list; it opens no device.</summary>
    public static IReadOnlyList<MicrophoneDevice> List() => OperatingSystem.IsWindows() ? WinMmMicrophoneCapture.Devices() : [];

    /// <summary>The index of the device with <paramref name="name"/>, or null when it is not there (unplugged, or no name chosen).</summary>
    public static int? IndexOf(string? name, IReadOnlyList<MicrophoneDevice> devices)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return devices.FirstOrDefault(device => string.Equals(device.Name, name, StringComparison.OrdinalIgnoreCase))?.Index;
    }
}
