using iTerminal.Application.Media.Audio;
using iTerminal.Application.Services.Music;
using iTerminal.Presentation.Jobs;
using Moq;

namespace iTerminal.Core.Test.Jobs;

/// <summary>
/// The job that feeds the audio widget. Listing the microphones runs child programs, so the job lists them on its own
/// schedule and not on every tick; the output devices come from a cache and are read on every tick.
/// </summary>
[TestClass]
public class AudioDeviceJobTest
{
    private static readonly AudioDevice Speakers = new("pulse_speakers", "Speakers", "PulseAudio") { IsDefault = true };
    private static readonly AudioDevice Microphone = new("usb", "USB microphone", "PulseAudio");

    [TestMethod]
    public async Task PublishesTheOutputsAndTheInputsItFinds()
    {
        var outputs = new Mock<IAudioDeviceService>();
        outputs.Setup(service => service.GetDevices()).Returns([Speakers]);
        var inputs = new Mock<IAudioInputDeviceService>();
        inputs.Setup(service => service.GetDevices()).Returns([Microphone]);
        var state = new AudioMenuState();
        var job = new AudioDeviceJob(state, outputs.Object, inputs.Object) { FirstReadDelay = TimeSpan.Zero };
        using var cancellation = new CancellationTokenSource();

        var run = job.ExecuteAsync(cancellation.Token);
        await WaitAsync(() => state.Inputs.Count == 1);
        await cancellation.CancelAsync();
        await run;

        Assert.AreEqual("Speakers", state.Outputs.Single().Name);
        Assert.AreEqual("USB microphone", state.Inputs.Single().Name);
    }

    [TestMethod]
    public async Task ListsTheMicrophonesOnceAndDoesNotRescanTheOutputsOnTheFirstTick()
    {
        var outputs = new Mock<IAudioDeviceService>();
        outputs.Setup(service => service.GetDevices()).Returns([Speakers]);
        var inputs = new Mock<IAudioInputDeviceService>();
        inputs.Setup(service => service.GetDevices()).Returns([Microphone]);
        var state = new AudioMenuState();
        var job = new AudioDeviceJob(state, outputs.Object, inputs.Object) { FirstReadDelay = TimeSpan.Zero };
        using var cancellation = new CancellationTokenSource();

        var run = job.ExecuteAsync(cancellation.Token);
        await WaitAsync(() => state.Outputs.Count == 1);
        await cancellation.CancelAsync();
        await run;

        inputs.Verify(service => service.GetDevices(), Times.Once);
        outputs.Verify(service => service.Refresh(), Times.Never);
    }

    [TestMethod]
    public void ScanIntervalIsLongerThanTheReadInterval()
    {
        Assert.IsTrue(AudioDeviceJob.DefaultScanInterval > AudioDeviceJob.Interval);
    }

    private static async Task WaitAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline && !condition())
        {
            await Task.Delay(10);
        }
        Assert.IsTrue(condition(), "the job to publish the devices");
    }
}
