using iTerminal.Application.Media.Audio;
using iTerminal.Application.Media.Speech;
using iTerminal.Application.Services.Music;

namespace iTerminal.Infrastructure.Services.Music;

/// <summary>Lists the microphones through <see cref="MicrophoneDevices"/>, the same enumeration the recorders use.</summary>
public sealed class AudioInputDeviceService : IAudioInputDeviceService
{
    public IReadOnlyList<AudioDevice> GetDevices() =>
        MicrophoneDevices.GetDevices()
            .Select(device => new AudioDevice(device.Id, device.Name, device.Backend) { IsDefault = device.IsDefault })
            .ToList();
}
