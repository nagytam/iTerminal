using iTerminal.Presentation.Widgets.Services.Geo;
using iTerminal.Presentation.Widgets.Services.Quakes;

namespace iTerminal.Presentation.Widgets.Test.Services.Quakes;

[TestClass]
public class EarthquakeFeedTest
{
    private const string Feed = """
    {
      "type": "FeatureCollection",
      "features": [
        { "type": "Feature", "id": "old",
          "properties": { "mag": 4.8, "place": "Far away", "time": 1798800000000 },
          "geometry": { "type": "Point", "coordinates": [140.0, 35.0, 30.0] } },
        { "type": "Feature", "id": "near",
          "properties": { "mag": 5.1, "place": "Near the lake", "time": 1798815000000 },
          "geometry": { "type": "Point", "coordinates": [6.1, 46.2, 10.5] } },
        { "type": "Feature", "id": "nomag",
          "properties": { "mag": null, "place": "Unmeasured", "time": 1798815100000 },
          "geometry": { "type": "Point", "coordinates": [8.5, 47.4, 5] } }
      ]
    }
    """;

    [Timeout(60_000)]
    [TestMethod]
    public void ParseFeed_ReadsTheEvents_NewestFirst_AndSkipsAnEventWithoutAMagnitude()
    {
        var events = UsgsEarthquakeProvider.ParseFeed(Feed);

        Assert.HasCount(2, events);
        Assert.AreEqual("near", events[0].Id);
        Assert.AreEqual(5.1, events[0].Magnitude, 0.001);
        Assert.AreEqual(46.2, events[0].Location.Latitude, 0.001);
        Assert.AreEqual(6.1, events[0].Location.Longitude, 0.001);
        Assert.AreEqual(10.5, events[0].DepthKm, 0.001);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Near_KeepsOnlyQuakesInRadiusAboveMinimumMagnitude()
    {
        var events = UsgsEarthquakeProvider.ParseFeed(Feed);
        var zurich = new GeoPoint(47.3769, 8.5417);

        var near = UsgsEarthquakeProvider.Near(events, zurich, 500, 4.5);

        Assert.HasCount(1, near);
        Assert.AreEqual("near", near[0].Id);
        Assert.IsEmpty(UsgsEarthquakeProvider.Near(events, zurich, 100, 4.5));
        Assert.IsEmpty(UsgsEarthquakeProvider.Near(events, zurich, 500, 5.5));
    }
}
