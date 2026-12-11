using iConsole.Media.Speech;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Voice;
using iTerminal.Domain.Data;

namespace iTerminal.Infrastructure.Services.Voice;

/// <summary>Lists the recording devices and keeps the chosen one in the settings, under <see cref="Settings.MicrophoneDeviceName"/>.</summary>
public sealed class MicrophoneDeviceService(ISettingsService settingsService) : IMicrophoneDeviceService
{
    // The driver's list is read once: it is not expected to change while the app runs, and the readers are on the render thread.
    private readonly Lazy<IReadOnlyList<MicrophoneDevice>> _devices = new(MicrophoneDevices.List);

    public IReadOnlyList<string> GetDeviceNames() => [.. _devices.Value.Select(device => device.Name)];

    public string? SelectedName
    {
        get
        {
            var name = settingsService.Get(Settings.MicrophoneDeviceName);
            return string.IsNullOrWhiteSpace(name) ? null : name;
        }
    }

    public void Select(string? name) => settingsService.Set(Settings.MicrophoneDeviceName, name ?? string.Empty);
}
