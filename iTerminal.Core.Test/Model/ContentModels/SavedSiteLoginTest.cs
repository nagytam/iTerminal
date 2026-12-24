using iTerminal.Application.Services;
using iTerminal.Application.Services.Cloud;
using iTerminal.Domain.Model.Passwords;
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

    private sealed class SmbDrive(ISettingsService settings, ISmbFileSystemService smb, INetworkProfileService profiles, IPasswordManager passwords)
        : ContentModelSmbDrive("TestPanel", settings, smb, profiles, passwords, new FolderHistoryService(settings),
            Mock.Of<IFrequentExecutionGuardService>(), Mock.Of<IMemoryCacheService>(), Mock.Of<Serilog.ILogger>())
    {
        public void Open(string url) => Connect(new Url(url));
    }

    private sealed class WebDavDrive(ISettingsService settings, IWebDavFileSystemService webDav, INetworkProfileService profiles, IPasswordManager passwords)
        : ContentModelWebDavDrive("TestPanel", settings, webDav, new FolderHistoryService(settings), Mock.Of<IFrequentExecutionGuardService>(),
            Mock.Of<IMemoryCacheService>(), Mock.Of<Serilog.ILogger>(), profiles, passwords)
    {
        public void Open(string url) => Connect(new Url(url));
    }

    private sealed class S3Drive(IS3FileSystemService s3, IPasswordManager passwords)
        : ContentModelS3Drive("TestPanel", null, s3, null, Mock.Of<IFrequentExecutionGuardService>(), null, passwords)
    {
        public Task Open(string url) => ListAsync(new Url(url), CancellationToken.None);
    }

    /// <summary>A password manager that is locked, as after a restart, until Unlock is called.</summary>
    private static Mock<IPasswordManager> LockedVault()
    {
        var unlocked = false;
        var passwords = new Mock<IPasswordManager>();
        passwords.SetupGet(p => p.IsUnlocked).Returns(() => unlocked);
        passwords.Setup(p => p.Unlock()).Returns(() => unlocked = true);
        passwords.Setup(p => p.GetSecret("site")).Returns(() => unlocked ? "pw" : null);
        passwords.Setup(p => p.List()).Returns(() => unlocked
            ? [new PasswordEntry { Id = "site", Title = "S3 backups", Username = "AKIAEXAMPLE", Password = "pw" }]
            : []);
        return passwords;
    }

    private static INetworkProfileService Profiles(NetworkProtocol protocol, string host, string? share = null)
    {
        var profiles = new Mock<INetworkProfileService>();
        profiles.Setup(p => p.GetAll()).Returns(
        [
            new NetworkConnectionProfile { Id = "site", Protocol = protocol, Host = host, ShareName = share, Username = "alice", HasSavedCredential = true },
        ]);
        return profiles.Object;
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AnSmbSiteOpensTheLockedPasswordManager()
    {
        var smb = new Mock<ISmbFileSystemService>();

        new SmbDrive(Mock.Of<ISettingsService>(), smb.Object, Profiles(NetworkProtocol.Smb, "nas", "media"), LockedVault().Object)
            .Open("smb://alice@nas/media/");

        smb.Verify(s => s.Connect("nas", "media", "alice", "pw"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AWebDavSiteOpensTheLockedPasswordManager()
    {
        var webDav = new Mock<IWebDavFileSystemService>();

        new WebDavDrive(Mock.Of<ISettingsService>(), webDav.Object, Profiles(NetworkProtocol.WebDav, "dav.example.org"), LockedVault().Object)
            .Open("dav://alice@dav.example.org/");

        webDav.Verify(s => s.Connect("dav.example.org", false, "alice", "pw"), Times.Once);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnS3SiteOpensTheLockedPasswordManager()
    {
        var s3 = new Mock<IS3FileSystemService>();
        s3.Setup(s => s.ListAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await new S3Drive(s3.Object, LockedVault().Object).Open("s3://AKIAEXAMPLE@bucket/");

        s3.Verify(s => s.Connect("AKIAEXAMPLE", "pw", It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Once);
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
