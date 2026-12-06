using iTerminal.Widgets.Services.Travel;

namespace iTerminal.Widgets.Test.Services.Travel;

/// <summary>The timetables in effect: Switzerland built in, other countries from the Travel.Feeds setting.</summary>
[TestClass]
public class TravelFeedCatalogTest
{
    [TestMethod]
    public void SwitzerlandIsBuiltInAndAUserFeedIsAddedAfterIt()
    {
        var settings = new GtfsImporterTest.MemorySettings();
        settings.Set(TravelFeedCatalog.FeedsKey, """[{"id":"hu-bkk","country":"hu","name":"Budapest","source":"https://example.org/gtfs.zip"}]""");

        IReadOnlyList<TravelFeed> feeds = TravelFeedCatalog.Load(settings);

        CollectionAssert.AreEqual(new[] { "ch", "hu-bkk" }, feeds.Select(feed => feed.Id).ToArray());
        Assert.AreEqual("HU", feeds[1].Country, "the country code is kept upper-case");
    }

    [TestMethod]
    public void AUserFeedWithABuiltInIdReplacesIt()
    {
        var settings = new GtfsImporterTest.MemorySettings();
        settings.Set(TravelFeedCatalog.FeedsKey, """[{"id":"ch","country":"CH","name":"Mine","source":"C:\\feeds\\ch.zip"}]""");

        IReadOnlyList<TravelFeed> feeds = TravelFeedCatalog.Load(settings);

        Assert.AreEqual(1, feeds.Count);
        Assert.AreEqual(@"C:\feeds\ch.zip", feeds[0].Source);
    }

    [TestMethod]
    public void EntriesWithoutAUsableIdOrSourceAreSkipped()
    {
        IReadOnlyList<TravelFeed> feeds = TravelFeedCatalog.Parse(
            """[{"id":"Bad Id","source":"x"},{"id":"ok","source":"  "},{"id":"fine","source":"y"}]""");

        CollectionAssert.AreEqual(new[] { "fine" }, feeds.Select(feed => feed.Id).ToArray());
    }

    [TestMethod]
    public void AMalformedSettingIsIgnoredRatherThanFailing()
    {
        Assert.AreEqual(0, TravelFeedCatalog.Parse("[not json").Count);
        Assert.AreEqual(0, TravelFeedCatalog.Parse(null).Count);
    }

    [TestMethod]
    public void IdsNameFilesSoOnlySafeCharactersAreAccepted()
    {
        Assert.IsTrue(TravelFeedCatalog.IsValidId("ch"));
        Assert.IsTrue(TravelFeedCatalog.IsValidId("de-db-2"));
        Assert.IsFalse(TravelFeedCatalog.IsValidId("../x"));
        Assert.IsFalse(TravelFeedCatalog.IsValidId("Upper"));
        Assert.IsFalse(TravelFeedCatalog.IsValidId(""));
    }

    [TestMethod]
    public void DistanceIsAboutRightBetweenTwoCities()
    {
        // Zürich to Bern is roughly 95 km in a straight line.
        double metres = GeoDistance.Meters(47.3769, 8.5417, 46.9480, 7.4474);

        Assert.IsTrue(metres > 90_000 && metres < 100_000, $"was {metres}");
    }
}
