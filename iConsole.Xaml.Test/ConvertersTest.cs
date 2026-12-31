using System.Globalization;

namespace iConsole.Xaml.Test;

[TestClass]
public class ConvertersTest
{
    private static object? Convert(IValueConverter converter, object? value) =>
        converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

    [TestMethod]
    public void Not_IsTheOpposite_BothWays()
    {
        Assert.AreEqual(false, Convert(Converters.Not, true));
        Assert.AreEqual(true, Convert(Converters.Not, false));
        Assert.AreEqual(true, Converters.Not.ConvertBack(false, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void HasValue_AndIsEmpty_AreOpposites()
    {
        foreach (var (value, has) in new (object?, bool)[] { (null, false), (false, false), ("", false), (Array.Empty<int>(), false), ("a", true), (new[] { 1 }, true), (0, true) })
        {
            Assert.AreEqual(has, Convert(Converters.HasValue, value), $"{value}");
            Assert.AreEqual(!has, Convert(Converters.IsEmpty, value), $"{value}");
        }
    }
}
