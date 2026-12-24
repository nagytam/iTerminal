using System.Globalization;
using iConsole.Data;
using iConsole.Interfaces;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Presentation.Xaml.Test;

/// <summary>The F4 editor's load and save keep a file's encoding: an unedited save gives back the same bytes.</summary>
[TestClass]
public class EditorModelTest
{
    private CultureInfo _culture = CultureInfo.InvariantCulture;

    /// <summary>A file that is not UTF-8 is read in the culture's ANSI code page, so the tests choose it: windows-1252.</summary>
    [TestInitialize]
    public void Setup()
    {
        _culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
    }

    [TestCleanup]
    public void Cleanup() => CultureInfo.CurrentCulture = _culture;

    [TestMethod]
    [DataRow(new byte[] { 0x72, 0xE9, 0x73, 0x75, 0x6D, 0xE9 }, DisplayName = "single byte code page")]
    [DataRow(new byte[] { 0xFF, 0xFE, 0x61, 0x00, 0xE9, 0x00, 0x0D, 0x00, 0x0A, 0x00 }, DisplayName = "UTF-16 LE")]
    [DataRow(new byte[] { 0xFE, 0xFF, 0x00, 0x61, 0x00, 0xE9 }, DisplayName = "UTF-16 BE")]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0x0A, 0x62 }, DisplayName = "UTF-8 with BOM")]
    [DataRow(new byte[] { 0x61, 0x0D, 0x0A, 0x62, 0x0A, 0x63 }, DisplayName = "mixed line endings")]
    public async Task SaveAsync_Unedited_WritesTheSameBytes(byte[] original)
    {
        var (model, written) = Open(original);

        var lines = await model.LoadAsync();

        Assert.IsTrue(await model.SaveAsync(lines));
        CollectionAssert.AreEqual(original, written());
    }

    [TestMethod]
    public async Task SaveAsync_Edited_KeepsTheEncoding()
    {
        var (model, written) = Open([0x72, 0xE9, 0x0D, 0x0A, 0x62]);
        await model.LoadAsync();

        Assert.IsTrue(await model.SaveAsync(["r\u00E9", "c\u00E9"]));

        CollectionAssert.AreEqual(new byte[] { 0x72, 0xE9, 0x0D, 0x0A, 0x63, 0xE9 }, written());
    }

    [TestMethod]
    [DataRow("\u0101", DisplayName = "a character with a best-fit look-alike")]
    [DataRow("\U0001F600", DisplayName = "a character with none")]
    public async Task SaveAsync_ACharacterTheEncodingCannotHold_IsRefused(string added)
    {
        var (model, written) = Open([0x72, 0xE9]);
        await model.LoadAsync();

        Assert.IsFalse(await model.SaveAsync(["r\u00E9" + added]));

        Assert.IsNull(written());
        StringAssert.Contains(model.Status, "cannot hold");
    }

    [TestMethod]
    public async Task SaveAsync_AFileThatDoesNotReadBack_IsRefusedOnceEdited()
    {
        // A UTF-16 file with half a character at its end.
        var (model, written) = Open([0xFF, 0xFE, 0x61, 0x00, 0x62]);
        var lines = await model.LoadAsync();

        Assert.IsFalse(await model.SaveAsync([lines[0] + "x"]));

        Assert.IsNull(written());
    }

    [TestMethod]
    public async Task SaveAsync_AFileThatCannotBeRead_IsNeverWritten()
    {
        var (model, written) = Open((byte[]?)null);
        await model.LoadAsync();

        Assert.IsFalse(await model.SaveAsync(["new"]));
        Assert.IsNull(await model.ReadBytesAsync());
        Assert.IsFalse(await model.SaveBytesAsync([]));

        Assert.IsNull(written());
    }

    [TestMethod]
    public async Task SaveAsync_BackToTheFirstTextAfterASave_WritesTheFirstText()
    {
        var (model, written) = Open([0x61]);
        var first = await model.LoadAsync();

        await model.SaveAsync(["b"]);
        await model.SaveAsync(first);

        CollectionAssert.AreEqual(new byte[] { 0x61 }, written());
    }

    [TestMethod]
    public async Task SaveAsync_AfterAFailedLoad_IsRefusedEvenWhenTheBytesCanBeReadLater()
    {
        byte[]? content = null;
        var (model, written) = Open(() => content);
        await model.LoadAsync();
        content = [0x61];

        Assert.IsNotNull(await model.ReadBytesAsync());
        Assert.IsFalse(await model.SaveAsync(["typed"]));

        Assert.IsNull(written());
    }

    [TestMethod]
    public async Task SaveAsync_AfterSavingTheSameBytesFromTheHexView_KeepsMixedLineEndings()
    {
        byte[] original = [0x61, 0x0D, 0x0A, 0x62, 0x0A, 0x63];
        var (model, written) = Open(original);
        var lines = await model.LoadAsync();

        await model.SaveBytesAsync(original);
        await model.SaveAsync(lines);

        CollectionAssert.AreEqual(original, written());
    }

    private static (EditorModel Model, Func<byte[]?> Written) Open(byte[]? content) => Open(() => content);

    private static (EditorModel Model, Func<byte[]?> Written) Open(Func<byte[]?> content)
    {
        byte[]? written = null;
        var files = new Mock<IFileSystemService>();
        var file = new Mock<IMemoryFile>();
        file.SetupGet(f => f.Content).Returns(() => content());
        files.Setup(f => f.ReadFileAsync(It.IsAny<Url>())).ReturnsAsync(() => content() is null ? null : file.Object);
        files.Setup(f => f.WriteFileAsync(It.IsAny<Url>(), It.IsAny<MemoryStream>()))
            .Returns((Url _, MemoryStream stream) =>
            {
                var copy = new MemoryStream();
                stream.CopyTo(copy);
                written = copy.ToArray();
                return Task.CompletedTask;
            });
        return (new EditorModel(files.Object, "file.txt"), () => written);
    }
}
