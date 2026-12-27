using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Core.Data;
using iTerminal.Infrastructure.Services;
using iTerminal.Core.Services;
using iTerminal.Presentation.Widgets.Jobs;
using iTerminal.Presentation.Widgets.Services;
using Moq;

namespace iTerminal.Presentation.Widgets.Test.Jobs;

[TestClass]
public class OnlineQuoteJobChromeTest
{
    private static OnlineQuoteJob NewJob(Mock<IRuntimeDependencyService> runtime) =>
        new(new OnlineQuoteService(), new Mock<ICacheService>().Object, runtime.Object);

    [Timeout(60_000)]
    [TestMethod]
    public void MissingChromeIsRequestedAsTheChromiumDependency()
    {
        var runtime = new Mock<IRuntimeDependencyService>();
        var job = NewJob(runtime);

        bool requested = job.RequestChromeInstall(new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc));

        Assert.IsTrue(requested);
        runtime.Verify(s => s.StartInstall(It.Is<IReadOnlyCollection<string>>(ids => ids.SequenceEqual(new[] { "chromium" }))), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheRequestIsNotRepeatedUntilTheRetryIntervalHasPassed()
    {
        var runtime = new Mock<IRuntimeDependencyService>();
        var job = NewJob(runtime);
        DateTime start = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);

        Assert.IsTrue(job.RequestChromeInstall(start));
        Assert.IsFalse(job.RequestChromeInstall(start.AddMinutes(9)));
        Assert.IsTrue(job.RequestChromeInstall(start + OnlineQuoteJob.ChromeInstallRetryInterval));

        runtime.Verify(s => s.StartInstall(It.IsAny<IReadOnlyCollection<string>>()), Times.Exactly(2));
    }
}
