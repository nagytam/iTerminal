using iConsole.Helper;

namespace iConsole.Test.Helper;

[TestClass]
public class AnsiSgrTest
{
    [TestMethod]
    public void Parse_EmptyMeansReset()
    {
        var changes = AnsiSgr.Parse(string.Empty);
        Assert.AreEqual(1, changes.Count);
        Assert.AreEqual(SgrKind.Reset, changes[0].Kind);
    }

    [TestMethod]
    public void Parse_AttributeCodes_SetAndClear()
    {
        var set = AnsiSgr.Parse("1;3;4;5;7;8;9");
        CollectionAssert.AreEqual(
            new[] { SgrAttribute.Bold, SgrAttribute.Italic, SgrAttribute.Underline, SgrAttribute.Blink, SgrAttribute.Reverse, SgrAttribute.Hidden, SgrAttribute.Strikethrough },
            set.Select(c => c.Flag).ToArray());
        Assert.IsTrue(set.All(c => c.On));

        var twentyOne = AnsiSgr.Parse("21");
        Assert.AreEqual(SgrAttribute.Underline, twentyOne[0].Flag);
        Assert.IsTrue(twentyOne[0].On);

        var twentyTwo = AnsiSgr.Parse("22");
        CollectionAssert.AreEqual(new[] { SgrAttribute.Bold, SgrAttribute.Dim }, twentyTwo.Select(c => c.Flag).ToArray());
        Assert.IsTrue(twentyTwo.All(c => !c.On));

        var offs = AnsiSgr.Parse("23;24;25;27;28;29");
        CollectionAssert.AreEqual(
            new[] { SgrAttribute.Italic, SgrAttribute.Underline, SgrAttribute.Blink, SgrAttribute.Reverse, SgrAttribute.Hidden, SgrAttribute.Strikethrough },
            offs.Select(c => c.Flag).ToArray());
        Assert.IsTrue(offs.All(c => !c.On));
    }

    [TestMethod]
    public void Parse_StandardAndBrightColours_MapToPaletteIndexes()
    {
        var foreground = AnsiSgr.Parse("31;96");
        Assert.AreEqual(SgrKind.ForegroundPalette, foreground[0].Kind);
        Assert.AreEqual(1, foreground[0].Index);
        Assert.AreEqual(14, foreground[1].Index);

        var background = AnsiSgr.Parse("42;107");
        Assert.AreEqual(SgrKind.BackgroundPalette, background[0].Kind);
        Assert.AreEqual(2, background[0].Index);
        Assert.AreEqual(15, background[1].Index);
    }

    [TestMethod]
    public void Parse_DefaultColours()
    {
        var changes = AnsiSgr.Parse("39;49");
        Assert.AreEqual(SgrKind.ForegroundDefault, changes[0].Kind);
        Assert.AreEqual(SgrKind.BackgroundDefault, changes[1].Kind);
    }

    [TestMethod]
    public void Parse_ExtendedColours_SemicolonAndColonForms()
    {
        var palette = AnsiSgr.Parse("38;5;196");
        Assert.AreEqual(SgrKind.ForegroundPalette, palette[0].Kind);
        Assert.AreEqual(196, palette[0].Index);

        var rgb = AnsiSgr.Parse("48;2;10;20;30");
        Assert.AreEqual(SgrKind.BackgroundRgb, rgb[0].Kind);
        Assert.AreEqual((10, 20, 30), (rgb[0].Red, rgb[0].Green, rgb[0].Blue));

        var colonPalette = AnsiSgr.Parse("38:5:200");
        Assert.AreEqual(200, colonPalette[0].Index);

        var colonRgb = AnsiSgr.Parse("38:2:1:2:3");
        Assert.AreEqual((1, 2, 3), (colonRgb[0].Red, colonRgb[0].Green, colonRgb[0].Blue));

        var colonRgbWithColourSpace = AnsiSgr.Parse("38:2::255:0:9");
        Assert.AreEqual((255, 0, 9), (colonRgbWithColourSpace[0].Red, colonRgbWithColourSpace[0].Green, colonRgbWithColourSpace[0].Blue));
    }

    [TestMethod]
    public void Parse_ExtendedColourFollowedByAttribute_KeepsTheAttribute()
    {
        var changes = AnsiSgr.Parse("38;5;1;1");
        Assert.AreEqual(2, changes.Count);
        Assert.AreEqual(SgrKind.ForegroundPalette, changes[0].Kind);
        Assert.AreEqual(SgrAttribute.Bold, changes[1].Flag);
    }

    [TestMethod]
    public void Parse_TruncatedExtendedColour_ProducesNoChange()
    {
        Assert.AreEqual(0, AnsiSgr.Parse("38;5").Count);
        Assert.AreEqual(0, AnsiSgr.Parse("48;2;1;2").Count);
    }

    [TestMethod]
    public void Parse_UnknownCodeAndOverline_ProduceNoChange()
    {
        Assert.AreEqual(0, AnsiSgr.Parse("53").Count);
        Assert.AreEqual(0, AnsiSgr.Parse("55").Count);
        Assert.AreEqual(0, AnsiSgr.Parse("77").Count);
    }

    [TestMethod]
    public void Parse_ClampsPaletteAndRgbToTheByteRange()
    {
        Assert.AreEqual(255, AnsiSgr.Parse("38;5;999")[0].Index);
        var rgb = AnsiSgr.Parse("38;2;300;-1;256");
        Assert.AreEqual(0, rgb[0].Green);
        Assert.AreEqual(255, rgb[0].Red);
        Assert.AreEqual(255, rgb[0].Blue);
    }

    [TestMethod]
    public void Parse_EmptyParameterMeansZero()
    {
        var changes = AnsiSgr.Parse("1;;31");
        Assert.AreEqual(3, changes.Count);
        Assert.AreEqual(SgrKind.Reset, changes[1].Kind);
    }
}
