using iConsole.Data;
using iConsole.Media.Audio;
using iConsole.Tasks;
using iConsole.Test.Core;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.Voice;
using iTerminal.Domain.Data.Music;
using iTerminal.Presentation.Controls.MenuBar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Controls.MenuBar.Test;

[TestClass]
public class VolumeIndicatorTest
{
    // Row and column of the panel's controls, as its rows are laid out: the title, the level, mute and stop, a blank line, then the devices.
    private const int LevelRow = 1;
    private const int MuteStopRow = 2;
    private const int PlusColumn = 28;
    private const int MinusColumn = 2;
    private const int MuteColumn = 2;
    private const int StopColumn = 9;
    private const int FirstOutputRow = 5;

    private static Mock<IMusicPlayerService> Player(int volume = 70, bool muted = false)
    {
        var player = new Mock<IMusicPlayerService>();
        player.SetupProperty(p => p.Volume, volume);
        player.SetupProperty(p => p.IsMuted, muted);
        return player;
    }

    private static Mock<IAudioDeviceService> Audio(bool hasOutput = true, params AudioDevice[] devices)
    {
        var audio = new Mock<IAudioDeviceService>();
        audio.Setup(a => a.HasAudioOutput).Returns(hasOutput);
        audio.Setup(a => a.GetDevices()).Returns(devices);
        return audio;
    }

    private static VolumeIndicator Create(IMusicPlayerService player, IAudioDeviceService? audio, TaskManager taskManager, IMicrophoneDeviceService? microphones = null) =>
        new(player, audio, microphones, taskManager, TestTheme()) { ViewSize = new Size(VolumeIndicator.Width, 1) };

    private static MouseEvent Click(int column, int row) => new() { LeftClicked = true, Position = new Position(column, row) };

    [Timeout(60_000)]
    [TestMethod]
    public void ShowsTheLevel()
    {
        using var taskManager = new TaskManager();
        var indicator = Create(Player(volume: 70).Object, Audio().Object, taskManager);

        var screen = Render(indicator, new Size(VolumeIndicator.Width, 1));

        Assert.AreEqual("Vol 70%   ", screen.Line(0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WhenMutedItSaysSo()
    {
        using var taskManager = new TaskManager();
        var indicator = Create(Player(muted: true).Object, Audio().Object, taskManager);

        var screen = Render(indicator, new Size(VolumeIndicator.Width, 1));

        Assert.AreEqual("Muted     ", screen.Line(0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void WithoutAnOutputDeviceItSaysNoAudio()
    {
        using var taskManager = new TaskManager();
        var indicator = Create(Player().Object, Audio(hasOutput: false).Object, taskManager);

        var screen = Render(indicator, new Size(VolumeIndicator.Width, 1));

        Assert.AreEqual("No audio  ", screen.Line(0));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ClickingTogglesMute()
    {
        var player = Player();
        using var taskManager = new TaskManager();
        var indicator = Create(player.Object, Audio().Object, taskManager);

        Assert.IsTrue(await indicator.HandleMouseEventAsync(Click(3, 0)));
        Assert.IsTrue(player.Object.IsMuted);

        Assert.IsTrue(await indicator.HandleMouseEventAsync(Click(3, 0)));
        Assert.IsFalse(player.Object.IsMuted);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheWheelTurnsTheLevelInSteps()
    {
        var player = Player(volume: 70);
        using var taskManager = new TaskManager();
        var indicator = Create(player.Object, Audio().Object, taskManager);

        await indicator.HandleMouseEventAsync(new MouseEvent { WheelDelta = 1, Position = new Position(3, 0) });
        Assert.AreEqual(75, player.Object.Volume);

        await indicator.HandleMouseEventAsync(new MouseEvent { WheelDelta = -1, Position = new Position(3, 0) });
        await indicator.HandleMouseEventAsync(new MouseEvent { WheelDelta = -1, Position = new Position(3, 0) });
        Assert.AreEqual(65, player.Object.Volume);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePanelRaisesAndLowersTheLevel()
    {
        var player = Player(volume: 50);
        using var taskManager = new TaskManager();
        var panel = (VolumePanel)Create(player.Object, Audio().Object, taskManager).CreateHoverPanel();

        panel.Lines()[LevelRow].Click!(PlusColumn);
        Assert.AreEqual(55, player.Object.Volume);

        panel.Lines()[LevelRow].Click!(MinusColumn);
        panel.Lines()[LevelRow].Click!(MinusColumn);
        Assert.AreEqual(45, player.Object.Volume);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePanelClampsTheLevelToTheRange()
    {
        var player = Player(volume: 98);
        using var taskManager = new TaskManager();
        var panel = (VolumePanel)Create(player.Object, Audio().Object, taskManager).CreateHoverPanel();

        panel.Lines()[LevelRow].Click!(PlusColumn);

        Assert.AreEqual(100, player.Object.Volume);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ThePanelTogglesMute()
    {
        var player = Player();
        using var taskManager = new TaskManager();
        var panel = (VolumePanel)Create(player.Object, Audio().Object, taskManager).CreateHoverPanel();

        panel.Lines()[MuteStopRow].Click!(MuteColumn);

        Assert.IsTrue(player.Object.IsMuted);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePanelChoosesAnOutputDevice()
    {
        var player = Player();
        using var taskManager = new TaskManager();
        var audio = Audio(devices: [new AudioDevice("speakers", "Speakers", "WinMM"), new AudioDevice("hdmi", "HDMI", "WinMM")]);
        var panel = (VolumePanel)Create(player.Object, audio.Object, taskManager).CreateHoverPanel();

        Assert.IsTrue(panel.Lines()[FirstOutputRow].IsSelected, "the system default is chosen while no device is");
        Assert.IsTrue(await panel.HandleMouseEventAsync(Click(2, FirstOutputRow + 2)));

        player.Verify(p => p.SetDevice("hdmi"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePanelChoosesAMicrophone()
    {
        var player = Player();
        var microphones = new Mock<IMicrophoneDeviceService>();
        microphones.Setup(m => m.GetDeviceNames()).Returns(["USB Mic", "Headset"]);
        microphones.Setup(m => m.SelectedName).Returns((string?)null);
        using var taskManager = new TaskManager();
        var panel = (VolumePanel)Create(player.Object, Audio().Object, taskManager, microphones.Object).CreateHoverPanel();

        // Output: the title, the level, mute and stop, a blank, the header, the system default. Then a blank, the header, the default, USB Mic, Headset.
        var lines = panel.Lines();
        int usbRow = lines.FindIndex(line => line.Text.Contains("USB Mic"));
        Assert.IsTrue(await panel.HandleMouseEventAsync(Click(2, usbRow)));

        microphones.Verify(m => m.Select("USB Mic"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ThePanelStopsThePlayerOnABackgroundTask()
    {
        var player = Player();
        var stopEntered = new ManualResetEventSlim(false);
        var release = new ManualResetEventSlim(false);
        player.Setup(p => p.Stop()).Callback(() =>
        {
            stopEntered.Set();
            release.Wait();
        });
        using var taskManager = new TaskManager();
        var panel = (VolumePanel)Create(player.Object, Audio().Object, taskManager).CreateHoverPanel();

        try
        {
            // The device can hold Stop for a while; the click must not wait for it.
            var handled = await panel.HandleMouseEventAsync(Click(StopColumn, MuteStopRow)).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.IsTrue(handled);
            await WaitUntilAsync(() => stopEntered.IsSet, "Stop to start on a background task");
        }
        finally
        {
            release.Set();
        }

        player.Verify(p => p.Stop(), Times.Once);
    }
}
