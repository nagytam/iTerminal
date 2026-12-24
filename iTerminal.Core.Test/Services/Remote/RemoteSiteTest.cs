using iTerminal.Application.Services;
using iTerminal.Application.Services.Cloud;
using iTerminal.Application.Services.Remote;
using iTerminal.Core.Services;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Passwords;
using iTerminal.Domain.Model.Remote;
using iTerminal.Infrastructure.Services;
using iConsole.Data;
using Moq;

namespace iTerminal.Core.Test.Services.Remote;

/// <summary>SMB and S3 entries, the FTP choices, and what happens to a login when an entry changes.</summary>
[TestClass]
public class RemoteSiteTest
{
    private readonly Dictionary<string, PasswordEntry> _vault = [];
    private readonly Mock<IPasswordManager> _passwords = new();
    private readonly SettingsService _settings = new();
    private readonly NetworkProfileService _profiles;
    private readonly RemoteConnectionService _service;
    private bool _locked;

    public RemoteSiteTest()
    {
        _passwords.SetupGet(p => p.IsUnlocked).Returns(() => !_locked);
        _passwords.Setup(p => p.Unlock()).Returns(() => !_locked);
        _passwords.Setup(p => p.Save(It.IsAny<PasswordEntry>())).Callback<PasswordEntry>(e => _vault[e.Id] = e);
        _passwords.Setup(p => p.Get(It.IsAny<string>())).Returns<string>(id => _vault.GetValueOrDefault(id));
        _passwords.Setup(p => p.List()).Returns(() => _locked ? [] : [.. _vault.Values]);
        _passwords.Setup(p => p.DeleteSecret(It.IsAny<string>())).Callback<string>(id => _vault.Remove(id));
        _profiles = new NetworkProfileService(_settings);
        _service = new RemoteConnectionService(_settings, _profiles, _passwords.Object);
    }

    private static RemoteConnection S3() => new()
    {
        Name = "backups", Protocol = RemoteProtocol.S3, Host = "http://minio.local:9000", Username = "AKIAEXAMPLE", RemotePath = "bucket/logs", Region = "eu-west-1",
    };

    private static RemoteConnection Smb() => new()
    {
        Name = "nas", Protocol = RemoteProtocol.Smb, Host = "nas.local", Username = "alice", RemotePath = "media/films",
    };

    private static RemoteConnection Ftp(FtpTlsMode tls = FtpTlsMode.Auto) => new()
    {
        Name = "files", Protocol = RemoteProtocol.Ftp, Host = "ftp.example.com", Username = "alice", FtpTls = tls,
    };

    [TestMethod]
    public void TheDriveAddressesAreTheOnesTheDrivesRead()
    {
        var smb = new Url(Smb().DriveUrl);
        Assert.AreEqual("nas.local", smb.Host);
        Assert.AreEqual("media", smb.Share);
        Assert.AreEqual("alice", smb.Username);
        Assert.AreEqual(PathType.Folder, smb.PathType);

        var s3 = new Url(S3().DriveUrl);
        Assert.AreEqual("bucket", s3.Host);
        Assert.AreEqual("AKIAEXAMPLE", s3.Username);
        Assert.AreEqual("/logs/", s3.Path);

        var all = S3();
        all.RemotePath = null;
        Assert.AreEqual("s3://AKIAEXAMPLE@/", all.DriveUrl);

        var implicitFtp = Ftp(FtpTlsMode.Implicit);
        Assert.AreEqual(990, implicitFtp.EffectivePort);
        Assert.AreEqual("ftp://alice@ftp.example.com:990/", implicitFtp.DriveUrl);
    }

    [TestMethod]
    public void AnEntryTheAddressCannotCarryIsRefused()
    {
        var noShare = Smb();
        noShare.RemotePath = null;
        Assert.IsNotNull(noShare.Validate());

        var underscore = Smb();
        underscore.Host = "my_nas";
        Assert.IsNotNull(underscore.Validate());

        var amazon = S3();
        amazon.Host = string.Empty;
        Assert.IsNull(amazon.Validate());

        var noKey = S3();
        noKey.Username = string.Empty;
        Assert.IsNotNull(noKey.Validate());

        var pathEndpoint = S3();
        pathEndpoint.Host = "http://minio.local/path";
        Assert.IsNotNull(pathEndpoint.Validate());
    }

    [TestMethod]
    public void AnS3EndpointOrRegionThatWouldGoElsewhereIsRefused()
    {
        var ipv6 = S3();
        ipv6.Host = "::1";
        Assert.IsNotNull(ipv6.Validate());

        var region = S3();
        region.Region = "example.org/";
        Assert.IsNotNull(region.Validate());
    }

