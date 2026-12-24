using iTerminal.Application.Formats.Mail;
using iTerminal.Application.Formats.MacOs;
using iTerminal.Application.Formats.WebArchive;
using iConsole.Data;
using iConsole.Model;
using iConsole.Test.Common;
using iConsole.Test.Services;
using iTerminal.Application.Formats.Services;

namespace iTerminal.Application.Formats.Test.MacOs;

/// <summary>The icon (.icns), compiled AppleScript (.scpt), Mail message (.emlx) and web archive (.webarchive) readers, on the examples in Test/FileTypes.</summary>
[TestClass]
public class AppleFormatSummaryTest
{
    private static FileToTextConverterService CreateService() =>
        new(new iTerminal.Application.Formats.Services.XpsTextReader(new iTerminal.Application.Formats.Xps.XpsDocumentReader()));

    [TestMethod]
    public void IcnsExample_ListsEveryPictureWithItsEncoding()
    {
        var lines = IcnsSummary.Summarize(SampleFiles.Bytes("example.icns")).ToList();

        Assert.AreEqual("Apple icon file (icns)", lines[0]);
        string pictures = lines.Single(line => line.StartsWith("Pictures:", StringComparison.Ordinal));
        int count = int.Parse(pictures["Pictures: ".Length..], System.Globalization.CultureInfo.InvariantCulture);
        Assert.IsTrue(count >= 4, "Expected at least four pictures.");
        Assert.AreEqual(count, lines.Count(line => line.Contains("PNG", StringComparison.Ordinal) || line.Contains("property list", StringComparison.Ordinal) || line.Contains("raw or RLE", StringComparison.Ordinal) || line.Contains("JPEG 2000", StringComparison.Ordinal)));
        Assert.IsTrue(lines.Any(line => line.StartsWith("ic07", StringComparison.Ordinal) && line.Contains("128 × 128", StringComparison.Ordinal) && line.Contains("PNG", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void IcnsWithAPictureRunningPastTheFile_IsRefused()
    {
        byte[] bytes = SampleFiles.Bytes("example.icns");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(12), uint.MaxValue);

        Assert.ThrowsExactly<FormatException>(() => IcnsSummary.Summarize(bytes));
    }

    [TestMethod]
    public void ScptExample_ListsTheLanguageVersionAndTheTextKept()
    {
        var lines = CompiledScriptSummary.Summarize(SampleFiles.Bytes("example.scpt")).ToList();

        CollectionAssert.Contains(lines, "Compiled with language version: 1.101.10");
        CollectionAssert.Contains(lines, "  greet");
        Assert.IsTrue(lines.Any(line => line.Contains("A small AppleScript for the iTerminal sample set.", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ScptWithoutTheHeader_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => CompiledScriptSummary.Summarize(System.Text.Encoding.UTF8.GetBytes("display dialog \"hi\"")));
    }

    [TestMethod]
    public void EmlxExample_ReadsTheMessageWithoutItsTrailer()
    {
        var lines = EmlxReader.Read(SampleFiles.Bytes("example.emlx")).ToList();

        Assert.IsTrue(lines.Any(line => line.Contains("iTerminal emlx sample", StringComparison.Ordinal)), "Expected the subject.");
        Assert.IsTrue(lines.Any(line => line.Contains("stored the way Apple Mail stores one", StringComparison.Ordinal)), "Expected the body.");
        Assert.IsFalse(lines.Any(line => line.Contains("flags", StringComparison.Ordinal)), "The trailer is not shown.");
    }

    [TestMethod]
    public void EmlxWithALengthPastTheEnd_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => EmlxReader.Read(System.Text.Encoding.ASCII.GetBytes("99999\nFrom: a\n")));
        Assert.ThrowsExactly<FormatException>(() => EmlxReader.Read(System.Text.Encoding.ASCII.GetBytes("not a length\n")));
    }

    [TestMethod]
    public void WebArchiveExample_ReadsThePageAndItsAddressAndType()
    {
        var lines = WebArchiveReader.Read(SampleFiles.Bytes("example.webarchive")).ToList();

        Assert.AreEqual("Safari web archive (.webarchive)", lines[0]);
        Assert.IsTrue(lines.Any(line => line.StartsWith("Type: text/html", StringComparison.Ordinal)));
        Assert.IsTrue(lines.Any(line => line.Contains("iTerminal sample page", StringComparison.Ordinal)), "Expected the page's text.");
        Assert.IsTrue(lines.Any(line => line.Contains("First item", StringComparison.Ordinal)), "Expected the list items.");
    }

    [TestMethod]
    public void WebArchiveExample_ReachesTheFileThroughTheTextConverter()
    {
        var url = new Url(SampleFiles.Path("example.webarchive"));
        var textModel = new TextModel();

        CreateService().ReadFileAsync(url, new LocalFileSystemAdapter(), textModel).GetAwaiter().GetResult();

        Assert.AreEqual("Safari web archive (.webarchive)", textModel.Lines.First());
    }

    [TestMethod]
    public void ScptExample_ReachesTheFileThroughTheTextConverter()
    {
        var url = new Url(SampleFiles.Path("example.scpt"));
        var textModel = new TextModel();

        CreateService().ReadFileAsync(url, new LocalFileSystemAdapter(), textModel).GetAwaiter().GetResult();

        Assert.AreEqual("Compiled AppleScript (.scpt, Open Scripting Architecture)", textModel.Lines.First());
    }
}
