using iTerminal.Application.Services.Links;
using iTerminal.Application.Services.Properties;

namespace iTerminal.Core.Test.Services.Links;

[TestClass]
public class JunctionAndHardLinkCountTest
{
    private string _folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), "itj-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
    }

    [TestCleanup]
    public void RemoveFolder()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [TestMethod]
    public async Task AFileWithOneNameReadsOneNameAndAHardLinkReadsTwo()
    {
        var file = Path.Combine(_folder, "data.txt");
        File.WriteAllText(file, "shared");
        var properties = new FilePropertiesService();
        Assert.AreEqual(1, properties.Read(file).NameCount);

        await new LinkService().CreateAsync(LinkKind.Hard, Path.Combine(_folder, "second.txt"), file);

        Assert.AreEqual(2, properties.Read(file).NameCount);
        Assert.AreEqual(2, properties.Read(Path.Combine(_folder, "second.txt")).NameCount);
    }

    [TestMethod]
    public void AFolderHasOneName()
    {
        Assert.AreEqual(1, new FilePropertiesService().Read(_folder).NameCount);
    }

    [TestMethod]
    public async Task AJunctionIsRefusedWhereItIsNotWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Inconclusive("A junction is made on Windows; this checks the refusal elsewhere.");
        }
        var folder = Path.Combine(_folder, "target");
        Directory.CreateDirectory(folder);

        IOException? exception = null;
        try
        {
            await new LinkService().CreateAsync(LinkKind.Junction, Path.Combine(_folder, "link"), folder);
        }
        catch (IOException thrown)
        {
            exception = thrown;
        }

        Assert.IsNotNull(exception, "a junction was made where it cannot be");
        StringAssert.Contains(exception.Message, "Windows");
    }
}
