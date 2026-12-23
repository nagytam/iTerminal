using System.Buffers.Binary;
using System.Text;
using iConsole.Data;
using iConsole.Model;
using iConsole.Test.Services;
using iTerminal.Application.Formats.MacOs;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Test.MacOs;

/// <summary>The disk image (.dmg) and flat package (.pkg) readers, checked on the examples in Test/FileTypes, which Apple's own hdiutil and pkgbuild wrote.</summary>
[TestClass]
public class MacOsPackageTest
{
    private static byte[] Sample(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    private static FileToTextConverterService CreateService() =>
        new(new iTerminal.Application.Formats.Services.XpsTextReader(new iTerminal.Application.Formats.Xps.XpsDocumentReader()));

    [TestMethod]
    public void DmgExample_ReadsTheImageAndItsPartitions()
    {
        var lines = DiskImageReader.Read(Sample("example.dmg")).ToList();

        CollectionAssert.Contains(lines, "Apple disk image (UDIF)");
        CollectionAssert.Contains(lines, "Image variant: read-only compressed (UDZO or UDBZ, or ADC)");
        CollectionAssert.Contains(lines, "Checksum of the image: CRC-32");
        CollectionAssert.Contains(lines, "Checksum of the data: none");
        CollectionAssert.Contains(lines, "Encryption: none");
        Assert.IsTrue(lines.Any(line => line.Contains("zlib", StringComparison.Ordinal)), "Expected a partition with zlib-compressed blocks.");
        Assert.IsTrue(lines.Any(line => line.Contains("Apple_APFS", StringComparison.Ordinal)), "Expected the APFS partition.");
    }

    [TestMethod]
    public void DmgExample_ReachesTheFileThroughTheTextConverter()
    {
        var url = new Url(Path.Combine(AppContext.BaseDirectory, "FileTypes", "example.dmg"));
        var textModel = new TextModel();

        CreateService().ReadFileAsync(url, new LocalFileSystemAdapter(), textModel).GetAwaiter().GetResult();

        Assert.AreEqual("Apple disk image (UDIF)", textModel.Lines.First());
    }

    [TestMethod]
    public void DmgWithoutTrailer_SaysSo()
    {
        var lines = DiskImageReader.Read(Encoding.UTF8.GetBytes("not a disk image"));

        CollectionAssert.AreEqual(new[] { "[Not an Apple disk image: no UDIF trailer at the end of the file]" }, lines.ToList());
    }

    [TestMethod]
    public void DmgWithPartitionTableOutsideTheFile_SaysSoAndDoesNotThrow()
    {
        byte[] content = Sample("example.dmg");
        int trailer = content.Length - 512;
        BinaryPrimitives.WriteUInt64BigEndian(content.AsSpan(trailer + 216), (ulong)content.Length + 1);

        var lines = DiskImageReader.Read(content);

        Assert.IsTrue(lines.Any(line => line.Contains("lies outside the file", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void PkgExample_ReadsThePackageInfoAndTheContents()
    {
        var lines = FlatPackageReader.Read(Sample("example.pkg")).ToList();

        CollectionAssert.Contains(lines, "macOS flat installer package (.pkg)");
        CollectionAssert.Contains(lines, "Identifier: org.example.iterminal.sample");
        CollectionAssert.Contains(lines, "Version: 1.0");
        CollectionAssert.Contains(lines, "Install location: /");
        Assert.IsTrue(lines.Any(line => line.Trim() == "Payload" || line.StartsWith("  Payload", StringComparison.Ordinal)), "Expected the Payload entry.");
        Assert.IsTrue(lines.Any(line => line.Contains("PackageInfo", StringComparison.Ordinal)), "Expected the PackageInfo entry.");
    }

    [TestMethod]
    public void PkgExample_ReachesTheFileThroughTheTextConverter()
    {
        var url = new Url(Path.Combine(AppContext.BaseDirectory, "FileTypes", "example.pkg"));
        var textModel = new TextModel();

        CreateService().ReadFileAsync(url, new LocalFileSystemAdapter(), textModel).GetAwaiter().GetResult();

        Assert.AreEqual("macOS flat installer package (.pkg)", textModel.Lines.First());
    }

    [TestMethod]
    public void PkgWithoutXarHeader_SaysSo()
    {
        var lines = FlatPackageReader.Read(Encoding.UTF8.GetBytes("plain text, not a package"));

        CollectionAssert.AreEqual(new[] { "[Not a flat macOS package: no xar header at the start of the file]" }, lines.ToList());
    }
}
