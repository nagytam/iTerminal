using iTerminal.Application.Media.Audio;

namespace iTerminal.Application.Services.Music;

/// <summary>
/// The output and input devices the menu bar's audio widget lists, as the last background read found them. Written by
/// <c>AudioDeviceJob</c> and read on the UI thread, so the widget never waits for an enumeration, which may run a child program.
/// </summary>
public sealed class AudioMenuState
{
    private volatile IReadOnlyList<AudioDevice> _outputs = [];
    private volatile IReadOnlyList<AudioDevice> _inputs = [];

    /// <summary>Output devices, default first. Empty until the first read has finished.</summary>
    public IReadOnlyList<AudioDevice> Outputs => _outputs;

    /// <summary>Input devices, default first. Empty until the first read has finished.</summary>
    public IReadOnlyList<AudioDevice> Inputs => _inputs;

    /// <summary>Records the outcome of a read.</summary>
    public void Report(IReadOnlyList<AudioDevice> outputs, IReadOnlyList<AudioDevice> inputs)
    {
        _outputs = outputs;
        _inputs = inputs;
    }
}
