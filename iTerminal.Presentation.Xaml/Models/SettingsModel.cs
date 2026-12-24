using System.Globalization;
using System.Runtime.CompilerServices;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Localization;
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
        ScreenSaverKind.Starfield => UiText.Get("ScreenSaver.Starfield", "Starfield"),
        ScreenSaverKind.MatrixRain => UiText.Get("ScreenSaver.MatrixRain", "Matrix rain"),
        ScreenSaverKind.Clock => UiText.Get("ScreenSaver.Clock", "Bouncing clock"),
        _ => UiText.Get("ScreenSaver.Off", "Off"),
    };
}

/// <summary>
/// The Settings dialog's pages: general, panels, menu bar indicators and the screen saver. Every change is saved
/// at once (<see cref="ISettingsService"/>), with the keys the rest of the app reads; a panel option also re-lists the panels.
/// </summary>
public sealed partial class SettingsModel : ObservableModel
{
    private readonly ISettingsService _settings;
    private readonly Action<PanelViewOptions> _applyPanels;
    private ScreenSaverChoice _screenSaver;

    public SettingsModel(ISettingsService settings, Action<PanelViewOptions> applyPanels)
    {
        _settings = settings;
        _applyPanels = applyPanels;
        _screenSaver = ScreenSavers.First(choice => choice.Kind == ScreenSaverSettings.ParseKind(settings.Get(AppSettings.ScreenSaverEffect)));
    }

    public static IReadOnlyList<ScreenSaverChoice> ScreenSavers { get; } = [.. Enum.GetValues<ScreenSaverKind>().Select(kind => new ScreenSaverChoice(kind))];

    // The Settings dialog has nine pages, each on Ctrl+<number>; the footer names the range.
    private const int PageHotKeys = 9;

    public static string Footer =>
        string.Format(UiText.Get("Settings.HintPages", "Ctrl+1..{0}:page"), PageHotKeys)
        + "  " + UiText.Get("Settings.Hint", "Ctrl+Up/Down:page  Tab:next field  Esc:close");

    /// <summary>The general page's lines, wrapped to the page, a continuation indented.</summary>
    public static List<string> WrapGeneral(int width)
    {
        List<string> rows = [];
        foreach (var line in new[]
        {
            UiText.Get("SettingsPage.Theme", "Colour theme: Theme manager (Alt+F6)."),
            UiText.Get("SettingsPage.Folders", "Folders, favourites and remote hosts: Folder selector (Ctrl+F1)."),
            UiText.Get("SettingsPage.Others", "Quote and weather indicators, music and documents folders: pages 3 to 5."),
        })
        {
            var wrapped = line.WrapWords(Math.Max(10, width - 2));
            for (var i = 0; i < wrapped.Count; i++)
            {
                rows.Add(i == 0 ? wrapped[i] : "  " + wrapped[i]);
            }
        }
        return rows;
    }

    // ------------------------------------------------------------ Labels

    public string SixelLabel => UiText.Get("Field.DrawPicturesAsSixel", "Draw pictures as Sixel bitmaps");
    public string HostsLine => UiText.Get("SettingsPage.Hosts", "Saved hosts and their credentials: Network browser (Alt+Shift+F8).");
    public string InterfacesLine => UiText.Get("SettingsPage.Interfaces", "Network interfaces: Network manager (Ctrl+F5).");
    public string DateLabel => UiText.Get("Field.EnableDate", "Enable date");
    public string TimeLabel => UiText.Get("Field.EnableTime", "Enable time");
    public string OnlineLabel => UiText.Get("Field.EnableOnline", "Enable online status");
    public string AudioLabel => UiText.Get("Field.EnableAudio", "Enable audio selector");
    public string BatteryLabel => UiText.Get("Field.EnableBattery", "Enable battery");
    public string TaskLabel => UiText.Get("Field.EnableTasks", "Enable task status");
    public string EthereumLabel => UiText.Get("Field.EnableEthereum", "Enable Ethereum quote");
    public string BitcoinLabel => UiText.Get("Field.EnableBitcoin", "Enable Bitcoin quote");
    public string WeatherLabel => UiText.Get("Field.EnableWeather", "Enable weather");
    public string MusicFolderLabel => UiText.Get("SettingsPage.MusicFolder", "Music folder:");
    public string VolumeLabel => UiText.Get("Settings.VolumeLabel", "Volume:");
    public string DocumentsFolderLabel => UiText.Get("SettingsPage.DocumentsFolder", "Documents folder:");
    public string OcrLabel => UiText.Get("Field.ReadTextFromImages", "Read text from images (OCR)");
    public string LeftOrderLabel => OrderLabel("Settings.LeftOrder", "Left panel order");
    public string RightOrderLabel => OrderLabel("Settings.RightOrder", "Right panel order");
    public string ReversedLabel => UiText.Get("Settings.Reversed", "Reversed");
    public string HiddenLabel => UiText.Get("Settings.ShowHidden", "Show hidden files and folders");
    public string FoldersFirstLabel => UiText.Get("Settings.FoldersFirst", "Keep folders ahead of files when sorting");
    public string NaturalLabel => UiText.Get("Settings.NaturalOrder", "Sort numbers in names by value (file2 before file10)");
    public string OrderHint => UiText.Get("Settings.OrderHint", "Shift+F11 changes the focused panel's order without coming here.");
    public string EffectLabel => UiText.Get("ScreenSaver.Effect", "Effect");
    public string DelayLabel => UiText.Get("ScreenSaver.Delay", "Start after (minutes)");
    public string ScreenSaverHint => UiText.Get("ScreenSaver.Hint", "A key press or a click wakes the screen. It does not start while a shell has the terminal.");
    public string OutputLabel => UiText.Get("Settings.AudioOutput", "Output device (music):");
    public string InputLabel => UiText.Get("Settings.AudioInput", "Input device (microphone):");
    public string AudioHint => UiText.Get("Settings.AudioHint", "Music plays on the output; voice input records from the input.");

    private static string OrderLabel(string key, string english)
    {
        var width = Math.Max(UiText.Get("Settings.LeftOrder", "Left panel order").Length, UiText.Get("Settings.RightOrder", "Right panel order").Length);
        return UiText.Get(key, english).PadRight(width);
    }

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

    public int IdleMinutes
    {
        get => ScreenSaverSettings.ParseIdleMinutes(_settings.Get(AppSettings.ScreenSaverIdleMinutes));
        set => Store(AppSettings.ScreenSaverIdleMinutes, value.ToString(CultureInfo.InvariantCulture));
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
