using iConsole.Controls;
using iConsole.Controls.StatusBar;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.SystemInfo;
using iTerminal.Domain.Data;
using Microsoft.Extensions.DependencyInjection;
using Color = iConsole.Display.Color;

namespace iTerminal.Presentation.Xaml.Controls;

/// <summary>
/// The menu bar with the indicators at its right: the clock, then the connection, the audio widget, the battery and the
/// running tasks, then the features' own. Each shows while its switch in the settings is on and the row has room for it.
/// </summary>
public sealed class IndicatorMenuBar(IThemeService themeService) : iConsole.Controls.MenuBar([], themeService)
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm:ss";
    private const int StopWidth = 6;
    private const int MuteWidth = 8;
    private const int OutputWidth = 10;
    private const int InputWidth = 8;
    // The column kept empty between the last menu title and the first indicator, so the status text never runs into the menu.
    private const int MenuGap = 1;

    private readonly List<(Control Control, Func<bool> IsWanted, int Width)> _fixed = [];
    private readonly List<XamlIndicator> _features = [];
    private ISettingsService? _settings;
    private Date? _clock;
    private string _shown = string.Empty;

    /// <summary>Creates the indicators from the application's services; one whose service is missing is left out.</summary>
    public void Attach(IServiceProvider services)
    {
        var settings = _settings = services.GetRequiredService<ISettingsService>();
        _clock = new Date(ThemeService, services.GetRequiredService<IDateTimeProviderService>());
        AddControl(_clock);
        // Right to left, next to the clock.
        if (services.GetService<InternetConnectivityService>() is { } connectivity)
        {
            AddFixed(Online(connectivity), Settings.IsOnlineIndicatorEnabled);
        }
        if (services.GetService<IMusicPlayerService>() is { } player && services.GetService<AudioMenuState>() is { } audio)
        {
            AddFixed(Audio(player, audio, settings), Settings.IsAudioIndicatorEnabled);
        }
        if (services.GetService<BatteryStatusService>() is { } battery)
        {
            AddFixed(Battery(battery), Settings.IsBatteryIndicatorEnabled);
        }
        var tasks = new iConsole.Controls.StatusBar.TaskStatus(services.GetRequiredService<TaskManager>(), ThemeService);
        AddControl(tasks);
        _fixed.Add((tasks, () => Switch(Settings.IsTaskIndicatorEnabled), 10));
        foreach (var indicator in services.GetServices<XamlIndicator>().OrderBy(indicator => indicator.Order))
        {
            _features.Add(indicator);
            AddControl(indicator);
        }
    }

    private void AddFixed(XamlIndicator indicator, string key)
    {
        AddControl(indicator);
        var wanted = indicator.IsWanted;
        _fixed.Add((indicator, () => Switch(key) && wanted(), indicator.Width));
    }

    private bool Switch(string key) => MenuBarIndicatorSettings.IsEnabled(_settings!, key);

    private string? ClockFormat => (Switch(Settings.IsDateIndicatorEnabled), Switch(Settings.IsTimeIndicatorEnabled)) switch
    {
        (true, true) => Date.DefaultFormat,
        (true, false) => DateFormat,
        (false, true) => TimeFormat,
        _ => null,
    };

    /// <summary>What the switches ask for now; the bar lays out again when it changes.</summary>
    private string Wanted() => ClockFormat + string.Concat(_fixed.Select(item => item.IsWanted() ? '1' : '0'))
        + string.Concat(_features.Select(item => item.IsWanted() ? '1' : '0'));

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (_clock is null || Parent is null)
        {
            return;
        }
        _shown = Wanted();
        var total = (int)Parent.ViewSize.Width;
        var format = ClockFormat;
        var clockWidth = format is null ? 0 : Math.Min(DateTime.UnixEpoch.ToString(format).Length, total);
        if (format is not null)
        {
            _clock.Format = format;
        }
        var menuWidth = MenuItems.Sum(item => item.Text.Length) + Math.Max(0, MenuItems.Count - 1);
        var room = total - clockWidth - menuWidth - MenuGap;
        var right = total - clockWidth;
        _clock.IsVisible = clockWidth > 0;
        _clock.Position = new Position(Math.Max(right, 0), 0);
        _clock.ViewSize = new Size(clockWidth, 1);

        void Place(Control control, int width)
        {
            right -= width;
            room -= width;
            control.IsVisible = true;
            control.Position = new Position(Math.Max(right, 0), 0);
            control.ViewSize = new Size(width, 1);
        }

        foreach (var (control, wanted, width) in _fixed)
        {
            if (wanted() && room >= width)
            {
                Place(control, width);
            }
            else
            {
                control.IsVisible = false;
            }
        }
        foreach (var indicator in _features)
        {
            if (indicator.IsWanted() && room >= indicator.Width)
            {
                Place(indicator, indicator.Width);
            }
            else
            {
                indicator.IsVisible = false;
            }
        }
    }

    public override void OnIdle()
    {
        base.OnIdle();
        if (_clock is not null && Wanted() != _shown)
        {
            OnInitializeLayout();
            GetRootControl()?.Refresh();
        }
    }

    private static string Fit(string text, int width) => (text.Shrink(width) ?? string.Empty).ExpandRight(width);

    private XamlIndicator Online(InternetConnectivityService connectivity) => new(ThemeService)
    {
        Width = 10,
        IsWanted = () => true,
        Describe = _ => (connectivity.IsOnline switch
        {
            true => UiText.Get("Indicator.Online", "Online"),
            false => UiText.Get("Indicator.Offline", "Offline"),
            null => UiText.Get("Indicator.Checking", "Checking"),
        }, null),
        Hover = () =>
        [
            UiText.Get("Hover.Online.Header", "Internet connection"),
            connectivity.IsOnline switch
            {
                true => UiText.Get("Hover.Online.Explain.Online", "The internet can be reached."),
                false => UiText.Get("Hover.Online.Explain.Offline", "No internet connection was found."),
                null => UiText.Get("Hover.Online.Explain.Checking", "Checking the connection."),
            },
        ],
    };

    private XamlIndicator Battery(BatteryStatusService battery) => new(ThemeService)
    {
        Width = 10,
        IsWanted = () => battery.IsAvailable,
        Describe = _ =>
        {
            if (battery.Reading is not { } reading)
            {
                return (string.Empty, null);
            }
            var percent = reading.Percent is { } value ? $"{Math.Round(value):0}%" : "?";
            var charging = reading.Status == BatteryStatus.Charging ? "+" : string.Empty;
            var text = $"{UiText.Get("Indicator.Battery", "Bat")} {percent}{charging}";
            var low = reading.Status == BatteryStatus.Discharging && reading.Percent <= 15;
            return (text.Length <= 10 ? text : percent + charging, low ? Color.Red : null);
        },
        Hover = () =>
        {
            if (battery.Reading is not { } reading)
            {
                return [UiText.Get("Hover.Battery.Unknown", "No reading yet.")];
            }
            var percent = reading.Percent is { } value ? $"{Math.Round(value):0}%" : "?";
            var state = reading.Status switch
            {
                BatteryStatus.Charging => UiText.Get("Hover.Battery.Charging", "Charging"),
                BatteryStatus.Discharging => UiText.Get("Hover.Battery.Discharging", "On battery"),
                BatteryStatus.Full => UiText.Get("Hover.Battery.Full", "Fully charged"),
                BatteryStatus.NotCharging => UiText.Get("Hover.Battery.NotCharging", "Not charging"),
                _ => UiText.Get("Hover.Battery.Unknown", "No reading yet."),
            };
            return [string.Format(UiText.Get("Hover.Battery.Charge", "Charge: {0}"), percent), state];
        },
    };

    /// <summary>Stop, Mute, the output device and the microphone; a click on each stops, mutes or moves to the next device.</summary>
    private XamlIndicator Audio(IMusicPlayerService player, AudioMenuState state, ISettingsService settings)
    {
        string NameOf(IReadOnlyList<AudioDevice> devices, string? selected) =>
            (devices.FirstOrDefault(device => device.Id == (selected ?? string.Empty)) ?? devices.FirstOrDefault())?.Name
            ?? UiText.Get("Indicator.DefaultDevice", "Default");
        static AudioDevice Next(IReadOnlyList<AudioDevice> devices, string? selected)
        {
            var index = devices.ToList().FindIndex(device => device.Id == (selected ?? string.Empty));
            return devices[(index < 0 ? 1 : index + 1) % devices.Count];
        }

        return new(ThemeService)
        {
            Width = StopWidth + 1 + MuteWidth + 1 + OutputWidth + 1 + InputWidth,
            IsWanted = () => true,
            Describe = _ => (Fit(UiText.Get("Indicator.Stop", "Stop"), StopWidth) + " "
                + Fit(player.IsMuted ? UiText.Get("Indicator.Unmute", "Unmute") : UiText.Get("Indicator.Mute", "Mute"), MuteWidth) + " "
                + Fit(NameOf(state.Outputs, player.DeviceId), OutputWidth) + " "
                + Fit(NameOf(state.Inputs, settings.Get(Settings.MicrophoneInputDeviceId)), InputWidth), null),
            Hover = () =>
            {
                List<string> lines =
                [
                    string.Format(UiText.Get("Hover.Audio.Output", "Output: {0}"), NameOf(state.Outputs, player.DeviceId)),
                    string.Format(UiText.Get("Hover.Audio.Input", "Input: {0}"), NameOf(state.Inputs, settings.Get(Settings.MicrophoneInputDeviceId))),
                ];
                if (player.IsMuted)
                {
                    lines.Add(UiText.Get("Hover.Audio.Muted", "The output is muted."));
                }
                return lines;
            },
            Click = column =>
            {
                if (column < StopWidth + 1)
                {
                    player.Stop();
                }
                else if (column < StopWidth + 1 + MuteWidth + 1)
                {
                    player.IsMuted = !player.IsMuted;
                }
                else if (column < StopWidth + 1 + MuteWidth + 1 + OutputWidth + 1)
                {
                    if (state.Outputs.Count > 0)
                    {
                        var device = Next(state.Outputs, player.DeviceId);
                        settings.Set(Settings.MusicOutputDeviceId, device.Id);
                        player.SetDevice(device.Id);
                    }
                }
                else if (state.Inputs.Count > 0)
                {
                    settings.Set(Settings.MicrophoneInputDeviceId, Next(state.Inputs, settings.Get(Settings.MicrophoneInputDeviceId)).Id);
                }
            },
        };
    }
}
