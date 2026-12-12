using iConsole.Services;
using iTerminal.Application.Services;
using iTerminal.Core.Services;
using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Widgets.Dialogs.Travel;
using iTerminal.Presentation.Widgets.Services.Travel;
using iTerminal.Presentation.Widgets.Services.Weather;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;

namespace iTerminal.Presentation.Widgets.Test.Dialogs.Travel;

/// <summary>Tools > Timetables: the three ways in (home, a place, a stop name), Enter for the departures, and the status lines.</summary>
[TestClass]
public class TravelDialogTest
{
    private static readonly TravelFeed Swiss = new("ch", "CH", "Switzerland", "unused");
    private static readonly SavedPlace Home = new("Zürich", "Zürich", "Switzerland", 47.3769, 8.5417, "Europe/Zurich");
    private static readonly TravelStop Station = new("ch", "S1", "Zürich, Bahnhof", 47.378, 8.540, 120);
    private static readonly TravelStop Bern = new("ch", "S2", "Bern", 46.948, 7.439);

    private sealed record Harness(TravelDialog Dialog, Mock<ITravelService> Travel, Mock<IForecastService> Forecasts);

    private static Harness Create(SavedPlace? home = null, bool imported = true)
    {
        var travel = new Mock<ITravelService>();
        travel.SetupGet(service => service.Feeds).Returns([Swiss]);
        travel.Setup(service => service.IsImported(It.IsAny<TravelFeed>())).Returns(imported);
        travel.Setup(service => service.NearbyStopsAsync(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Station, Bern]);
        travel.Setup(service => service.FindStopsAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Station]);
        travel.Setup(service => service.DeparturesAsync(It.IsAny<TravelStop>(), It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Departure(new DateTime(2026, 12, 7, 8, 0, 0), new DateTimeOffset(2026, 12, 7, 7, 0, 0, TimeSpan.Zero), "IR 15", "Bern", "T1")]);

