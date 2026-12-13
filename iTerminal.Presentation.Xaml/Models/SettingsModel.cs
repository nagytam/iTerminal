using System.Globalization;
using System.Runtime.CompilerServices;
using iConsole.Data;
using iTerminal.Application.Panels;
using iTerminal.Application.Services;
using iTerminal.Domain.Model;
using iTerminal.Presentation.ScreenSavers;
using AppSettings = iTerminal.Domain.Data.Settings;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the screen saver box.</summary>
public sealed record ScreenSaverChoice(ScreenSaverKind Kind)
{
    public override string ToString() => Kind switch
    {
        ScreenSaverKind.Off => "off",
        ScreenSaverKind.MatrixRain => "matrix rain",
        _ => Kind.ToString().ToLowerInvariant(),
    };
}

/// <summary>A choice of the idle time box.</summary>
public sealed record IdleChoice(int Minutes)
{
    public override string ToString() => Minutes == 1 ? "1 minute" : $"{Minutes} minutes";
}

/// <summary>
/// The Settings dialog's pages: general, panels, menu bar indicators and the screen saver. As in the original dialog, every change is saved
/// at once (<see cref="ISettingsService"/>), with the keys the rest of the app reads; a panel option also re-lists the panels.
/// </summary>
public sealed partial class SettingsModel : ObservableModel
{
    private readonly ISettingsService _settings;
    private readonly Action<PanelViewOptions> _applyPanels;
    private ScreenSaverChoice _screenSaver;
    private IdleChoice _idle;

    public SettingsModel(ISettingsService settings, Action<PanelViewOptions> applyPanels)
    {
        _settings = settings;
        _applyPanels = applyPanels;
        _screenSaver = ScreenSavers.First(choice => choice.Kind == ScreenSaverSettings.ParseKind(settings.Get(AppSettings.ScreenSaverEffect)));
        var minutes = ScreenSaverSettings.ParseIdleMinutes(settings.Get(AppSettings.ScreenSaverIdleMinutes));
        _idle = IdleTimes.FirstOrDefault(choice => choice.Minutes == minutes) ?? new IdleChoice(minutes);
    }

    public static IReadOnlyList<ScreenSaverChoice> ScreenSavers { get; } = [.. Enum.GetValues<ScreenSaverKind>().Select(kind => new ScreenSaverChoice(kind))];

    public static IReadOnlyList<IdleChoice> IdleTimes { get; } = [.. new[] { 1, 2, 5, 10, 15, 30, 60, 120, 240 }.Select(minutes => new IdleChoice(minutes))];

    public static string Footer => "Ctrl+Up/Down page  Tab next field  Space tick  Esc close";

    public static string Pointers =>
        "Colour theme: Tools > Theme.  Language: Tools > Language (Ctrl+Shift+F3).  Sort order: Shift+F11 on a panel.";

    // ------------------------------------------------------------ General

    public bool Sixel
    {
        get => Bool(AppSettings.SixelEnabled);
        set => SetBool(AppSettings.SixelEnabled, value);
    }

    // ------------------------------------------------------------ Panels

    public bool ShowHidden
    {
        get => Bool(PanelViewOptionsSettings.ShowHiddenKey);
        set => SetPanels(PanelViewOptionsSettings.ShowHiddenKey, value);
    }

    public bool FoldersFirst
    {
        get => Bool(PanelViewOptionsSettings.FoldersFirstKey);
        set => SetPanels(PanelViewOptionsSettings.FoldersFirstKey, value);
    }

    public bool NaturalOrder
    {
        get => Bool(PanelViewOptionsSettings.NaturalOrderKey);
        set => SetPanels(PanelViewOptionsSettings.NaturalOrderKey, value);
    }

    // ------------------------------------------------------------ Indicators

    public bool DateIndicator { get => Indicator(AppSettings.IsDateIndicatorEnabled); set => SetBool(AppSettings.IsDateIndicatorEnabled, value); }

    public bool TimeIndicator { get => Indicator(AppSettings.IsTimeIndicatorEnabled); set => SetBool(AppSettings.IsTimeIndicatorEnabled, value); }

    public bool OnlineIndicator { get => Indicator(AppSettings.IsOnlineIndicatorEnabled); set => SetBool(AppSettings.IsOnlineIndicatorEnabled, value); }

    public bool AudioIndicator { get => Indicator(AppSettings.IsAudioIndicatorEnabled); set => SetBool(AppSettings.IsAudioIndicatorEnabled, value); }

    public bool BatteryIndicator { get => Indicator(AppSettings.IsBatteryIndicatorEnabled); set => SetBool(AppSettings.IsBatteryIndicatorEnabled, value); }

    public bool TaskIndicator { get => Indicator(AppSettings.IsTaskIndicatorEnabled); set => SetBool(AppSettings.IsTaskIndicatorEnabled, value); }

    public bool EthereumIndicator
    {
        get => Indicator(AppSettings.IsEthereumIndicatorEnabled, AppSettings.IsQuotesIndicatorEnabled);
        set => SetBool(AppSettings.IsEthereumIndicatorEnabled, value);
    }

    public bool BitcoinIndicator
    {
        get => Indicator(AppSettings.IsBitcoinIndicatorEnabled, AppSettings.IsQuotesIndicatorEnabled);
        set => SetBool(AppSettings.IsBitcoinIndicatorEnabled, value);
    }

    public bool WeatherIndicator { get => Indicator(AppSettings.IsWeatherIndicatorEnabled); set => SetBool(AppSettings.IsWeatherIndicatorEnabled, value); }

    // ------------------------------------------------------------ Screen saver

    public ScreenSaverChoice ScreenSaver
    {
        get => _screenSaver;
        set
        {
            if (value is not null && Set(ref _screenSaver, value))
            {
                Store(AppSettings.ScreenSaverEffect, value.Kind.ToString());
            }
        }
    }

    public IdleChoice IdleTime
    {
        get => _idle;
        set
        {
            if (value is not null && Set(ref _idle, value))
            {
                Store(AppSettings.ScreenSaverIdleMinutes, value.Minutes.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    /// <summary>The panel options as saved now.</summary>
    public PanelViewOptions PanelOptions => PanelViewOptionsSettings.Load(_settings);

    private bool Bool(string key) => _settings.GetAsBool(key, true) ?? true;

    private bool Indicator(string key, params string[] legacyKeys) => MenuBarIndicatorSettings.IsEnabled(_settings, key, true, legacyKeys);

    private void SetBool(string key, bool value, [CallerMemberName] string? property = null)
    {
        Store(key, value.ToString());
        OnPropertyChanged(property ?? string.Empty);
    }

    private void SetPanels(string key, bool value, [CallerMemberName] string? property = null)
    {
        SetBool(key, value, property);
        _applyPanels(PanelOptions);
    }

    /// <summary>Writes a value only when it changes: the same value again would only rewrite the same text.</summary>
    private void Store(string key, string value)
    {
        if (!string.Equals(_settings.Get(key), value, StringComparison.Ordinal))
        {
            _settings.Set(key, value);
        }
    }
}
