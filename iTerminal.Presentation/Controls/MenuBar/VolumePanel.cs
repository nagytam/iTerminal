using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.Voice;
using iTerminal.Presentation.Tasks;

namespace iTerminal.Presentation.Controls.MenuBar;

/// <summary>
/// The panel the volume widget opens while the pointer rests on it: the level with the controls to raise and lower it, mute and
/// stop, then the output device and the microphone to choose from. Every row is a clickable line; a click on a device chooses it.
/// It is built anew each time it opens, so its rows show the state at that moment.
/// </summary>
public sealed class VolumePanel : iConsole.Controls.Control
{
    /// <summary>The inside of the panel, in columns.</summary>
    public const int ContentWidth = 40;

    internal const int VolumeStep = 5;
    private const int BarWidth = 20;

    private readonly IMusicPlayerService _player;
    private readonly IAudioDeviceService? _audioDevices;
    private readonly IMicrophoneDeviceService? _microphones;
    private readonly TaskManager _taskManager;

    public VolumePanel(
        IMusicPlayerService player,
        IAudioDeviceService? audioDevices,
        IMicrophoneDeviceService? microphones,
        TaskManager taskManager,
        IThemeService themeService)
        : base(themeService)
    {
        _player = player;
        _audioDevices = audioDevices;
        _microphones = microphones;
        _taskManager = taskManager;
        ViewSize = new Size(ContentWidth, Lines().Count);
    }

    /// <summary>A row of text and what a click on it does. <paramref name="Click"/> gets the column clicked.</summary>
    internal sealed record Line(string Text, Func<int, Task>? Click = null, bool IsSelected = false);

    /// <summary>The rows, top to bottom, for the state now. The device rows are the ones the panel lists when it opened.</summary>
    internal List<Line> Lines()
    {
        List<Line> lines = [];

        lines.Add(new Line(" " + string.Format(UiText.Get("Music.Volume", "Volume {0}%"), _player.Volume)));

        // " [-] [####....] [+]": the minus sign starts after the leading space, the plus sign after the bar and one space.
        string minus = "[-]";
        string plus = "[+]";
        string bar = Bar(_player.Volume);
        int plusStart = 1 + minus.Length + 1 + bar.Length + 1;
        lines.Add(new Line(
            $" {minus} {bar} {plus}",
            column =>
            {
                if (column >= 1 && column < 1 + minus.Length)
                {
                    ChangeVolume(-VolumeStep);
                }
                else if (column >= plusStart && column < plusStart + plus.Length)
                {
                    ChangeVolume(VolumeStep);
                }

                return Task.CompletedTask;
            }));

        string mute = "[" + UiText.Get("Indicator.Mute", "Mute") + "]";
        string muted = "[" + UiText.Get("Indicator.Unmute", "Unmute") + "]";
        string muteLabel = _player.IsMuted ? muted : mute;
        string stop = "[" + UiText.Get("Indicator.Stop", "Stop") + "]";
        int stopStart = 1 + muteLabel.Length + 2;
        lines.Add(new Line(
            $" {muteLabel}  {stop}",
            async column =>
            {
                if (column < 1 + muteLabel.Length)
                {
                    _player.IsMuted = !_player.IsMuted;
                }
                else if (column >= stopStart && column < stopStart + stop.Length)
                {
                    await _taskManager.Add(new MusicStopTask(_player));
                }
            }));

        lines.Add(new Line(string.Empty));
        lines.Add(new Line(" " + UiText.Get("Volume.OutputDevice", "Output device")));
        if (_audioDevices is not null)
        {
            string systemDefault = UiText.Get("Volume.SystemDefault", "System default");
            bool isDefault = string.IsNullOrEmpty(_player.DeviceId);
            lines.Add(DeviceLine(systemDefault, isDefault, () => _player.SetDevice(null)));
            foreach (var device in _audioDevices.GetDevices())
            {
                string id = device.Id;
                bool isSelected = string.Equals(_player.DeviceId, id, StringComparison.Ordinal);
                lines.Add(DeviceLine(device.Name, isSelected, () => _player.SetDevice(id)));
            }
        }

        if (_microphones is not null)
        {
            lines.Add(new Line(string.Empty));
            lines.Add(new Line(" " + UiText.Get("Volume.Microphone", "Microphone")));
            string? selected = _microphones.SelectedName;
            lines.Add(DeviceLine(UiText.Get("Volume.SystemDefault", "System default"), string.IsNullOrEmpty(selected), () => _microphones.Select(null)));
            foreach (var name in _microphones.GetDeviceNames())
            {
                bool isSelected = string.Equals(selected, name, StringComparison.OrdinalIgnoreCase);
                lines.Add(DeviceLine(name, isSelected, () => _microphones.Select(name)));
            }
        }

        return lines;
    }

    private static Line DeviceLine(string name, bool isSelected, Action choose) =>
        new(
            (isSelected ? " (*) " : " ( ) ") + name,
            _ =>
            {
                choose();
                return Task.CompletedTask;
            },
            isSelected);

    /// <summary>Raises or lowers the level and keeps it in 0 to 100.</summary>
    private void ChangeVolume(int delta) => _player.Volume = Math.Clamp(_player.Volume + delta, 0, 100);

    private static string Bar(int volume)
    {
        int filled = (int)Math.Round(Math.Clamp(volume, 0, 100) * BarWidth / 100.0);
        return "[" + new string('#', filled) + new string('.', BarWidth - filled) + "]";
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!IsEnabled || !IsVisible || !AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            return await base.HandleMouseEventAsync(mouseEvent);
        }

        // The wheel turns the level wherever it is over the panel, as it does over the widget.
        if (mouseEvent.WheelDelta != 0)
        {
            ChangeVolume(mouseEvent.WheelDelta * VolumeStep);
            GetRootControl().Refresh();
            StateHasChanged();
            return true;
        }

        if (!mouseEvent.LeftClicked)
        {
            return true;
        }

        var lines = Lines();
        int row = (int)(mouseEvent.Position.Y - AbsolutePosition.Y);
        int column = (int)(mouseEvent.Position.X - AbsolutePosition.X);
        if (row >= 0 && row < lines.Count && lines[row].Click is { } click)
        {
            await click(column);
            GetRootControl().Refresh();
            StateHasChanged();
        }

        return true;
    }

    public override void Draw(IBuffer buffer)
    {
        var colorScheme = ThemeService.CurrentColorScheme;
        var lines = Lines();
        for (int row = 0; row < ViewSize.Height; row++)
        {
            string text = row < lines.Count ? lines[row].Text : string.Empty;
            bool isSelected = row < lines.Count && lines[row].IsSelected;
            var foreground = isSelected ? colorScheme.SelectedForeground : colorScheme.Foreground;
            var background = isSelected ? colorScheme.SelectedBackground : colorScheme.Background;
            var fitted = (text.Shrink((int)ViewSize.Width) ?? string.Empty).ExpandRight((int)ViewSize.Width);
            buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + row), new Size(ViewSize.Width, 1), new ConxelString(fitted, foreground, background));
        }
    }
}
