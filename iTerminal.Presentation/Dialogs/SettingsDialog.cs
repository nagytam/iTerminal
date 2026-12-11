using iConsole.Controls;
using iConsole.Controls.Tabs;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Services;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;

namespace iTerminal.Presentation.Dialogs;

public class SettingsDialog : Dialog
{
    private Tab _tab { get; set; }
    private readonly Label _hintLabel;

    public SettingsDialog(
        ISettingsService settingsService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService,
        iConsole.Interfaces.IContentModelService? contentModelService = null,
        iTerminal.Application.Services.Music.IMusicPlayerService? musicPlayerService = null,
        iTerminal.Application.Services.Music.IAudioDeviceService? audioDeviceService = null,
        iTerminal.Application.Services.Music.IAudioInputDeviceService? audioInputDeviceService = null
        )
        : base(nameof(SettingsDialog), themeService)
    {
        Title = iConsole.Localization.UiText.Get("Menu.Settings", "Settings");
        _tab = new Tab(themeService) { Orientation = Orientation.Vertical };
        AddControl(_tab);
        // The keys to change the page and leave: a dialog of eight pages should say how to move between them.
        _hintLabel = new Label(iConsole.Localization.UiText.Get("Settings.Hint", "Ctrl+Up/Down:page  Tab:next field  Esc:close"), themeService);
        AddControl(_hintLabel);
        var tabPageGlobal = new SettingsGlobalTabPage(themeService, settingsService);
        _tab.AddTabPage(tabPageGlobal);
        var tabPageNetwork = new SettingsNetworkTabPage(themeService);
        _tab.AddTabPage(tabPageNetwork);
        var tabPageIndicators = new SettingsIndicatorsTabPage(settingsService, themeService);
        _tab.AddTabPage(tabPageIndicators);
        var tabPageMusic = new SettingsMusicTabPage(settingsService, beepService, dateTimeProviderService, themeService, musicPlayerService);
        _tab.AddTabPage(tabPageMusic);
        var tabPageDocuments = new SettingsDocumentsTabPage(settingsService, beepService, dateTimeProviderService, themeService);
        _tab.AddTabPage(tabPageDocuments);
        var tabPagePanels = new SettingsPanelsTabPage(settingsService, contentModelService, themeService);
        _tab.AddTabPage(tabPagePanels);
        var tabPageBackground = new SettingsBackgroundTabPage(settingsService, themeService);
        _tab.AddTabPage(tabPageBackground);
        var tabPageScreenSaver = new SettingsScreenSaverTabPage(settingsService, themeService);
        _tab.AddTabPage(tabPageScreenSaver);
        var tabPageAudio = new SettingsAudioTabPage(settingsService, themeService, audioDeviceService, audioInputDeviceService, musicPlayerService);
        _tab.AddTabPage(tabPageAudio);
    }

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        // The pages take every row but the bottom one, which holds the key hint.
        _tab.Position = new Position(1, 1);
        _tab.ViewSize = new Size(ViewSize.Width - 2, ViewSize.Height - 3);
        _hintLabel.Position = new Position(1, ViewSize.Height - 2);
        _hintLabel.ViewSize = new Size(ViewSize.Width - 2, 1);

        base.OnInitializeLayout();
    }
}

