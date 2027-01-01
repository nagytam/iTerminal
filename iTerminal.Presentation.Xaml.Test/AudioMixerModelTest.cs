using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services.Music;
using iTerminal.Domain.Data;
using iTerminal.Presentation.Xaml.Models;
using iTerminal.Core.Test.Helper;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

[TestClass]
public class AudioMixerModelTest
{
    private static readonly AudioDevice Speakers = new("pulse_speakers", "Speakers", "PulseAudio") { IsDefault = true };
    private static readonly AudioDevice Hdmi = new("pulse_hdmi", "HDMI", "PulseAudio");
    private static readonly AudioDevice Microphone = new("usb", "USB microphone", "PulseAudio");

    private Mock<IMusicPlayerService> _player = null!;
    private MemorySettings _settings = null!;
    private AudioMenuState _devices = null!;
    private string? _deviceId;

    [TestInitialize]
    public void Initialize()
    {
        _player = new Mock<IMusicPlayerService>();
        _player.SetupProperty(player => player.Volume, 70);
        _player.SetupProperty(player => player.IsMuted, false);
        _player.Setup(player => player.DeviceId).Returns(() => _deviceId);
        _settings = new MemorySettings();
        _devices = new AudioMenuState();
        _devices.Report([Speakers, Hdmi], [new AudioDevice(string.Empty, "Default", string.Empty) { IsDefault = true }, Microphone]);
    }

    private AudioMixerModel Model() => new(_player.Object, _settings, _devices);

    [TestMethod]
    public void TheLinesAreMuteVolumeThenTheOutputsAndTheInputs()
    {
        var kinds = Model().Rows.Select(row => row.Kind).ToArray();

        CollectionAssert.AreEqual(new[]
        {
            AudioMixerRowKind.Mute,
            AudioMixerRowKind.Volume,
            AudioMixerRowKind.OutputHeader,
            AudioMixerRowKind.Output,
            AudioMixerRowKind.Output,
            AudioMixerRowKind.InputHeader,
            AudioMixerRowKind.Input,
            AudioMixerRowKind.Input,
        }, kinds);
    }

    [TestMethod]
    public void TheHighlightStartsOnMuteAndSkipsTheHeadersWhenItMoves()
    {
        var model = Model();
        Assert.AreEqual(0, model.Selected);

        model.Move(1);
        model.Move(1);
        Assert.AreEqual(3, model.Selected, "the output header is skipped");

        model.Move(-1);
        Assert.AreEqual(1, model.Selected, "the volume line is the one above the output header");
        model.Move(-1);
        Assert.AreEqual(0, model.Selected);
        model.Move(-1);
        Assert.AreEqual(0, model.Selected, "the highlight stays at the top");
    }

    [TestMethod]
    public void Select_IgnoresAHeader()
    {
        var model = Model();

        model.Select(2);

        Assert.AreEqual(0, model.Selected);
    }

    [TestMethod]
    public void ActivateOnMuteFlipsTheMute()
    {
        var model = Model();

        model.Activate();

        Assert.IsTrue(_player.Object.IsMuted);
        Assert.IsTrue(model.IsChecked(model.Rows[0]));
    }

    [TestMethod]
    public void Adjust_MovesTheVolumeAndKeepsItWithinZeroToHundred()
    {
        var model = Model();

        model.Adjust(AudioMixerModel.VolumeStep);
        Assert.AreEqual(75, _player.Object.Volume);

        _player.Object.Volume = 98;
        model.Adjust(AudioMixerModel.VolumeStep);
        Assert.AreEqual(100, _player.Object.Volume);

        _player.Object.Volume = 2;
        model.Adjust(-AudioMixerModel.VolumeStep);
        Assert.AreEqual(0, _player.Object.Volume);
    }

    [TestMethod]
    public void SetVolumeFraction_MapsTheSliderToAPercentage()
    {
        var model = Model();

        model.SetVolumeFraction(0.5);
        Assert.AreEqual(50, _player.Object.Volume);

        model.SetVolumeFraction(1.7);
        Assert.AreEqual(100, _player.Object.Volume);
    }

    [TestMethod]
    public void ActivateOnAnOutputSavesItAndSwitchesThePlayer()
    {
        var model = Model();
        model.Move(1);
        model.Move(1);

        model.Activate();

        Assert.AreEqual("pulse_speakers", _settings.Get(Settings.MusicOutputDeviceId));
        _player.Verify(player => player.SetDevice("pulse_speakers"), Times.Once);
    }

    [TestMethod]
    public void ActivateOnAnInputSavesIt()
    {
        var model = Model();
        model.Select(7);

        model.Activate();

        Assert.AreEqual("usb", _settings.Get(Settings.MicrophoneInputDeviceId));
    }

    [TestMethod]
    public void TheDeviceInUseIsChecked_AndAnUnsetDeviceMeansTheDefault()
    {
        _deviceId = "pulse_hdmi";
        var model = Model();

        Assert.IsTrue(model.IsChecked(model.Rows[4]), "HDMI is in use");
        Assert.IsFalse(model.IsChecked(model.Rows[3]), "the default speakers are not");

        _deviceId = null;
        Assert.IsTrue(model.IsChecked(model.Rows[3]), "no device chosen is the default");
        Assert.IsFalse(model.IsChecked(model.Rows[4]));
    }

    [TestMethod]
    public void TheInputInUseIsCheckedFromTheSettings()
    {
        _settings.Set(Settings.MicrophoneInputDeviceId, "usb");
        var model = Model();

        Assert.IsTrue(model.IsChecked(model.Rows[7]));
        Assert.IsFalse(model.IsChecked(model.Rows[6]));
    }

    [TestMethod]
    public void WithNoDevicesFound_EachListShowsTheDefault()
    {
        _devices.Report([], []);

        var rows = Model().Rows;

        Assert.AreEqual(AudioMixerRowKind.Output, rows[3].Kind);
        Assert.IsTrue(rows[3].IsDefault);
        Assert.AreEqual(AudioMixerRowKind.Input, rows[5].Kind);
        Assert.IsTrue(rows[5].IsDefault);
    }
}
