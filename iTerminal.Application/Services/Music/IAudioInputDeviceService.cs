using iTerminal.Application.Media.Audio;

namespace iTerminal.Application.Services.Music;

/// <summary>
/// The microphones the voice input can record from, for the Audio settings tab. The first entry is the system default, with an
/// empty <see cref="AudioDevice.Id"/>. Enumeration may run a child program, so callers take it off the render and key paths.
/// Implementations never throw: a machine that lists nothing still gets the default entry.
/// </summary>
public interface IAudioInputDeviceService
{
    /// <summary>The microphones of this machine, default first.</summary>
    IReadOnlyList<AudioDevice> GetDevices();
}
