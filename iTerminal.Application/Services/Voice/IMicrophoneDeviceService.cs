namespace iTerminal.Application.Services.Voice;

/// <summary>
/// The microphone that voice input records from. The choice is kept by name, since a device's number changes when another is
/// plugged in; a name that is no longer there records from the system default. The readers answer from the driver's list and
/// open no device.
/// </summary>
public interface IMicrophoneDeviceService
{
    /// <summary>The names of the recording devices the system lists. Empty where the system lists none and records from the default.</summary>
    IReadOnlyList<string> GetDeviceNames();

    /// <summary>The chosen microphone's name, or null for the system default.</summary>
    string? SelectedName { get; }

    /// <summary>Chooses a microphone by name, or the system default for null.</summary>
    void Select(string? name);
}
