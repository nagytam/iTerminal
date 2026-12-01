using System.Runtime.CompilerServices;
using iConsole.Emulation;
using iConsole.Helper;

namespace iConsole.Test.Emulation;

[TestClass]
public class EmulatorValueTypesTest
{
    [TestMethod]
    public void Color_KindsAndEquality()
    {
        Assert.AreEqual(EmulatorColorKind.Default, EmulatorColor.Default.Kind);
        Assert.AreEqual(EmulatorColor.Palette(9), EmulatorColor.Palette(9));
        Assert.AreNotEqual(EmulatorColor.Palette(9), EmulatorColor.Palette(10));
        Assert.AreNotEqual(EmulatorColor.Palette(0), EmulatorColor.Default);
        var rgb = EmulatorColor.FromRgb(1, 2, 3);
        Assert.AreEqual((1, 2, 3), (rgb.Red, rgb.Green, rgb.Blue));
        Assert.AreEqual(EmulatorColorKind.Rgb, rgb.Kind);
    }

    [TestMethod]
    public void Cell_IsAtMost24Bytes()
    {
        Assert.IsTrue(Unsafe.SizeOf<EmulatorCell>() <= 24, $"size was {Unsafe.SizeOf<EmulatorCell>()}");
    }

    [TestMethod]
    public void Row_EqualityIsCellByCell()
    {
        var a = new EmulatorRow([EmulatorCell.Blank, new EmulatorCell('x', SgrAttribute.None, EmulatorColor.Default, EmulatorColor.Default)]);
        var b = new EmulatorRow([EmulatorCell.Blank, new EmulatorCell('x', SgrAttribute.None, EmulatorColor.Default, EmulatorColor.Default)]);
        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        Assert.AreNotEqual(a, new EmulatorRow([EmulatorCell.Blank, EmulatorCell.Blank]));
    }
}
