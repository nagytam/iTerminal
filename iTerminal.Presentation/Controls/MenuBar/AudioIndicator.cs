using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Media.Audio;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The audio widget in the menu bar: Mute or Unmute for the player's output, then the output device and the input
/// (microphone) device in use. A click on Mute toggles the mute; a click on a device name moves to the next device of
/// its list, the same choice the Audio settings tab makes, and it is saved at once.
/// </summary>
public class AudioIndicator(
    IMusicPlayerService musicPlayerService,
    AudioMenuState audioMenuState,
    ISettingsService settingsService,
    IThemeService themeService) : iConsole.Controls.Control(themeService), IHoverPanelSource
{
    internal const int MuteWidth = 8;
    internal const int OutputWidth = 10;
    internal const int InputWidth = 8;
    internal const int Separator = 1;

    /// <summary>The whole widget: Mute, a separator, the output device, a separator and the input device.</summary>
    public const int Width = MuteWidth + Separator + OutputWidth + Separator + InputWidth;

    private readonly IMusicPlayerService _musicPlayerService = musicPlayerService;
    private readonly AudioMenuState _audioMenuState = audioMenuState;
    private readonly ISettingsService _settingsService = settingsService;

    /// <summary>The text to draw, fitted to <paramref name="width"/>: each region keeps its own width, so a change of name does not move the rest.</summary>
    internal string Describe(int width)
    {
        string mute = _musicPlayerService.IsMuted
            ? UiText.Get("Indicator.Unmute", "Unmute")
            : UiText.Get("Indicator.Mute", "Mute");
        string output = NameOf(_audioMenuState.Outputs, _musicPlayerService.DeviceId);
        string input = NameOf(_audioMenuState.Inputs, _settingsService.Get(Settings.MicrophoneInputDeviceId));

        string text = Fit(mute, MuteWidth) + new string(' ', Separator) + Fit(output, OutputWidth) + new string(' ', Separator) + Fit(input, InputWidth);
        return text.ExpandRight(width);
    }

    /// <summary>Whether the output is muted, and the output and input devices in use, in full.</summary>
    public iConsole.Controls.Control CreateHoverPanel()
    {
        List<string> lines =
        [
            string.Format(UiText.Get("Hover.Audio.Output", "Output: {0}"), NameOf(_audioMenuState.Outputs, _musicPlayerService.DeviceId)),
            string.Format(UiText.Get("Hover.Audio.Input", "Input: {0}"), NameOf(_audioMenuState.Inputs, _settingsService.Get(Settings.MicrophoneInputDeviceId))),
        ];
        if (_musicPlayerService.IsMuted)
        {
            lines.Add(UiText.Get("Hover.Audio.Muted", "The output is muted."));
        }

        return new iConsole.Controls.HoverInfoPanel(lines, ThemeService);
    }

    /// <summary>The name of the device chosen by <paramref name="selectedId"/>; the default entry when none is chosen or the chosen one is gone.</summary>
    internal static string NameOf(IReadOnlyList<AudioDevice> devices, string? selectedId)
    {
        AudioDevice? device = devices.FirstOrDefault(candidate => candidate.Id == (selectedId ?? string.Empty)) ?? devices.FirstOrDefault();
        return device?.Name ?? UiText.Get("Indicator.DefaultDevice", "Default");
    }

    private static string Fit(string text, int width) => (text.Shrink(width) ?? string.Empty).ExpandRight(width);

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!mouseEvent.LeftClicked || !IsEnabled || !IsVisible || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        int column = (int)(mouseEvent.Position.X - AbsolutePosition.X);
        if (column < MuteWidth)
        {
            _musicPlayerService.IsMuted = !_musicPlayerService.IsMuted;
        }
        else if (column >= MuteWidth + Separator && column < MuteWidth + Separator + OutputWidth)
        {
            NextOutput();
        }
        else if (column >= MuteWidth + Separator + OutputWidth + Separator)
        {
            NextInput();
        }

        StateHasChanged();
        return true;
    }

    /// <summary>Moves the output to the next device of the list, wrapping round; the player switches at once, as the settings tab does.</summary>
    internal void NextOutput()
    {
        IReadOnlyList<AudioDevice> devices = _audioMenuState.Outputs;
        if (devices.Count == 0)
        {
            return;
        }

        AudioDevice device = Next(devices, _musicPlayerService.DeviceId);
        _settingsService.Set(Settings.MusicOutputDeviceId, device.Id);
        _musicPlayerService.SetDevice(device.Id);
    }

    /// <summary>Moves the microphone to the next device of the list; the voice input reads it when the next recording starts.</summary>
    internal void NextInput()
    {
        IReadOnlyList<AudioDevice> devices = _audioMenuState.Inputs;
        if (devices.Count == 0)
        {
            return;
        }

        AudioDevice device = Next(devices, _settingsService.Get(Settings.MicrophoneInputDeviceId));
        _settingsService.Set(Settings.MicrophoneInputDeviceId, device.Id);
    }

    /// <summary>
    /// The device after the one chosen. When the chosen one is not listed, the widget shows the default (the first entry),
    /// so the device after that is the next one.
    /// </summary>
    internal static AudioDevice Next(IReadOnlyList<AudioDevice> devices, string? selectedId)
    {
        int index = devices.ToList().FindIndex(candidate => candidate.Id == (selectedId ?? string.Empty));
        int next = index < 0 ? 1 : index + 1;
        return devices[next % devices.Count];
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var text = new ConxelString(Describe((int)ViewSize.Width), colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, text);
    }
}