        var forecasts = new Mock<IForecastService>();
        forecasts.SetupGet(service => service.Home).Returns(home);
        forecasts.Setup(service => service.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PlaceHit("Zürich", "Zürich", "Switzerland", 47.3769, 8.5417, "Europe/Zurich")]);

        var dialog = new TravelDialog(travel.Object, forecasts.Object, Mock.Of<IBeepService>(), new DateTimeProviderService(), TestTheme());
        return new Harness(dialog, travel, forecasts);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5ListsTheStopsNearTheHomePlace()
    {
        Harness harness = Create(Home);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(2, harness.Dialog.Stops.ListModel.ListItems.Count);
        StringAssert.Contains(harness.Dialog.LeftTitle, "Zürich");
        harness.Travel.Verify(service => service.NearbyStopsAsync(Home.Latitude, Home.Longitude, TravelDialog.StopLimit, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F5WithoutAHomePlaceSaysSoAndSearchesNothing()
    {
        Harness harness = Create(home: null);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));

        StringAssert.Contains(harness.Dialog.Status, "home");
        harness.Travel.Verify(service => service.NearbyStopsAsync(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F7SearchesAStopByNameFromTheQueryBox()
    {
        Harness harness = Create();

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F7));
        harness.Dialog.QueryBox.Text = "bahn";
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(1, harness.Dialog.Stops.ListModel.ListItems.Count);
        StringAssert.Contains(harness.Dialog.LeftTitle, "bahn");
        harness.Travel.Verify(service => service.FindStopsAsync("bahn", TravelDialog.StopLimit, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task F6SearchesAPlaceAndListsTheStopsNearItsFirstMatch()
    {
        Harness harness = Create();
        harness.Travel.Setup(service => service.FindStopsAsync("Zurich", It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        harness.Dialog.QueryBox.Text = "Zurich";
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(2, harness.Dialog.Stops.ListModel.ListItems.Count);
        harness.Forecasts.Verify(service => service.SearchAsync("Zurich", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterInThePlaceModeFindsStopsByNameBeforeGeocodingThePlace()
    {
        Harness harness = Create();

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        harness.Dialog.QueryBox.Text = "bahn";
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(1, harness.Dialog.Stops.ListModel.ListItems.Count);
        StringAssert.Contains(harness.Dialog.LeftTitle, "bahn");
        harness.Travel.Verify(service => service.FindStopsAsync("bahn", TravelDialog.StopLimit, It.IsAny<CancellationToken>()), Times.Once);
        harness.Forecasts.Verify(service => service.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterInThePlaceModeFallsBackToThePlaceWhenNoStopIsNamedSo()
    {
        Harness harness = Create();
        harness.Travel.Setup(service => service.FindStopsAsync("Zurich", It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F6));
        harness.Dialog.QueryBox.Text = "Zurich";
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(2, harness.Dialog.Stops.ListModel.ListItems.Count);
        StringAssert.Contains(harness.Dialog.LeftTitle, "Zürich");
        harness.Forecasts.Verify(service => service.SearchAsync("Zurich", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task EnterOnAStopShowsItsDepartures()
    {
        Harness harness = Create(Home);
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F5));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        harness.Dialog.Stops.SetFocus();
        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.Enter));
        await harness.Dialog.RequestTask;
        harness.Dialog.ApplyPendingForTest();

        Assert.AreEqual(1, harness.Dialog.Departures.ListModel.ListItems.Count);
        StringAssert.Contains(harness.Dialog.RightTitle, "Zürich, Bahnhof");
    }

    [TestMethod]
    public void TheSourcesListShowsEachTimetableAsDownloadedOrAvailable()
    {
        Harness downloaded = Create(imported: true);
        Harness available = Create(imported: false);

        Assert.AreEqual(1, downloaded.Dialog.Sources.ListModel.ListItems.Count);
        StringAssert.Contains(downloaded.Dialog.Sources.ListModel.ListItems[0].Value, "downloaded");
        StringAssert.Contains(downloaded.Dialog.Sources.ListModel.ListItems[0].Value, "Switzerland");
        StringAssert.Contains(available.Dialog.Sources.ListModel.ListItems[0].Value, "available");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnImportMarksItsSourceDownloaded()
    {
        Harness harness = Create(imported: false);
        harness.Travel.Setup(service => service.StartImport(It.IsAny<IReadOnlyList<TravelFeed>>()))
            .Callback(() => harness.Travel.Setup(service => service.IsImported(Swiss)).Returns(true))
            .Returns(true);
        harness.Travel.SetupGet(service => service.ImportStatus)
            .Returns(new TravelImportStatus(Swiss, null, new GtfsImportSummary(10, 2, 30, 300, DateTimeOffset.UnixEpoch), null));

        await harness.Dialog.HandleKeyEventAsync(Key(ConsoleKey.F8));

        StringAssert.Contains(harness.Dialog.Sources.ListModel.ListItems[0].Value, "downloaded");
        StringAssert.Contains(harness.Dialog.Status, "10 stops");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task TheFirstOpeningAutoLoadsAndShowsItsProgress()
    {
        Harness harness = Create(imported: false);
        harness.Travel.Setup(service => service.StartAutoLoad()).Returns(true);
        harness.Travel.SetupGet(service => service.ImportStatus)
            .Returns(new TravelImportStatus(Swiss, new GtfsImportProgress(TravelImportPhase.Reading, "stop_times.txt", 50, 100), null, null));

        await harness.Dialog.OnInitializeAsync();

        harness.Travel.Verify(service => service.StartAutoLoad(), Times.Once);
        StringAssert.Contains(harness.Dialog.Status, "reading stop_times.txt, 50%");
    }

    [TestMethod]
    public void TheDownloadLineShowsItsPercentageAndAnErrorIsShownAsOne()
    {
        var downloading = new TravelImportStatus(Swiss, new GtfsImportProgress(TravelImportPhase.Downloading, string.Empty, 150L * 1048576, 300L * 1048576), null, null);
        (string text, bool isError) = TravelDialog.ImportStatusText(downloading);
        StringAssert.Contains(text, "downloading 50%");
        Assert.IsFalse(isError);

        var failed = new TravelImportStatus(Swiss, null, null, "no network");
        (string failedText, bool failedIsError) = TravelDialog.ImportStatusText(failed);
        StringAssert.Contains(failedText, "no network");
        Assert.IsTrue(failedIsError);
    }

    [TestMethod]
    public void TheDepartureLineSaysHowLongToWait()
    {
        var departure = new Departure(new DateTime(2026, 12, 7, 8, 0, 0), new DateTimeOffset(2026, 12, 7, 7, 0, 0, TimeSpan.Zero), "IR 15", "Bern", "T1");

        StringAssert.Contains(TravelDialog.DepartureText(departure, new DateTimeOffset(2026, 12, 7, 6, 30, 0, TimeSpan.Zero)), "in 30 min");
        StringAssert.Contains(TravelDialog.DepartureText(departure, new DateTimeOffset(2026, 12, 7, 6, 59, 40, TimeSpan.Zero)), "now");
    }

    [TestMethod]
    public void DistancesReadInMetresThenKilometres()
    {
        Assert.AreEqual("350 m", TravelDialog.FormatDistance(350));
        Assert.AreEqual("1.5 km", TravelDialog.FormatDistance(1500));
    }
}
