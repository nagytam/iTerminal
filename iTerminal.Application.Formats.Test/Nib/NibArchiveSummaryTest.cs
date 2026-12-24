using iTerminal.Application.Formats.Nib;
using iConsole.Test.Common;

namespace iTerminal.Application.Formats.Test.Nib;

/// <summary>The nib (.nib) reader and the compiled storyboard reader, on the examples in Test/FileTypes.</summary>
[TestClass]
public class NibArchiveSummaryTest
{
    [TestMethod]
    public void NibExample_ListsTheKeysTheObjectsUse()
    {
        var lines = NibArchiveSummary.Summarize(SampleFiles.Bytes("example.nib")).ToList();

        Assert.AreEqual("Interface Builder nib (NIBArchive)", lines[0]);
        CollectionAssert.Contains(lines, "Format version: 1");
        CollectionAssert.Contains(lines, "Keys used by the objects: 5");
        CollectionAssert.Contains(lines, "  NSWindowRect");
        CollectionAssert.Contains(lines, "The objects, their classes and values are not decoded.");
    }

    [TestMethod]
    public void NibWhoseKeyTableDoesNotReachTheObjects_IsRefused()
    {
        byte[] bytes = SampleFiles.Bytes("example.nib");
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(10 + 4 * 4), 4);

        Assert.ThrowsExactly<FormatException>(() => NibArchiveSummary.Summarize(bytes));
    }

    [TestMethod]
    public void StoryboardScene_ReadsAsANib()
    {
        byte[] scene = File.ReadAllBytes(Path.Combine(SampleFiles.Path("example.storyboardc"), "scene-1.nib"));

        var lines = CompiledStoryboardSummary.Summarize(scene).ToList();

        CollectionAssert.Contains(lines, "Keys used by the objects: 5");
    }

    [TestMethod]
    public void StoryboardInfo_ReadsAsAPropertyList()
    {
        byte[] info = File.ReadAllBytes(Path.Combine(SampleFiles.Path("example.storyboardc"), "Info.plist"));

        var lines = CompiledStoryboardSummary.Summarize(info).ToList();

        Assert.AreEqual("Compiled storyboard property list (Info.plist)", lines[0]);
        CollectionAssert.Contains(lines, "Name: Main");
    }

    [TestMethod]
    public void StoryboardFileThatIsNeither_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => CompiledStoryboardSummary.Summarize(System.Text.Encoding.UTF8.GetBytes("<document/>")));
    }
}
