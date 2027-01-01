using iTerminal.Presentation.Widgets.Services.Geo;

namespace iTerminal.Presentation.Widgets.Test.Services.Geo;

[TestClass]
public class GeoMathTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void DistanceKm_IsAboutTwoHundredAndTwentyFourKilometres_FromZurichToGeneva()
    {
        var distance = GeoMath.DistanceKm(new GeoPoint(47.3769, 8.5417), new GeoPoint(46.2044, 6.1432));

        Assert.AreEqual(224, distance, 5);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Contains_ReportsInsideAndOutside_ForASquare()
    {
        var square = new[] { new GeoPoint(46, 8), new GeoPoint(46, 9), new GeoPoint(47, 9), new GeoPoint(47, 8) };

        Assert.IsTrue(GeoMath.Contains(square, new GeoPoint(46.5, 8.5)));
        Assert.IsFalse(GeoMath.Contains(square, new GeoPoint(50, 8.5)));
        Assert.IsFalse(GeoMath.Contains(square, new GeoPoint(46.5, 10)));
    }
}
