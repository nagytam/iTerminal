using iTerminal.Presentation.Widgets.Services.Alerts;
using iTerminal.Presentation.Widgets.Services.Geo;

namespace iTerminal.Presentation.Widgets.Test.Services.Alerts;

[TestClass]
public class MeteoAlarmSwissProviderTest
{
    private const string Feed = """
    <feed xmlns="http://www.w3.org/2005/Atom" xmlns:cap="urn:oasis:names:tc:emergency:cap:1.2">
      <entry>
        <cap:polygon>46.0,8.0 46.0,9.0 47.0,9.0 47.0,8.0</cap:polygon>
        <cap:identifier>warn-1</cap:identifier>
        <cap:event>Gale force wind</cap:event>
        <cap:severity>Severe</cap:severity>
        <cap:areaDesc>Test valley</cap:areaDesc>
        <cap:onset>2027-01-01T10:00:00+00:00</cap:onset>
        <cap:expires>2027-01-02T01:00:00+00:00</cap:expires>
        <title>Orange Wind Warning issued for Switzerland - Test valley</title>
      </entry>
      <entry>
        <cap:polygon>40.0,1.0 40.0,2.0 41.0,2.0</cap:polygon>
        <cap:identifier>warn-2</cap:identifier>
        <cap:event>Snowfall</cap:event>
        <cap:severity>Moderate</cap:severity>
        <cap:areaDesc>Not a triangle</cap:areaDesc>
      </entry>
      <entry>
        <cap:identifier>warn-3</cap:identifier>
        <cap:event>Heat</cap:event>
        <cap:severity>Extreme</cap:severity>
      </entry>
    </feed>
    """;

    [Timeout(60_000)]
    [TestMethod]
    public void ParseFeed_ReadsWarningsWithAPolygon_AndSkipsTheRest()
    {
        var warnings = MeteoAlarmSwissProvider.ParseFeed(Feed);

        Assert.HasCount(2, warnings);
        var severe = warnings[0];
        Assert.AreEqual("warn-1", severe.Id);
        Assert.AreEqual("Gale force wind", severe.Event);
        Assert.AreEqual("Test valley", severe.Area);
        Assert.IsTrue(severe.IsSevere);
        Assert.IsNotNull(severe.Expires);
        Assert.IsFalse(warnings[1].IsSevere);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Covers_IsTrueInsideTheArea_AndFalseOutside()
    {
        var warning = MeteoAlarmSwissProvider.ParseFeed(Feed)[0];

        Assert.IsTrue(warning.Covers(new GeoPoint(46.5, 8.5)));
        Assert.IsFalse(warning.Covers(new GeoPoint(47.5, 8.5)));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void IsActive_IsFalseOnceExpired()
    {
        var warning = MeteoAlarmSwissProvider.ParseFeed(Feed)[0];

        Assert.IsTrue(warning.IsActive(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero)));
        Assert.IsFalse(warning.IsActive(new DateTimeOffset(2027, 1, 3, 0, 0, 0, TimeSpan.Zero)));
    }
}
