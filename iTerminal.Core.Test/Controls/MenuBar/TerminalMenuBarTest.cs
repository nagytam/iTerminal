using iTerminal.Presentation.Model;
using iTerminal.Domain.Data;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.SystemInfo;
using iConsole.Media.Audio;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Infrastructure.Services;
using iTerminal.Domain.Data.Music;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services;
using iTerminal.Application.Extensions;
using iTerminal.Widgets.Controls.MenuBar;
using iTerminal.Widgets.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iConsole.Tasks;
using iTerminal.Core.Controls.MenuBar;
using iTerminal.Core.Data;
using iTerminal.Core.Model;
using iTerminal.Core.Services;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using iTerminal.Core.Test.Dialogs;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The top row: the menus on the left, the indicators and the clock on the right.</summary>
[TestClass]
public class TerminalMenuBarTest
{
    private static (TerminalMenuBar Bar, SettingsService Settings, TaskManager TaskManager) Create(int width = 200, InternetConnectivityService? connectivity = null, IMusicPlayerService? player = null, BatteryStatusService? battery = null, AudioMenuState? audio = null)
    {
        var settings = new SettingsService();
        var taskManager = new TaskManager();
        var guard = new Mock<IFrequentExecutionGuardService>();
        guard.Setup(g => g.Execute(It.IsAny<Action>())).Callback<Action>(a => a());

        var bar = new TerminalMenuBar(
            TestTheme(), Mock.Of<IContentModelService>(), settings, taskManager,
            null!, null!, null!, null!, null!,
            null!, null!, null!,
            null!, new DriveInfoModel(), null!, Mock.Of<IBeepService>(), new DateTimeProviderService(), guard.Object, Mock.Of<INetworkDiscoveryService>(), Mock.Of<INetworkProfileService>(), iTerminal.Core.Test.Dialogs.FolderSelectorTestHarness.EmptyRemoteConnections(), null!, null!, null!,
            null!, null!, null!, null!, null!, null!, null!, null!, null!,
            null!, null!, connectivityService: connectivity, musicPlayerService: player, batteryStatusService: battery, audioMenuState: audio,
            indicators:
            [
                new QuoteMenuBarIndicator("Ethereum", Settings.IsEthereumIndicatorEnabled, 10, 17, new OnlineQuoteService(), settings, TestTheme()),
                new QuoteMenuBarIndicator("Bitcoin", Settings.IsBitcoinIndicatorEnabled, 11, 18, new OnlineQuoteService(), settings, TestTheme()),
                new WeatherMenuBarIndicator(new WeatherService(), settings, TestTheme()),
            ]);

        var parent = new Control(TestTheme()) { ViewSize = new Size(width, 40) };
        parent.AddControl(bar);
        bar.ViewSize = new Size(width, 1);
        return (bar, settings, taskManager);
    }

    private static bool Shown<TIndicator>(TerminalMenuBar bar) where TIndicator : IMenuBarIndicator =>
        bar.IndicatorsForTest.OfType<TIndicator>().Single().Parts.All(part => part.Control.IsVisible);

