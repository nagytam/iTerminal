using System.Buffers.Binary;
using System.Text;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Model;
using iConsole.Test.Common;
using iConsole.Test.Services;
using iTerminal.Application.Formats.Fonts;
using iTerminal.Application.Formats.MacOs;
using iTerminal.Application.Formats.Services;
using iTerminal.Application.Formats.Xps;
using Moq;

namespace iTerminal.Application.Formats.Test.Services;

/// <summary>Files that once made a reader throw, and a PDF that is not on the local disk.</summary>
[TestClass]
public class DamagedFileRegressionTest
{
    [Timeout(60_000)]
    [TestMethod]
    public void Read_AFontWithACharacterMapOffsetPastFourGigabytesSkipsThatMap()
    {
        byte[] font = SampleFiles.Bytes("example.ttf");
        int tables = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        int entry = Enumerable.Range(0, tables)
            .Select(i => 12 + i * 16)
            .Single(at => Encoding.ASCII.GetString(font, at, 4) == "cmap");
        int cmap = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(entry + 8));
        int records = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(cmap + 2));
        for (int i = 0; i < records; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(font.AsSpan(cmap + 8 + i * 8), 0xFFFFFFFF);
        }

        FontInfo info = FontFileReader.Read(font);

        Assert.AreEqual("Sample Sans", info.FamilyName);
        Assert.AreEqual(0, info.CharacterCount);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Summarize_AResourceForkWithANegativeLookingResourceLengthIsRefused()
    {
        byte[] fork = SampleFiles.Bytes("example.dfont");
        int dataArea = (int)BinaryPrimitives.ReadUInt32BigEndian(fork);
        // The first resource's length is the first four bytes of the data area.
        BinaryPrimitives.WriteUInt32BigEndian(fork.AsSpan(dataArea), 0xFFFFFFFF);

        Assert.ThrowsExactly<FormatException>(() => ResourceForkFontSummary.Summarize(fork));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_APdfThatIsNotOnTheLocalDiskIsReadThroughItsFileSystem()
    {
        byte[] content = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Services", "TestFiles", "sample.pdf"));

        string shown = await ReadThroughFileSystemAsync("inside-an-archive.pdf", content);

        StringAssert.Contains(shown, "Sample PDF Content");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_ADamagedPdfSaysSo()
    {
        string shown = await ReadThroughFileSystemAsync("cut-short.pdf", "%PDF-1.7 and nothing else"u8.ToArray());

        StringAssert.Contains(shown, "This PDF could not be read");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_AWebFontWithADamagedCompressedTableIsShownAsText()
    {
        byte[] font = SampleFiles.Bytes("example.woff");
        int tables = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(12));
        for (int entry = 44; entry < 44 + tables * 20; entry += 20)
        {
            int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(entry + 4));
            int compressed = (int)BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(entry + 8));
            if (compressed < BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(entry + 12)))
            {
                font.AsSpan(offset, compressed).Fill(0xFF);
            }
        }

        string shown = await ReadThroughFileSystemAsync("damaged.woff", font);

        StringAssert.StartsWith(shown, "wOFF");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ReadFileAsync_APictureThatDeclaresBillionsOfPixelsIsNotDecoded()
    {
        // A GIF of a few bytes whose screen and only frame are 65535 x 65535.
        byte[] gif =
        [
            0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0xFF, 0xFF, 0xFF, 0xFF, 0x80, 0x00, 0x00,
            0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF,
            0x2C, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x00,
            0x02, 0x02, 0x4C, 0x01, 0x00, 0x3B,
        ];

        string shown = await ReadThroughFileSystemAsync("bomb.gif", gif);

        Assert.AreEqual("[The picture is too large to draw]", shown);
    }

    private static async Task<string> ReadThroughFileSystemAsync(string name, byte[] content)
    {
        // The folder does not exist, so a reader that goes to the local disk instead of the file system fails.
        Url url = new("file:///no-such-folder/" + name);
        Mock<IMemoryFile> file = new();
        file.Setup(f => f.Content).Returns(content);
        Mock<IFileSystem> fileSystem = new();
        fileSystem.Setup(f => f.ExistsFileAsync(url, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        fileSystem.Setup(f => f.ReadFileAsync(url)).ReturnsAsync(file.Object);
        TextModel model = new();

        await new FileToTextConverterService(new XpsTextReader(new XpsDocumentReader())).ReadFileAsync(url, fileSystem.Object, model);

        return string.Join("\n", model.Lines);
    }
}
