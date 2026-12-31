using iTerminal.Application.Media.Video;

namespace iTerminal.Application.Media.Video.Test;

/// <summary>A probe that runs out of time is told apart from one that fails, so its message can say which it was.</summary>
[TestClass]
public class FfprobeRunTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void AProgramThatOutlastsTheLimit_IsReportedAsTimedOut()
    {
        (string program, string[] arguments) = OperatingSystem.IsWindows()
            ? ("ping", new[] { "-n", "10", "127.0.0.1" })
            : ("sleep", new[] { "10" });

        bool ran = FfmpegVideoDecoder.TryRun(program, arguments, TimeSpan.FromMilliseconds(200), out _, out bool timedOut);

        Assert.IsFalse(ran);
        Assert.IsTrue(timedOut);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AProgramThatIsNotThere_IsAFailureAndNotATimeout()
    {
        bool ran = FfmpegVideoDecoder.TryRun("no-such-program-" + Guid.NewGuid().ToString("N"), [], TimeSpan.FromSeconds(5), out _, out bool timedOut);

        Assert.IsFalse(ran);
        Assert.IsFalse(timedOut);
    }
}
