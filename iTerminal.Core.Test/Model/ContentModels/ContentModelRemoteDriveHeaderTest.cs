using iTerminal.Application.Services;
using iTerminal.Presentation.Model.ContentModels;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Core.Model.Network;
using iTerminal.Core.Services;
using Moq;

namespace iTerminal.Core.Model.ContentModels.Test;

[TestClass]
public class ContentModelRemoteDriveHeaderTest
{
    private static ContentModelSshDrive CreateModel(Mock<ISshFileSystemService> sshFileSystemService)
    {
        var settingsService = new Mock<ISettingsService>(MockBehavior.Loose);
        return new ContentModelSshDrive(
            name: "TestPanel",
            settingsService: settingsService.Object,
            sshFileSystemService: sshFileSystemService.Object,
            folderHistoryService: new FolderHistoryService(settingsService.Object),
            frequentExecutionGuardService: Mock.Of<IFrequentExecutionGuardService>(),
            memoryCacheService: Mock.Of<IMemoryCacheService>(),
            logger: Mock.Of<Serilog.ILogger>());
    }

    [Timeout(60_000)]
    [TestMethod]
    public void HeaderShowsTheLocationWithThePasswordMasked()
    {
        var model = CreateModel(new Mock<ISshFileSystemService>());
        model.SetUrl(new Url("ssh://alice:s3cret@host:/pub"));

        var header = model.GetHeader(200);

        StringAssert.Contains(header, "alice:***@host");
        StringAssert.Contains(header, "/pub");
        Assert.IsFalse(header.Contains("s3cret", StringComparison.Ordinal), header);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void HeaderKeepsAUrlWithoutAPasswordAsItIs()
    {
        var model = CreateModel(new Mock<ISshFileSystemService>());
        model.SetUrl(new Url("ssh://alice@host:/pub"));

        StringAssert.Contains(model.GetHeader(200), "ssh://alice@host:/pub");
    }
}
