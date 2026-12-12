using System.IO.Compression;
using iTerminal.Application.Formats.R;

namespace iTerminal.Application.Formats.Test.R;

/// <summary>The R serialization header summary, checked on the RDS and RData examples in Test/FileTypes.</summary>
[TestClass]
public class RSerializationSummaryTest
{
    private static byte[] Sample(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void RdsExample_ReadsTheHeaderOfACompressedObject()
    {
        var lines = RSerializationSummary.Summarize("example.rds", Sample("example.rds"));

        CollectionAssert.Contains(lines.ToList(), "R object (RDS)");
        CollectionAssert.Contains(lines.ToList(), "Serialization: XDR (big-endian binary)");
        CollectionAssert.Contains(lines.ToList(), "Compression: gzip");
        CollectionAssert.Contains(lines.ToList(), "Serialization version: 3");
        CollectionAssert.Contains(lines.ToList(), "Written by R 4.3.2");
    }

    [TestMethod]
    public void RdataExample_IsAWorkspace()
    {
        var lines = RSerializationSummary.Summarize("example.rdata", Sample("example.rdata"));

        Assert.IsTrue(lines[0].StartsWith("R workspace (RData)", StringComparison.Ordinal));
        CollectionAssert.Contains(lines.ToList(), "Written by R 4.3.2");
    }

    [TestMethod]
    public void AsciiSerialization_ReadsTheVersionWords()
    {
        byte[] text = "A\n3\n263168\n197888\n5\nUTF-8\n"u8.ToArray();
        using var memory = new MemoryStream();
        using (var gzip = new GZipStream(memory, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(text);
        }

        var lines = RSerializationSummary.Summarize("object.rds", memory.ToArray());

        CollectionAssert.Contains(lines.ToList(), "Serialization: ASCII text");
        CollectionAssert.Contains(lines.ToList(), "Native encoding: UTF-8");
    }

    [TestMethod]
    public void WorkspaceWithoutHeader_Throws()
    {
        Assert.ThrowsExactly<FormatException>(() =>
            RSerializationSummary.Summarize("data.rdata", "not an R workspace"u8.ToArray()));
    }
}
