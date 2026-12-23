using iTerminal.Application.Media.Speech;

namespace iTerminal.Application.Media.Speech.Test;

[TestClass]
public class AvFoundationDeviceTest
{
    private const string Listing = """
        [AVFoundation indev @ 0x7f8] AVFoundation video devices:
        [AVFoundation indev @ 0x7f8] [0] FaceTime HD Camera
        [AVFoundation indev @ 0x7f8] [1] Capture screen 0
        [AVFoundation indev @ 0x7f8] AVFoundation audio devices:
        [AVFoundation indev @ 0x7f8] [0] MacBook Pro Microphone
        [AVFoundation indev @ 0x7f8] [1] USB Audio Device
        """;

    [TestMethod]
    public void ParseAvFoundationAudioDevices_ListsOnlyTheAudioInputsWithTheirIndexes()
    {
        var devices = MicrophoneDevices.ParseAvFoundationAudioDevices(Listing.Split('\n'));

        CollectionAssert.AreEqual(new[] { "0", "1" }, devices.Select(device => device.Id).ToArray());
        CollectionAssert.AreEqual(new[] { "MacBook Pro Microphone", "USB Audio Device" }, devices.Select(device => device.Name).ToArray());
        Assert.IsTrue(devices.All(device => device.Backend == "AVFoundation"));
    }

    [TestMethod]
    public void MacCommands_RecordTheChosenInputFirstThenTheDefaults()
    {
        var commands = MicrophoneCaptureFactory.MacCommands(program => program == "ffmpeg" ? "/usr/local/bin/ffmpeg" : null, "1");

        Assert.AreEqual(3, commands.Count);
        StringAssert.Contains(commands[0].Arguments, "-i \":1\"");
        StringAssert.Contains(commands[1].Arguments, "-i \":default\"");
        StringAssert.Contains(commands[2].Arguments, "-i \":0\"");
    }

    [TestMethod]
    public void MacCommands_IgnoreAChosenIdThatIsNotAnIndex()
    {
        var commands = MicrophoneCaptureFactory.MacCommands(program => program == "ffmpeg" ? "/usr/local/bin/ffmpeg" : null, "");

        Assert.AreEqual(2, commands.Count);
    }
}
