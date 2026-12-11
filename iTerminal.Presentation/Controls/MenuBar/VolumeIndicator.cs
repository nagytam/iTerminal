using iConsole.Buffers;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.Voice;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The audio widget in the top-right bar: the output level, or Muted, or No audio. A click mutes or unmutes, and the wheel turns the
/// level. Resting the pointer on it opens <see cref="VolumePanel"/>, which holds the volume controls, stop, and the output device and
/// microphone to choose from. It replaces the music widget that had only stop and mute. The bar owns its
/// <see cref="iConsole.Controls.Control.IsVisible"/>; this control only draws and handles input, and polls the player on idle.
/// </summary>
public class VolumeIndicator(
    IMusicPlayerService musicPlayerService,
    IAudioDeviceService? audioDeviceService,
    IMicrophoneDeviceService? microphoneDeviceService,
    TaskManager taskManager,
    IThemeService themeService) : iConsole.Controls.Control(themeService), IHoverPanelSource
{
    /// <summary>The whole widget, in columns.</summary>
    public const int Width = 10;

    private readonly IMusicPlayerService _musicPlayerService = musicPlayerService;
    private readonly IAudioDeviceService? _audioDeviceService = audioDeviceService;
    private readonly IMicrophoneDeviceService? _microphoneDeviceService = microphoneDeviceService;
    private readonly TaskManager _taskManager = taskManager;

    // The text the widget last drew, so an idle pass repaints it only when the level or the mute state changed.
    private string _shown = string.Empty;

    /// <summary>The text to draw, fitted to <paramref name="width"/>.</summary>
    internal string Describe(int width)
    {
        string text = _musicPlayerService.IsMuted
            ? UiText.Get("Volume.Muted", "Muted")
            : _audioDeviceService is { HasAudioOutput: false }
                ? UiText.Get("Volume.NoAudio", "No audio")
                : string.Format(UiText.Get("Volume.Short", "Vol {0}%"), _musicPlayerService.Volume);

        return (text.Shrink(width) ?? string.Empty).ExpandRight(width);
    }

    public iConsole.Controls.Control CreateHoverPanel() => new VolumePanel(_musicPlayerService, _audioDeviceService, _microphoneDeviceService, _taskManager, ThemeService);

    public override void OnIdle()
    {
        base.OnIdle();
        string text = Describe((int)ViewSize.Width);
        if (text != _shown)
        {
            StateHasChanged();
        }
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!IsEnabled || !IsVisible || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        if (mouseEvent.WheelDelta != 0)
        {
            _musicPlayerService.Volume = Math.Clamp(_musicPlayerService.Volume + mouseEvent.WheelDelta * VolumePanel.VolumeStep, 0, 100);
            StateHasChanged();
            return true;
        }

        if (mouseEvent.LeftClicked)
        {
            _musicPlayerService.IsMuted = !_musicPlayerService.IsMuted;
            StateHasChanged();
        }

        return true;
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        _shown = Describe((int)ViewSize.Width);
        var text = new ConxelString(_shown, colorScheme.Foreground, colorScheme.Background);
        buffer.Write(ZOrder, AbsolutePosition, ViewSize, text);
    }
}
