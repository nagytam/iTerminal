using System.Text;
using iTerminal.Application.Formats.Plist;
using iConsole.Test.Common;

namespace iTerminal.Application.Formats.Test.Plist;

/// <summary>The binary property list reader, on a storyboard's Info.plist written by plistlib and a generated property list.</summary>
[TestClass]
public class BinaryPropertyListTest
{
    [TestMethod]
    public void StoryboardInfoPlist_ReadsItsValues()
    {
        var info = (PlistDictionary)BinaryPropertyList.Read(File.ReadAllBytes(Path.Combine(SampleFiles.Path("example.storyboardc"), "Info.plist")))!;

        Assert.AreEqual("Main", info["Name"]);
        Assert.AreEqual(1L, info["IBDocumentVersion"]);
        Assert.AreEqual("1.0", info["InterfaceBuilderVersion"]);
        Assert.AreEqual("scene-1", (((PlistArray)info["Scenes"]!).Items[0]));
    }

    [TestMethod]
    public void StoryboardInfoPlist_IsShownAsAnOutline()
    {
        var info = BinaryPropertyList.Read(File.ReadAllBytes(Path.Combine(SampleFiles.Path("example.storyboardc"), "Info.plist")));

        var lines = BinaryPropertyList.Lines(info);

        CollectionAssert.Contains(lines.ToList(), "Name: Main");
        CollectionAssert.Contains(lines.ToList(), "Scenes:");
        CollectionAssert.Contains(lines.ToList(), "  - scene-1");
    }

    [TestMethod]
    public void ValuesOfEveryKindAreRead()
    {
        // A dictionary with a string, an integer, a real, a boolean, a date and data, written by plistlib in binary form.
        byte[] bytes =
        [
            0x62, 0x70, 0x6C, 0x69, 0x73, 0x74, 0x30, 0x30, 0xD6, 0x01, 0x02, 0x03,
            0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x54, 0x62, 0x6C,
            0x6F, 0x62, 0x54, 0x66, 0x6C, 0x61, 0x67, 0x56, 0x6E, 0x75, 0x6D, 0x62,
            0x65, 0x72, 0x54, 0x72, 0x65, 0x61, 0x6C, 0x54, 0x74, 0x65, 0x78, 0x74,
            0x54, 0x77, 0x68, 0x65, 0x6E, 0x43, 0x01, 0x02, 0x03, 0x09, 0x11, 0x01,
            0x2C, 0x23, 0x40, 0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x65, 0x00,
            0x68, 0x00, 0xE9, 0x00, 0x6C, 0x00, 0x6C, 0x00, 0x6F, 0x33, 0x41, 0xC8,
            0x6E, 0x4C, 0x00, 0x00, 0x00, 0x00, 0x08, 0x15, 0x1A, 0x1F, 0x26, 0x2B,
            0x30, 0x35, 0x39, 0x3A, 0x3D, 0x46, 0x51, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x01, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x0D, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x5A,
        ];

        var outline = BinaryPropertyList.Lines(BinaryPropertyList.Read(bytes)).ToList();

        CollectionAssert.Contains(outline, "text: héllo");
        CollectionAssert.Contains(outline, "number: 300");
        CollectionAssert.Contains(outline, "real: 2.5");
        CollectionAssert.Contains(outline, "flag: true");
        CollectionAssert.Contains(outline, "when: 2026-12-24 00:00:00 UTC");
        CollectionAssert.Contains(outline, "blob: <3 bytes of data>");
    }

    [TestMethod]
    public void ANonPropertyList_IsRefused()
    {
        Assert.ThrowsExactly<FormatException>(() => BinaryPropertyList.Read(Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><plist/>")));
    }

    [TestMethod]
    public void ATruncatedPropertyList_IsRefused()
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(SampleFiles.Path("example.storyboardc"), "Info.plist"));

        Assert.ThrowsExactly<FormatException>(() => BinaryPropertyList.Read(bytes[..(bytes.Length - 40)]));
    }
}
