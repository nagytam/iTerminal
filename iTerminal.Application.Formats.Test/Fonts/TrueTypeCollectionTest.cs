using iTerminal.Application.Formats.Fonts;
using iTerminal.Application.Formats.MacOs;
using iConsole.Test.Common;

namespace iTerminal.Application.Formats.Test.Fonts;

/// <summary>The font collection (.ttc) and Mac resource-fork font (.dfont) readers, on the examples in Test/FileTypes.</summary>
[TestClass]
public class TrueTypeCollectionTest
{
    [TestMethod]
    public void TtcExample_ListsEveryFaceWithItsNames()
    {
        var lines = TrueTypeCollection.Summarize(SampleFiles.Bytes("example.ttc"));

        Assert.AreEqual("TrueType collection (.ttc)", lines[0]);
        CollectionAssert.Contains(lines.ToList(), "Fonts in the collection: 2");
        CollectionAssert.Contains(lines.ToList(), "Full name: Sample Sans Regular");
        CollectionAssert.Contains(lines.ToList(), "── Font 2 of 2 " + new string('─', 40));
        Assert.IsFalse(lines.Any(line => line.Contains("could not be read", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void TtcFaceWithDamagedOffset_IsReportedAndTheOthersAreShown()
    {
        byte[] bytes = SampleFiles.Bytes("example.ttc");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16), 0xFFFFFFF0);

        var lines = TrueTypeCollection.Summarize(bytes);

        CollectionAssert.Contains(lines.ToList(), "Full name: Sample Sans Regular");
        CollectionAssert.Contains(lines.ToList(), "[This font's table directory could not be read]");
    }

    [TestMethod]
    public void TtcWithoutTheHeader_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => TrueTypeCollection.Summarize(SampleFiles.Bytes("example.ttf")));
    }

    [TestMethod]
    public void DfontExample_ListsTheFontResourcesAndTheirFonts()
    {
        var lines = ResourceForkFontSummary.Summarize(SampleFiles.Bytes("example.dfont")).ToList();

        CollectionAssert.Contains(lines, "Mac resource-fork font (.dfont)");
        CollectionAssert.Contains(lines, "Resources: 3");
        CollectionAssert.Contains(lines, "Font resources: 2");
        CollectionAssert.Contains(lines, "  STR : 1");
        CollectionAssert.Contains(lines, "── Font resource 128 \"Sample Sans\" " + new string('─', 30));
        CollectionAssert.Contains(lines, "Full name: Sample Sans Regular");
        Assert.AreEqual(2, lines.Count(line => line.Contains("Glyphs:", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void DfontWithDataOutsideTheFile_IsRefused()
    {
        byte[] bytes = SampleFiles.Bytes("example.dfont");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(4), (uint)bytes.Length);

        Assert.ThrowsExactly<FormatException>(() => ResourceForkFontSummary.Summarize(bytes));
    }

    [TestMethod]
    public void DfontWithoutAResourceFork_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => ResourceForkFontSummary.Summarize(SampleFiles.Bytes("example.ttf")));
    }
}