    [TestMethod]
    public void ATypeChangeThatCannotKeepItsPasswordRemovesNothing()
    {
        var ssh = new RemoteConnection { Name = "box", Protocol = RemoteProtocol.Ssh, Host = "box.example.com", Username = "alice" };
        _service.Save(ssh);
        var changed = _service.Get(ssh.Id)!;
        changed.Protocol = RemoteProtocol.Ftp;
        _locked = true;

        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(changed, "pw"));

        Assert.AreEqual(1, _profiles.GetAll().Count);
    }

    [TestMethod]
    public void DeletingASiteAfterARestartRemovesItsSecret()
    {
        var entry = S3();
        _service.Save(entry, "secret");
        var unlocked = false;
        _passwords.SetupGet(p => p.IsUnlocked).Returns(() => unlocked);
        _passwords.Setup(p => p.Unlock()).Returns(() => unlocked = true);
        _passwords.Setup(p => p.DeleteSecret(It.IsAny<string>())).Callback<string>(id =>
        {
            if (!unlocked)
            {
                throw new InvalidOperationException("locked");
            }

            _vault.Remove(id);
        });

        _service.Delete(entry.Id);

        Assert.AreEqual(0, _vault.Count);
    }

    [TestMethod]
    public void AnS3EntryIsWhatTheDriveResolves()
    {
        var entry = S3();
        _service.Save(entry, "secret");

        var credentials = S3CredentialResolver.Resolve("AKIAEXAMPLE", _passwords.Object, null, _ => null);

        Assert.AreEqual("secret", credentials.SecretAccessKey);
        Assert.AreEqual("http://minio.local:9000", credentials.Endpoint);
        Assert.AreEqual("eu-west-1", credentials.Region);
        Assert.AreEqual(0, _profiles.GetAll().Count);

        var edited = _service.Get(entry.Id)!;
        edited.Region = "us-east-2";
        _service.Save(edited, null);

        credentials = S3CredentialResolver.Resolve("AKIAEXAMPLE", _passwords.Object, null, _ => null);
        Assert.AreEqual("secret", credentials.SecretAccessKey);
        Assert.AreEqual("us-east-2", credentials.Region);
    }

    [TestMethod]
    public void AnS3EntryNeedsASecretAndOneMeaningPerKeyId()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(S3(), null));
        _service.Save(S3(), "secret");

        var other = S3();
        other.Host = string.Empty;
        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(other, "secret"));
        Assert.AreEqual(1, _service.GetAll().Count);
    }

    [TestMethod]
    public void ChangingTheTypeNeverCarriesTheSecretAlong()
    {
        var entry = S3();
        _service.Save(entry, "secret");

        var changed = _service.Get(entry.Id)!;
        changed.Protocol = RemoteProtocol.Ftp;
        changed.Host = "ftp.example.com";
        changed.RemotePath = null;
        _service.Save(changed, null);

        Assert.AreEqual(0, _vault.Count);
        Assert.IsFalse(_service.Get(entry.Id)!.HasSavedCredential);
    }

    [TestMethod]
    public void ARefusedTypeChangeKeepsTheLogin()
    {
        var entry = Ftp();
        _service.Save(entry, "ftp password");

        var changed = _service.Get(entry.Id)!;
        changed.Protocol = RemoteProtocol.S3;
        changed.Host = string.Empty;
        // The FTP password must not become the S3 secret key: one has to be typed.
        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(changed, null));

        Assert.AreEqual("ftp password", _vault[entry.Id].Password);
        Assert.AreEqual(1, _profiles.GetAll().Count);

        _locked = true;
        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(changed, "secret"));
        Assert.AreEqual(1, _vault.Count);
    }

    [TestMethod]
    public void AnSmbEntryRecordsTheShareTheDriveMatches()
    {
        var entry = Smb();
        _service.Save(entry, "pw");

        var profile = _profiles.Get(entry.Id)!;
        Assert.AreEqual(NetworkProtocol.Smb, profile.Protocol);
        Assert.AreEqual("media", profile.ShareName);
        Assert.AreEqual("nas.local", profile.Host);
        Assert.AreEqual("pw", _vault[entry.Id].Password);
    }

    [TestMethod]
    public void TheFtpChoicesAreKeptAndMayNotContradictEachOther()
    {
        var entry = Ftp(FtpTlsMode.Explicit);
        entry.FtpData = FtpDataMode.Active;
        _service.Save(entry);

        var profile = _profiles.Get(entry.Id)!;
        Assert.AreEqual(FtpTlsMode.Explicit, profile.FtpTls);
        Assert.AreEqual(FtpDataMode.Active, profile.FtpData);
        Assert.ThrowsExactly<InvalidOperationException>(() => _service.Save(Ftp(FtpTlsMode.None)));
    }
}
