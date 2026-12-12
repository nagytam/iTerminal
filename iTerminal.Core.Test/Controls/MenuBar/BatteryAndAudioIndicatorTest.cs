using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services.Battery;
using iTerminal.Application.Services.Music;
using iTerminal.Application.Services.SystemInfo;
using iTerminal.Presentation.Controls.MenuBar;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Core.Controls.MenuBar.Test;

/// <summary>The battery and audio widgets of the menu bar: what they show, and what a click changes.</summary>
[TestClass]
public class BatteryAndAudioIndicatorTest
{
    private static BatteryReading Battery(BatteryStatus status, double? percent) =>
        new(status, percent, null, null, null, null, null, null, null, null, null);

    [Timeout(60_000)]
    [TestMethod]
    public void TheBatteryShowsItsChargeAndACharging()
    {
        var service = new BatteryStatusService();
        service.Report(Battery(BatteryStatus.Charging, 86.6));
        var indicator = new BatteryIndicator(service, TestTheme());

        var (text, _) = indicator.Describe(10);

        Assert.AreEqual("Bat 87%+", text.TrimEnd());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheBatteryGivesUpItsLabelWhenItIsNarrow()
    {
        var service = new BatteryStatusService();
        service.Report(Battery(BatteryStatus.Discharging, 40));
        var indicator = new BatteryIndicator(service, TestTheme());

        Assert.AreEqual("40%", indicator.Describe(4).Text.TrimEnd());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ALowDischargingBatteryIsDrawnInRed()
    {
        var service = new BatteryStatusService();
        service.Report(Battery(BatteryStatus.Discharging, 10));
        var indicator = new BatteryIndicator(service, TestTheme());

        Assert.AreEqual(iConsole.Display.Color.Red, indicator.Describe(10).Background);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheAudioNameIsTheSelectedDeviceOrTheDefault()
    {
        var devices = new[] { new AudioDevice(string.Empty, "Default", "WinMM"), new AudioDevice("usb", "USB headset", "WinMM") };

        Assert.AreEqual("USB headset", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.NameOf(devices, "usb"));
        Assert.AreEqual("Default", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.NameOf(devices, "gone"));
        Assert.AreEqual("Default", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.NameOf(devices, null));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheNextDeviceWrapsRoundAndAnUnlistedChoiceMovesOnFromTheDefault()
    {
        var devices = new[] { new AudioDevice(string.Empty, "Default", "WinMM"), new AudioDevice("usb", "USB headset", "WinMM"), new AudioDevice("hdmi", "Screen", "WinMM") };

        Assert.AreEqual("usb", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Next(devices, string.Empty).Id);
        Assert.AreEqual("hdmi", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Next(devices, "usb").Id);
        Assert.AreEqual(string.Empty, iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Next(devices, "hdmi").Id);
        Assert.AreEqual("usb", iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Next(devices, "gone").Id);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANewOutputIsSetOnThePlayerAndSaved()
    {
        var audio = new AudioMenuState();
        audio.Report([new AudioDevice(string.Empty, "Default", "WinMM"), new AudioDevice("usb", "USB headset", "WinMM")], []);
        var player = new Mock<iTerminal.Application.Services.Music.IMusicPlayerService>();
        var settings = new iTerminal.Infrastructure.Services.SettingsService();
        var indicator = new iTerminal.Presentation.Controls.MenuBar.AudioIndicator(player.Object, audio, settings, new iConsole.Tasks.TaskManager(), TestTheme());

        indicator.NextOutput();

        player.Verify(p => p.SetDevice("usb"), Times.Once);
        Assert.AreEqual("usb", settings.Get(iTerminal.Domain.Data.Settings.MusicOutputDeviceId));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheAudioWidgetStartsWithStopAndKeepsItsRegionsOnOneLine()
    {
        var audio = new AudioMenuState();
        audio.Report([new AudioDevice(string.Empty, "Default", "WinMM")], [new AudioDevice(string.Empty, "Mic", "WinMM")]);
        var player = new Mock<iTerminal.Application.Services.Music.IMusicPlayerService>();
        var settings = new iTerminal.Infrastructure.Services.SettingsService();
        using var tasks = new iConsole.Tasks.TaskManager();
        var indicator = new iTerminal.Presentation.Controls.MenuBar.AudioIndicator(player.Object, audio, settings, tasks, TestTheme());

        string text = indicator.Describe(iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Width);

        Assert.AreEqual(iTerminal.Presentation.Controls.MenuBar.AudioIndicator.Width, text.Length);
        Assert.IsTrue(text.StartsWith("Stop "), text);
    }
}
