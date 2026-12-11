using iConsole.Controls;
using iConsole.Media.Audio;
using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data;
using iTerminal.Infrastructure.Services;
using iTerminal.Presentation.Dialogs;
using iTerminal.Core.Dialogs;
using iTerminal.Core.Services;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Test.Dialogs;

/// <summary>Tab 9 of the settings dialog: the output the music plays through and the microphone voice input records from.</summary>
[TestClass]
public class SettingsAudioTabPageTest
{
    private static readonly AudioDevice[] Outputs =
    [
        new("", "Default output", "PulseAudio") { IsDefault = true },
        new("1", "Speakers", "PulseAudio"),
        new("2", "Headphones", "PulseAudio"),
    ];

    private static readonly AudioDevice[] Inputs =
    [
        new("", "Default input", "PulseAudio") { IsDefault = true },
        new("mic", "USB microphone", "PulseAudio"),
    ];

    private static Mock<IAudioDeviceService> OutputService()
    {
        var mock = new Mock<IAudioDeviceService>();
        mock.Setup(s => s.GetDevices()).Returns(Outputs);
        return mock;
    }

    private static Mock<IAudioInputDeviceService> InputService()
    {
        var mock = new Mock<IAudioInputDeviceService>();
        mock.Setup(s => s.GetDevices()).Returns(Inputs);
        return mock;
    }

    private static SettingsAudioTabPage CreatePage(ISettingsService settings, IAudioDeviceService outputs, IAudioInputDeviceService inputs, IMusicPlayerService? player = null) =>
        new(settings, TestTheme(), outputs, inputs, player);

    private static List<ComboBox<AudioDevice>> Combos(SettingsAudioTabPage page) =>
        page.Controls.AsSnapshot().OfType<ComboBox<AudioDevice>>().ToList();

    /// <summary>The microphone list is read in the background; the page takes it in from OnIdle.</summary>
    private static void WaitForInputs(SettingsAudioTabPage page, List<ComboBox<AudioDevice>> combos)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (combos[1].Items.Count == 0 && DateTime.UtcNow < deadline)
        {
            page.OnIdle();
            Thread.Sleep(10);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnInitialize_SelectsTheStoredOutputAndInput()
    {
        var settings = new SettingsService();
        settings.Set(Settings.MusicOutputDeviceId, "2");
        settings.Set(Settings.MicrophoneInputDeviceId, "mic");
        var page = CreatePage(settings, OutputService().Object, InputService().Object);

        await page.OnInitializeAsync();
        var combos = Combos(page);
        WaitForInputs(page, combos);

        Assert.AreEqual("2", combos[0].SelectedItem?.Id);
        Assert.AreEqual("mic", combos[1].SelectedItem?.Id);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnInitialize_FallsBackToTheDefaultWhenNothingIsStored()
    {
        var settings = new SettingsService();
        var page = CreatePage(settings, OutputService().Object, InputService().Object);

        await page.OnInitializeAsync();
        var combos = Combos(page);
        WaitForInputs(page, combos);

        Assert.AreEqual(string.Empty, combos[0].SelectedItem?.Id);
        Assert.AreEqual(string.Empty, combos[1].SelectedItem?.Id);
        // Showing the stored choice is not a change: nothing is written.
        Assert.IsNull(settings.Get(Settings.MicrophoneInputDeviceId));
        Assert.IsNull(settings.Get(Settings.MusicOutputDeviceId));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ChangingTheInput_StoresTheMicrophone()
    {
        var settings = new SettingsService();
        var page = CreatePage(settings, OutputService().Object, InputService().Object);
        await page.OnInitializeAsync();
        var combos = Combos(page);
        WaitForInputs(page, combos);

        combos[1].SelectedIndex = 1;

        Assert.AreEqual("mic", settings.Get(Settings.MicrophoneInputDeviceId));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ChangingTheOutput_StoresItAndSwitchesThePlayer()
    {
        var settings = new SettingsService();
        var player = new Mock<IMusicPlayerService>();
        var page = CreatePage(settings, OutputService().Object, InputService().Object, player.Object);
        await page.OnInitializeAsync();
        var combos = Combos(page);

        combos[0].SelectedIndex = 1;

        Assert.AreEqual("1", settings.Get(Settings.MusicOutputDeviceId));
        player.Verify(p => p.SetDevice("1"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnIdle_ShowsAnOutputListThatLandsLate()
    {
        // The first read is before the probe lands (empty); every read after it sees the probed list.
        int reads = 0;
        var outputs = new Mock<IAudioDeviceService>();
        outputs.Setup(s => s.GetDevices()).Returns(() => reads++ == 0 ? Array.Empty<AudioDevice>() : Outputs);
        var page = CreatePage(new SettingsService(), outputs.Object, InputService().Object);
        await page.OnInitializeAsync();
        var combos = Combos(page);
        Assert.AreEqual(0, combos[0].Items.Count);

        page.OnIdle();

        Assert.AreEqual(Outputs.Length, combos[0].Items.Count);
    }
}
