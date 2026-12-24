using iTerminal.Application.Services;
using iTerminal.Core.Services;
using iTerminal.Domain.Model.Network;
using iTerminal.Presentation.Model.ContentModels;
using iConsole.Data;
using iConsole.Services;
using Moq;

namespace iTerminal.Core.Model.ContentModels.Test;

/// <summary>The FTP drive logs in with what the saved connection chose, opening the locked password manager for it.</summary>
[TestClass]
public class SavedSiteLoginTest
{
    private sealed class Drive(ISettingsService settings, IFtpFileSystemService ftp, INetworkProfileService profiles, IPasswordManager passwords)
        : ContentModelFtpDrive("TestPanel", settings, ftp, new FolderHistoryService(settings), Mock.Of<IFrequentExecutionGuardService>(),
            Mock.Of<IMemoryCacheService>(), Mock.Of<Serilog.ILogger>(), profiles, passwords)
    {
        public void Open(string url) => Connect(new Url(url));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheSavedChoicesAndPasswordReachTheFtpService()
    {
        var profiles = new Mock<INetworkProfileService>();
        profiles.Setup(p => p.GetAll()).Returns(
        [
            new NetworkConnectionProfile
            {
                Id = "site", Protocol = NetworkProtocol.Ftp, Host = "ftp.example.org", Username = "alice", HasSavedCredential = true,
                FtpTls = FtpTlsMode.Explicit, FtpData = FtpDataMode.Active,
            },
        ]);
        var unlocked = false;
        var passwords = new Mock<IPasswordManager>();
        passwords.SetupGet(p => p.IsUnlocked).Returns(() => unlocked);
        passwords.Setup(p => p.Unlock()).Returns(() => unlocked = true);
        passwords.Setup(p => p.GetSecret("site")).Returns(() => unlocked ? "pw" : null);
        var ftp = new Mock<IFtpFileSystemService>();

        new Drive(Mock.Of<ISettingsService>(), ftp.Object, profiles.Object, passwords.Object).Open("ftp://alice@ftp.example.org/");

        ftp.Verify(f => f.Connect("ftp.example.org", "alice", "pw",
            new FtpConnectionOptions(FtpTlsMode.Explicit, FtpDataMode.Active)), Times.Once);
    }
}
