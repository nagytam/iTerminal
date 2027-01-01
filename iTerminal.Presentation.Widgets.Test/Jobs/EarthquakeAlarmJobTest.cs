using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Jobs;
using iTerminal.Presentation.Widgets.Services.Quakes;
using iTerminal.Presentation.Widgets.Services.Weather;
using Moq;

namespace iTerminal.Presentation.Widgets.Test.Jobs;

[TestClass]
public class EarthquakeAlarmJobTest
{
    private const string Earlier = """{"features":[{"id":"before","properties":{"mag":5.0,"place":"Before","time":1798800000000},"geometry":{"coordinates":[6.1,46.2,10]}}]}""";
    private const string WithNew = """{"features":[{"id":"before","properties":{"mag":5.0,"place":"Before","time":1798800000000},"geometry":{"coordinates":[6.1,46.2,10]}},{"id":"new","properties":{"mag":4.9,"place":"Geneva region","time":1798815000000},"geometry":{"coordinates":[6.2,46.3,8]}}]}""";

    [Timeout(60_000)]
    [TestMethod]
    public async Task CheckAsync_RemembersTheStandingQuakes_AndAnnouncesOnlyNewOnesNearHome()
    {
        var home = new SavedPlace("Zurich", "ZH", "CH", 47.3769, 8.5417, "Europe/Zurich");
        var forecasts = new Mock<IForecastService>();
        forecasts.SetupGet(service => service.Home).Returns(home);
        var settings = new Mock<ISettingsService>();
        var provider = new Mock<IEarthquakeProvider>();
        provider.SetupSequence(service => service.FetchDayAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(UsgsEarthquakeProvider.ParseFeed(Earlier))
            .ReturnsAsync(UsgsEarthquakeProvider.ParseFeed(WithNew));
        var notifications = new Mock<INotificationService>();
        var job = new EarthquakeAlarmJob(settings.Object, forecasts.Object, provider.Object, notifications.Object);

        await job.CheckAsync(CancellationToken.None);
        Assert.AreEqual(0, notifications.Invocations.Count(invocation => invocation.Method.Name == nameof(INotificationService.Notify)));

        await job.CheckAsync(CancellationToken.None);
        Assert.AreEqual(1, notifications.Invocations.Count(invocation => invocation.Method.Name == nameof(INotificationService.Notify)));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CheckAsync_DoesNothing_WithoutAHomePlace()
    {
        var forecasts = new Mock<IForecastService>();
        var provider = new Mock<IEarthquakeProvider>();
        var job = new EarthquakeAlarmJob(new Mock<ISettingsService>().Object, forecasts.Object, provider.Object, new Mock<INotificationService>().Object);

        await job.CheckAsync(CancellationToken.None);

        provider.Verify(service => service.FetchDayAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