    private static bool ShownQuote(TerminalMenuBar bar, string instrument) =>
        bar.IndicatorsForTest.OfType<QuoteMenuBarIndicator>().Single(indicator => indicator.InstrumentName == instrument).Parts.All(part => part.Control.IsVisible);

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnAWideScreenEveryIndicatorIsShown()
    {
        var (bar, _, taskManager) = Create(width: 200);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsTrue(ShownQuote(bar, "Bitcoin"));
        Assert.IsTrue(ShownQuote(bar, "Ethereum"));
        Assert.IsTrue(Shown<WeatherMenuBarIndicator>(bar));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnANarrowScreenTheOptionalIndicatorsGiveWayToTheMenus()
    {
        var (bar, _, taskManager) = Create(width: 70);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsFalse(ShownQuote(bar, "Bitcoin"));
        Assert.IsFalse(ShownQuote(bar, "Ethereum"));
        Assert.IsFalse(Shown<WeatherMenuBarIndicator>(bar));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task IndicatorsSwitchedOffInSettingsAreNotShown()
    {
        var (bar, settings, taskManager) = Create();
        using var _ = taskManager;
        settings.Set(Settings.IsBitcoinIndicatorEnabled, bool.FalseString);
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsFalse(ShownQuote(bar, "Bitcoin"));
        Assert.IsTrue(ShownQuote(bar, "Ethereum"));
        Assert.IsTrue(Shown<WeatherMenuBarIndicator>(bar));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheClockShowsTheDateAndTheTimeOnlyWhenTheirSwitchesAreOn()
    {
        var (bar, settings, taskManager) = Create();
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();
        Assert.IsTrue(bar.IsClockShownForTest);
        Assert.AreEqual("yyyy-MM-dd HH:mm:ss", bar.ClockFormatForTest);

        settings.Set(Settings.IsDateIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.AreEqual("HH:mm:ss", bar.ClockFormatForTest);

        settings.Set(Settings.IsDateIndicatorEnabled, bool.TrueString);
        settings.Set(Settings.IsTimeIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.AreEqual("yyyy-MM-dd", bar.ClockFormatForTest);

        settings.Set(Settings.IsDateIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.IsFalse(bar.IsClockShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheBatteryIsShownOnlyOnAMachineWithOneAndWhileItsSwitchIsOn()
    {
        var battery = new BatteryStatusService();
        var (bar, settings, taskManager) = Create(battery: battery);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();
        Assert.IsFalse(bar.IsBatteryIndicatorShownForTest, "no battery on this machine");

        battery.Report(new BatteryReading(BatteryStatus.Discharging, 80, null, null, null, null, null, null, null, null, null));
        bar.OnIdle();
        Assert.IsTrue(bar.IsBatteryIndicatorShownForTest);

        settings.Set(Settings.IsBatteryIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.IsFalse(bar.IsBatteryIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheAudioWidgetIsOnByDefaultAndFollowsItsSwitch()
    {
        var audio = new AudioMenuState();
        audio.Report([new AudioDevice(string.Empty, "Default", "WinMM")], [new AudioDevice(string.Empty, "Default", "WinMM")]);
        var (bar, settings, taskManager) = Create(player: Mock.Of<IMusicPlayerService>(), audio: audio);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();
        Assert.IsTrue(bar.IsAudioIndicatorShownForTest);

        settings.Set(Settings.IsAudioIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.IsFalse(bar.IsAudioIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASwitchChangedWhileRunningTakesEffectWithoutARestart()
    {
        // The switches were read once at start-up; turning one off in Settings changed nothing
        // until the app was restarted.
        var (bar, settings, taskManager) = Create();
        using var _ = taskManager;
        await bar.OnInitializeAsync();
        bar.OnInitializeLayout();
        Assert.IsTrue(Shown<WeatherMenuBarIndicator>(bar));

        settings.Set(Settings.IsWeatherIndicatorEnabled, bool.FalseString);
        bar.OnIdle();

        Assert.IsFalse(Shown<WeatherMenuBarIndicator>(bar));

        settings.Set(Settings.IsWeatherIndicatorEnabled, bool.TrueString);
        bar.OnIdle();

        Assert.IsTrue(Shown<WeatherMenuBarIndicator>(bar));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheOnlineIndicatorIsShownOnAWideScreenAndFollowsTheSwitch()
    {
        var connectivity = new InternetConnectivityService();
        connectivity.Report(false);
        var (bar, settings, taskManager) = Create(width: 200, connectivity);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();
        Assert.IsTrue(bar.IsOnlineIndicatorShownForTest);

        settings.Set(Settings.IsOnlineIndicatorEnabled, bool.FalseString);
        bar.OnIdle();
        Assert.IsFalse(bar.IsOnlineIndicatorShownForTest);

        settings.Set(Settings.IsOnlineIndicatorEnabled, bool.TrueString);
        bar.OnIdle();
        Assert.IsTrue(bar.IsOnlineIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheOnlineIndicatorGivesWayOnANarrowScreen()
    {
        var (bar, _, taskManager) = Create(width: 40, new InternetConnectivityService());
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsFalse(bar.IsOnlineIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheMenusAreFileEditNavigateToolsDevelopmentHelp()
    {
        var (bar, _, taskManager) = Create();
        using var _ = taskManager;

        var menus = bar.Controls.AsSnapshot().OfType<MenuItem>().Select(m => m.Text).ToList();

        // Development always has an entry: the Docker containers drive needs only the content model.
        CollectionAssert.AreEqual(new[] { "File", "Edit", "Navigate", "Tools", "Development", "Help" }, menus);
    }

    private static Mock<IMusicPlayerService> MusicPlayer(Func<PlaybackState> state)
    {
        var player = new Mock<IMusicPlayerService>();
        player.Setup(p => p.State).Returns(state);
        return player;
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WhileMusicPlaysTheMusicWidgetIsShown()
    {
        var player = MusicPlayer(() => PlaybackState.Playing);
        var (bar, _, taskManager) = Create(width: 200, player: player.Object);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsTrue(bar.IsMusicIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task WhileStoppedTheMusicWidgetIsHidden()
    {
        var player = MusicPlayer(() => PlaybackState.Stopped);
        var (bar, _, taskManager) = Create(width: 200, player: player.Object);
        using var _ = taskManager;
        await bar.OnInitializeAsync();

        bar.OnInitializeLayout();

        Assert.IsFalse(bar.IsMusicIndicatorShownForTest);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartingAndStoppingPlaybackLaysTheBarOutAgain()
    {
        var state = PlaybackState.Stopped;
        var player = MusicPlayer(() => state);
        var (bar, _, taskManager) = Create(width: 200, player: player.Object);
        using var _ = taskManager;
        await bar.OnInitializeAsync();
        bar.OnInitializeLayout();
        Assert.IsFalse(bar.IsMusicIndicatorShownForTest);

        state = PlaybackState.Playing;
        bar.OnIdle();
        Assert.IsTrue(bar.IsMusicIndicatorShownForTest, "the idle pass sees playback start and lays the bar out");

        state = PlaybackState.Stopped;
        bar.OnIdle();
        Assert.IsFalse(bar.IsMusicIndicatorShownForTest, "and sees it stop");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WhilePlayingTheWidgetTakesRoomFromTheQuotesFirst()
    {
        // The narrowest bar that shows the quotes while stopped: music needs its room from them. Showing the quotes gets
        // only more likely as the bar widens, so a binary search finds that width in a few bars instead of a linear scan of up to 220.
        bool ShowsQuotes(int candidate)
        {
            var (bar, _, taskManager) = Create(candidate, player: MusicPlayer(() => PlaybackState.Stopped).Object);
            using var _ = taskManager;
            bar.OnInitializeLayout();
            return ShownQuote(bar, "Bitcoin") && ShownQuote(bar, "Ethereum");
        }

        const int widest = 260;
        Assert.IsTrue(ShowsQuotes(widest), "some bar width shows the quotes while stopped");
        int low = 40, high = widest;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (ShowsQuotes(middle))
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }
        int width = low;

        var (playing, _, playingTasks) = Create(width, player: MusicPlayer(() => PlaybackState.Playing).Object);
        using var __ = playingTasks;
        playing.OnInitializeLayout();

        // Each quote is placed on its own now: the second one (Bitcoin) gives way to the music widget.
        Assert.IsFalse(ShownQuote(playing, "Bitcoin"), "the quotes give way to the music widget");
    }
}
