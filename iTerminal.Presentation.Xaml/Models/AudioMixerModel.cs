using iConsole.Localization;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The kinds of line in the audio widget's popup.</summary>
public enum AudioMixerRowKind
{
    Mute,
    Volume,
    OutputHeader,
    Output,
    InputHeader,
    Input,
}

/// <summary>
/// One line of the popup. A device line carries its <see cref="DeviceId"/>; an empty id is the system default, as the settings keep it.
/// </summary>
public sealed record AudioMixerRow(AudioMixerRowKind Kind, string Text, string DeviceId = "", bool IsDefault = false);

/// <summary>
/// The sound control behind the menu bar's audio widget, as macOS's Sound menu has it: mute, volume, and the output and input devices.
/// It moves the player's own volume and mute, the ones the music panel uses, and the two device settings, so a choice made here is
/// the choice everywhere. The device lines are fixed when the model is made; the popup is made again on each opening, so it lists
/// what the background scan has found by then. The checks on the lines are read live, so they follow a change made elsewhere.
/// </summary>
public sealed class AudioMixerModel
{
    /// <summary>How far one key press moves the volume, in percent.</summary>
    public const int VolumeStep = 5;

    private readonly IMusicPlayerService _player;
    private readonly ISettingsService _settings;
    private readonly IReadOnlyList<AudioMixerRow> _rows;
    private int _selected;

    public AudioMixerModel(IMusicPlayerService player, ISettingsService settings, AudioMenuState devices)
    {
        _player = player;
        _settings = settings;
        _rows = Lines(devices);
        _selected = _rows.ToList().FindIndex(Selectable);
    }

    /// <summary>The lines, top to bottom. Headers are shown but cannot be selected.</summary>
    public IReadOnlyList<AudioMixerRow> Rows => _rows;

    /// <summary>The highlighted line, or -1 when there is none.</summary>
    public int Selected => _selected;

    /// <summary>The output level, 0 to 100.</summary>
    public int Volume => _player.Volume;

    /// <summary>Whether the output is silenced.</summary>
    public bool IsMuted => _player.IsMuted;

    /// <summary>Whether a line is a choice the user can make, which a header is not.</summary>
    public static bool Selectable(AudioMixerRow row) => row.Kind is not (AudioMixerRowKind.OutputHeader or AudioMixerRowKind.InputHeader);

    /// <summary>Whether the line shows its mark: the mute switch when muted, or the device in use.</summary>
    public bool IsChecked(AudioMixerRow row) => row.Kind switch
    {
        AudioMixerRowKind.Mute => _player.IsMuted,
        AudioMixerRowKind.Output => Matches(row, _player.DeviceId),
        AudioMixerRowKind.Input => Matches(row, _settings.Get(Settings.MicrophoneInputDeviceId)),
        _ => false,
    };

    /// <summary>Moves the highlight to the next choice in the direction, skipping headers; it stays put at either end.</summary>
    public void Move(int direction)
    {
        var next = _selected + Math.Sign(direction);
        while (next >= 0 && next < _rows.Count && !Selectable(_rows[next]))
        {
            next += Math.Sign(direction);
        }
        if (next >= 0 && next < _rows.Count)
        {
            _selected = next;
        }
    }

    /// <summary>Highlights a line by its index; a header or an index out of range is ignored.</summary>
    public void Select(int index)
    {
        if (index >= 0 && index < _rows.Count && Selectable(_rows[index]))
        {
            _selected = index;
        }
    }

    /// <summary>What Enter or a click does on the highlighted line: flips the mute, or picks the device.</summary>
    public void Activate()
    {
        if (_selected < 0)
        {
            return;
        }
        var row = _rows[_selected];
        switch (row.Kind)
        {
            case AudioMixerRowKind.Mute:
                _player.IsMuted = !_player.IsMuted;
                break;
            case AudioMixerRowKind.Output:
                _settings.Set(Settings.MusicOutputDeviceId, row.DeviceId);
                _player.SetDevice(row.DeviceId);
                break;
            case AudioMixerRowKind.Input:
                _settings.Set(Settings.MicrophoneInputDeviceId, row.DeviceId);
                break;
        }
    }

    /// <summary>Moves the volume by <paramref name="delta"/> percent, within 0 to 100.</summary>
    public void Adjust(int delta) => SetVolume(Volume + delta);

    /// <summary>Sets the volume from a position on the slider, where 0 is the left end and 1 the right.</summary>
    public void SetVolumeFraction(double fraction) => SetVolume((int)Math.Round(Math.Clamp(fraction, 0, 1) * 100));

    private void SetVolume(int volume) => _player.Volume = Math.Clamp(volume, 0, 100);

    private bool Matches(AudioMixerRow row, string? selected) =>
        string.IsNullOrEmpty(selected) ? row.IsDefault : row.DeviceId == selected;

    private static List<AudioMixerRow> Lines(AudioMenuState devices)
    {
        List<AudioMixerRow> rows =
        [
            new(AudioMixerRowKind.Mute, UiText.Get("Music.Mute", "Mute")),
            new(AudioMixerRowKind.Volume, UiText.Get("Audio.Volume", "Volume")),
            new(AudioMixerRowKind.OutputHeader, UiText.Get("Audio.Output", "Output")),
        ];
        AddDevices(rows, AudioMixerRowKind.Output, devices.Outputs);
        rows.Add(new(AudioMixerRowKind.InputHeader, UiText.Get("Audio.Input", "Input")));
        AddDevices(rows, AudioMixerRowKind.Input, devices.Inputs);
        return rows;
    }

    private static void AddDevices(List<AudioMixerRow> rows, AudioMixerRowKind kind, IReadOnlyList<AudioDevice> devices)
    {
        if (devices.Count == 0)
        {
            rows.Add(new(kind, UiText.Get("Indicator.DefaultDevice", "Default"), string.Empty, IsDefault: true));
            return;
        }
        foreach (var device in devices)
        {
            rows.Add(new(kind, device.DisplayName, device.Id, device.IsDefault));
        }
    }
}
