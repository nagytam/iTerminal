using iTerminal.Domain.Data;
using iTerminal.Presentation.Widgets.Controls.MenuBar;
using iTerminal.Presentation.Widgets.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using iTerminal.Core.Controls.MenuBar;
using iTerminal.Core.Data;
using iTerminal.Core.Services;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Presentation.Widgets.Test.Controls.MenuBar;

[TestClass]
public class WeatherIndicatorTest
{
    private static (WeatherIndicator Indicator, WeatherService Service) Create(WeatherInfo? weather = null)
    {
        var service = new WeatherService { CurrentWeather = weather };
        return (new WeatherIndicator(service, TestTheme()), service);
    }

    private static WeatherInfo Budapest() => new() { LocationName = "Budapest", TemperatureC = 21.5 };

    [Timeout(60_000)]
    [TestMethod]
    public void BeforeTheFirstReadingItSaysItIsLoading()
    {
        var (indicator, _) = Create();

        StringAssert.StartsWith(indicator.Describe(20), "Weather ");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ShowsThePlaceAndTheTemperature()
    {
        var (indicator, _) = Create(Budapest());

        Assert.AreEqual($"Budapest {21.5:0.#}°C".PadRight(20), indicator.Describe(20));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ACachedReadingUsesTheSameMarkerAsTheQuotes()
    {
        // It said "[CACHED]" beside the quotes' "[C]".
        var (indicator, service) = Create(Budapest());
        service.IsFromCache = true;

        StringAssert.StartsWith(indicator.Describe(40), QuoteIndicator.CachedMarker + " Budapest");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ANarrowCachedReadingKeepsThePlaceAndTheTemperature()
    {
        // "[cached] Budapest 21.5°C" is 24 columns; a 19-column slot used to show "[cached]...ch 4.8°C", losing the place.
        var (indicator, service) = Create(Budapest());
        service.IsFromCache = true;

        Assert.AreEqual("* Budapest 21.5°C".PadRight(19), indicator.Describe(19));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheTextFitsItsWidth()
    {
        var (indicator, service) = Create(new WeatherInfo { LocationName = "Llanfairpwllgwyngyll station", TemperatureC = 9 });
        service.IsFromCache = true;
        service.IsRefreshing = true;

        var text = indicator.Describe(20);

        Assert.AreEqual(20, text.Length);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void DrawFillsItsWidth()
    {
        var (indicator, _) = Create(Budapest());
        indicator.ViewSize = new iConsole.Data.Size(20, 1);
        var buffer = new iConsole.Test.Core.ScreenBuffer(20, 1);

        indicator.Draw(buffer);

        StringAssert.StartsWith(buffer.Line(0), "Budapest");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFailedAttempt_SaysUnavailableInsteadOfSpinningForever()
    {
        // Offline, the spinner used to run on with no sign that nothing was coming.
        var (indicator, service) = Create();
        service.LastRefreshFailed = true;

        Assert.AreEqual("Weather unavailable".PadRight(20), indicator.Describe(20));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AFailedAttemptBeingRetried_KeepsTheSpinner()
    {
        var (indicator, service) = Create();
        service.LastRefreshFailed = true;
        service.IsRefreshing = true;

        StringAssert.StartsWith(indicator.Describe(20), "Weather ");
    }
}
