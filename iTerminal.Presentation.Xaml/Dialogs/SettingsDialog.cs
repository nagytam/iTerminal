using iConsole.Data;
using iConsole.Layouts;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.ScreenSavers;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Tools > Settings: nine pages on a vertical tab strip; Ctrl+Up/Down changes the page. Every change is saved at once. Its layout is in
/// <c>SettingsDialog.xaml</c>.
/// </summary>
public sealed partial class SettingsDialog : XamlDialog
{
    /// <summary>A page shorter than this loses the blank rows of the panels page.</summary>
    private const int RoomyHeight = 11;

    public SettingsDialog(IThemeService themeService, IServiceProvider services, SettingsModel model)
        : base(UiText.Get("Menu.Settings", "Settings"), themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        (TabItem Page, string Key, string Name, ConsoleKey Hot)[] pages =
        [
            (GeneralPage, "SettingsTab.Global", "1-Global ", ConsoleKey.D1),
            (NetworkPage, "SettingsTab.Network", "2-Network", ConsoleKey.D2),
            (IndicatorsPage, "SettingsTab.Indicators", "3-Indicators ", ConsoleKey.D3),
            (MusicPage, "SettingsTab.Music", "4-Music ", ConsoleKey.D4),
            (DocumentsPage, "SettingsTab.Documents", "5-Documents ", ConsoleKey.D5),
            (PanelsPage, "SettingsTab.Panels", "6-Panels ", ConsoleKey.D6),
            (BackgroundPage, "SettingsTab.Background", "7-Background", ConsoleKey.D7),
            (ScreenSaverPage, "SettingsTab.ScreenSaver", "8-Screen saver", ConsoleKey.D8),
            (AudioPage, "SettingsTab.Audio", "9-Audio ", ConsoleKey.D9),
        ];
        foreach (var (page, key, name, hot) in pages)
        {
            page.Header = UiText.Get(key, name);
            page.HotConsoleKey = hot;
        }
        OrderRule.Title = UiText.Get("Settings.Order", "Order");
        ListingRule.Title = UiText.Get("Settings.Listing", "Listing");
        VolumeSlider.Minimum = 0;
        VolumeSlider.Maximum = 100;
        VolumeSlider.Step = 5;
        VolumeSlider.LargeStep = 20;
        VolumeSlider.Value = ViewModel.VolumeLevel;
        VolumeSlider.ValueChanged += (_, _) => ViewModel.VolumeLevel = (int)VolumeSlider.Value;
        VolumeRow.IsVisible = ViewModel.HasPlayer;
        IdleBox.Minimum = ScreenSaverSettings.MinIdleMinutes;
        IdleBox.Maximum = ScreenSaverSettings.MaxIdleMinutes;
        IdleBox.Step = 1;
        IdleBox.LargeStep = 10;
        IdleBox.Value = ViewModel.IdleMinutes;
        IdleBox.ValueChanged += (_, _) => ViewModel.IdleMinutes = (int)IdleBox.Value;
    }

    public SettingsModel ViewModel { get; }

    /// <summary>The original's Settings draws its keys in its own box, and puts none on the bottom line.</summary>
    public override bool ShowsKeyBarHints => false;

    protected override iConsole.Controls.IControl? InitialFocus => SixelBox;

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize * 0.8;

    public override void OnInitializeLayout()
    {
        if (Parent is not null && PreferredSize is { } size)
        {
            // Twenty columns are the tab strip's and two the frame's: the general page's lines wrap in what is left.
            var rows = SettingsModel.WrapGeneral((int)size.Width - 22);
            GeneralText.Text = string.Join('\n', rows);
            GeneralStack.SetRule(GeneralText, SizeRule.Fixed(Math.Max(1, rows.Count)));
            var gap = SizeRule.Fixed((int)size.Height - 3 < RoomyHeight ? 0 : 1);
            PanelsStack.SetRule(OrderGap, gap);
            PanelsStack.SetRule(ListingGap, gap);
            PanelsStack.SetRule(HintGap, gap);
        }
        base.OnInitializeLayout();
    }
}
