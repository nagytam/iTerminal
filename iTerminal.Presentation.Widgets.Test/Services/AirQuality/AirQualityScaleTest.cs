using iTerminal.Presentation.Widgets.Services.AirQuality;

namespace iTerminal.Presentation.Widgets.Test.Services.AirQuality;

[TestClass]
public class AirQualityScaleTest
{
    [Timeout(60_000)]
    [DataTestMethod]
    [DataRow(10, AqiBand.Good)]
    [DataRow(30, AqiBand.Fair)]
    [DataRow(55, AqiBand.Moderate)]
    [DataRow(70, AqiBand.Poor)]
    [DataRow(90, AqiBand.VeryPoor)]
    [DataRow(150, AqiBand.ExtremelyPoor)]
    public void AqiBandOf_MapsTheEuropeanScale(double index, AqiBand expected)
    {
        Assert.AreEqual(expected, AirQualityScale.AqiBandOf(index));
    }

    [Timeout(60_000)]
    [DataTestMethod]
    [DataRow(0, UvBand.Low)]
    [DataRow(4, UvBand.Moderate)]
    [DataRow(7, UvBand.High)]
    [DataRow(9, UvBand.VeryHigh)]
    [DataRow(12, UvBand.Extreme)]
    public void UvBandOf_MapsTheWhoScale(double index, UvBand expected)
    {
        Assert.AreEqual(expected, AirQualityScale.UvBandOf(index));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParseCurrent_ReadsTheCurrentValues()
    {
        var json = """{"current":{"time":"2027-01-01T16:00","european_aqi":42,"us_aqi":20,"pm2_5":6.9,"pm10":14.2,"ozone":42.0,"nitrogen_dioxide":28.6,"uv_index":0.0}}""";

        var values = AirQualityScale.ParseCurrent(json);

        Assert.AreEqual(42, values.EuropeanAqi, 0.001);
        Assert.AreEqual(6.9, values.Pm25, 0.001);
        Assert.AreEqual(28.6, values.NitrogenDioxide, 0.001);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ParsePeakUv_ReadsTheFirstDayOfTheForecast()
    {
        var json = """{"daily":{"time":["2027-01-01","2027-01-02"],"uv_index_max":[3.4,5.0]}}""";

        Assert.AreEqual(3.4, AirQualityScale.ParsePeakUv(json), 0.001);
    }
}
