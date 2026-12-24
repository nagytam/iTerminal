using iTerminal.Application.Formats.AssetCatalog;
using iConsole.Test.Common;

namespace iTerminal.Application.Formats.Test.AssetCatalog;

/// <summary>The compiled asset catalog (.car) reader, on the example in Test/FileTypes.</summary>
[TestClass]
public class AssetCatalogSummaryTest
{
    [TestMethod]
    public void CarExample_ReadsTheCoreUiHeaderAndTheNamedBlocks()
    {
        var lines = AssetCatalogSummary.Summarize(SampleFiles.Bytes("example.car")).ToList();

        Assert.AreEqual("Compiled asset catalog (Assets.car)", lines[0]);
        CollectionAssert.Contains(lines, "Store version: 1, blocks: 6");
        CollectionAssert.Contains(lines, "CoreUI version: 1011");
        CollectionAssert.Contains(lines, "Storage version: 17");
        CollectionAssert.Contains(lines, "Renditions in the header: 2");
        CollectionAssert.Contains(lines, "Written by: PROGRAM:iTerminal sample generator");
        CollectionAssert.Contains(lines, "  CARHEADER");
        CollectionAssert.Contains(lines, "  EXTENDED_METADATA");
    }

    [TestMethod]
    public void CarWithoutTheStoreHeader_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => AssetCatalogSummary.Summarize(SampleFiles.Bytes("example.ttf")));
    }

    [TestMethod]
    public void CarWithABlockIndexPastTheFile_IsRefused()
    {
        byte[] bytes = SampleFiles.Bytes("example.car");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16), (uint)bytes.Length + 100);

        Assert.ThrowsExactly<FormatException>(() => AssetCatalogSummary.Summarize(bytes));
    }
}
