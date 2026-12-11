using iConsole.Localization;
using iConsole.Controls;
using iConsole.Controls.Tabs;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Domain.Data;
using iTerminal.Presentation.Services;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Page 3 of the settings dialog: one switch for each widget of the menu bar. Each switch is saved as soon as it is changed,
/// and the bar picks the change up on its next idle pass.
/// </summary>
public class SettingsIndicatorsTabPage : TabPage
{
    private readonly ISettingsService _settingsService;
    private readonly List<IndicatorSwitch> _switches = [];

    private sealed record IndicatorSwitch(string Key, bool DefaultValue, string[] LegacyKeys, CheckBox CheckBox);

    public SettingsIndicatorsTabPage(ISettingsService settingsService, IThemeService themeService)
        : base(UiText.Get("SettingsTab.Indicators", "3-Indicators "), themeService)
    {
        HotConsoleKey = ConsoleKey.D3;
        _settingsService = settingsService ?? NullSettingsService.Instance;

        // In the order the bar shows them, from the clock to the menus.
        AddSwitch(Settings.IsDateIndicatorEnabled, "Field.EnableDate", "Enable date");
        AddSwitch(Settings.IsTimeIndicatorEnabled, "Field.EnableTime", "Enable time");
        AddSwitch(Settings.IsOnlineIndicatorEnabled, "Field.EnableOnline", "Enable online status");
        AddSwitch(Settings.IsAudioIndicatorEnabled, "Field.EnableAudio", "Enable audio selector");
        AddSwitch(Settings.IsBatteryIndicatorEnabled, "Field.EnableBattery", "Enable battery");
        AddSwitch(Settings.IsTaskIndicatorEnabled, "Field.EnableTasks", "Enable task status");
        AddSwitch(Settings.IsMusicIndicatorEnabled, "Field.EnableMusic", "Enable music indicator");
        AddSwitch(Settings.IsEthereumIndicatorEnabled, "Field.EnableEthereum", "Enable Ethereum quote", Settings.IsQuotesIndicatorEnabled);
        AddSwitch(Settings.IsBitcoinIndicatorEnabled, "Field.EnableBitcoin", "Enable Bitcoin quote", Settings.IsQuotesIndicatorEnabled);
        AddSwitch(Settings.IsWeatherIndicatorEnabled, "Field.EnableWeather", "Enable weather");

        void AddSwitch(string key, string resourceKey, string englishLabel, params string[] legacyKeys)
        {
            var checkBox = new CheckBox(themeService)
            {
                Label = UiText.Get(resourceKey, englishLabel),
                IsChecked = true,
            };
            var item = new IndicatorSwitch(key, true, legacyKeys, checkBox);
            checkBox.ValueChanged += (_, _) => Store(item, checkBox.IsChecked);
            _switches.Add(item);
            AddControl(checkBox);
        }
    }

    /// <summary>The state of the switch of one widget, by its settings key.</summary>
    public bool IsEnabled(string key) => Find(key).CheckBox.IsChecked;

    /// <summary>Sets the switch of one widget and saves it at once.</summary>
    public void SetEnabled(string key, bool value)
    {
        IndicatorSwitch item = Find(key);
        item.CheckBox.IsChecked = value;
        Store(item, value);
    }

    private IndicatorSwitch Find(string key) => _switches.Single(item => item.Key == key);

    private void Store(IndicatorSwitch item, bool value) =>
        _settingsService.Set(item.Key, value.ToString());

    public override Task OnInitializeAsync()
    {
        foreach (IndicatorSwitch item in _switches)
        {
            // The switch shows what the bar uses, including a choice saved under a legacy key; nothing is written here.
            item.CheckBox.IsChecked = MenuBarIndicatorSettings.IsEnabled(_settingsService, item.Key, item.DefaultValue, item.LegacyKeys);
        }

        return base.OnInitializeAsync();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        // Two columns, filled top to bottom: ten switches in one column would not fit a short terminal's page.
        int rows = (_switches.Count + 1) / 2;
        int leftWidth = (int)(ViewSize.Width / 2);
        for (int index = 0; index < _switches.Count; index++)
        {
            bool isLeft = index < rows;
            CheckBox checkBox = _switches[index].CheckBox;
            checkBox.Position = new iConsole.Data.Position(isLeft ? 0 : leftWidth, isLeft ? index : index - rows);
            checkBox.ViewSize = new iConsole.Data.Size(isLeft ? leftWidth : (int)ViewSize.Width - leftWidth, 1);
        }
    }
}
