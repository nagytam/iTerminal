using iTerminal.Application.Media.Speech;

namespace iTerminal.Application.Media.Speech.Test;

/// <summary>The microphone list and the recorder command lines that record from the chosen microphone.</summary>
[TestClass]
public class MicrophoneDeviceTest
{
    [TestMethod]
    public void ParsePactlSources_KeepsMicrophonesAndLeavesOutMonitors()
    {
        string[] lines =
        [
            "0\talsa_output.pci-0000_00_1f.3.analog-stereo.monitor\tPipeWire\ts16le 2ch 44100Hz\tRUNNING",
            "1\talsa_input.usb-mic.analog-stereo\tPipeWire\ts16le 2ch 48000Hz\tSUSPENDED",
            "",
        ];

        var devices = MicrophoneDevices.ParsePactlSources(lines);

        Assert.AreEqual(1, devices.Count);
        Assert.AreEqual("alsa_input.usb-mic.analog-stereo", devices[0].Id);
        Assert.AreEqual("PulseAudio", devices[0].Backend);
        Assert.IsFalse(devices[0].IsDefault);
    }

    [TestMethod]
    public void GetDevices_AlwaysStartsWithTheSystemDefault()
    {
        var devices = MicrophoneDevices.GetDevices();

        Assert.IsTrue(devices.Count >= 1);
        Assert.AreEqual(MicrophoneDevices.DefaultId, devices[0].Id);
        Assert.IsTrue(devices[0].IsDefault);
    }

    [TestMethod]
    public void LinuxCommands_WithAChosenSource_TriesItBeforeTheDefault()
    {
        Func<string, string?> find = program => program is "parecord" or "arecord" ? $"/usr/bin/{program}" : null;

        var commands = MicrophoneCaptureFactory.LinuxCommands(find, "alsa_input.usb-mic");

        Assert.AreEqual(4, commands.Count);
        Assert.AreEqual("/usr/bin/parecord", commands[0].Program);
        Assert.AreEqual("--device=\"alsa_input.usb-mic\" " + ProcessMicrophoneCapture.ParecordArguments.Split(' ', 2)[1], commands[0].Arguments);
        Assert.AreEqual("/usr/bin/arecord", commands[1].Program);
        Assert.IsTrue(commands[1].Arguments.EndsWith("-D \"alsa_input.usb-mic\"", StringComparison.Ordinal));
        Assert.AreEqual(ProcessMicrophoneCapture.ParecordArguments, commands[2].Arguments);
        Assert.AreEqual(ProcessMicrophoneCapture.ArecordArguments, commands[3].Arguments);
    }

    [TestMethod]
    public void LinuxCommands_WithTheDefaultInput_OnlyUsesTheDefaultRecorders()
    {
        Func<string, string?> find = program => program == "parecord" ? "/usr/bin/parecord" : null;

        var commands = MicrophoneCaptureFactory.LinuxCommands(find, MicrophoneDevices.DefaultId);

        Assert.AreEqual(1, commands.Count);
        Assert.AreEqual(ProcessMicrophoneCapture.ParecordArguments, commands[0].Arguments);
    }

    [TestMethod]
    public void ParecordArgumentsFor_RemovesQuotesFromTheName()
    {
        string arguments = ProcessMicrophoneCapture.ParecordArgumentsFor("mic\"x");

        Assert.IsTrue(arguments.StartsWith("--device=\"micx\" ", StringComparison.Ordinal));
    }
}
