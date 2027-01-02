using System.Net;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Mdns;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Passwords;
using iTerminal.Presentation.Xaml.Models;
using Moq;

namespace iTerminal.Presentation.Xaml.Test.Models;

[TestClass]
public class NetworkBrowserBonjourTest
{
    /// <summary>A discovery with no subnet hosts and the given Bonjour announcements.</summary>
    private sealed class AnnouncingDiscovery(params BonjourService[] services) : INetworkDiscoveryService
    {
        public async IAsyncEnumerable<DiscoveredHost> ScanAsync(CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            yield break;
        }

        public Task<SmbListing?> ListSharesWithLoginAsync(string host, string username, string password, CancellationToken cancellationToken = default) =>
            Task.FromResult<SmbListing?>(null);

        public Task<IReadOnlyList<BonjourService>> BrowseBonjourAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<BonjourService>>(services);
    }

    private static NetworkBrowserModel CreateModel(INetworkDiscoveryService discovery)
    {
        var profiles = new Mock<INetworkProfileService>();
        profiles.Setup(m => m.GetAll()).Returns([]);
        // No saved logins: the password manager lists nothing, as an empty vault does.
        var passwords = new Mock<IPasswordManager>();
        passwords.Setup(m => m.List()).Returns(new List<PasswordEntry>());
        return new NetworkBrowserModel(discovery, profiles.Object, passwords.Object);
    }

    /// <summary>Scans and ticks until the rows hold one of the wanted kind, or the wait runs out.</summary>
    private static void ScanUntil(NetworkBrowserModel model, HostKind kind)
    {
        model.Scan();
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!model.Rows.Any(row => row.Kind == kind) && DateTime.UtcNow < deadline)
        {
            model.Tick();
            Thread.Sleep(20);
        }
        model.Tick();
    }

    [TestMethod]
    public void AnNfsAnnouncementIsListedAndChoosingItOpensItsExports()
    {
        var nfs = new BonjourService("_nfs._tcp.local", "Vault", "vault.local", IPAddress.Parse("192.168.1.20"), 2049);
        var model = CreateModel(new AnnouncingDiscovery(nfs));

        ScanUntil(model, HostKind.Nfs);

        var row = model.Rows.Single(candidate => candidate.Kind == HostKind.Nfs);
        StringAssert.Contains(row.Label, "Vault");
        Assert.AreEqual("192.168.1.20", row.Host);
        model.Current = row;
        Assert.AreEqual("nfs://192.168.1.20/", model.Choose()!.FullUrl);
    }

    [TestMethod]
    public void AnSshAnnouncementIsListedUnderItsHostAndNotTwice()
    {
        var ssh = new BonjourService("_sftp-ssh._tcp.local", "Server", "server.local", IPAddress.Parse("192.168.1.30"), 22);
        var model = CreateModel(new AnnouncingDiscovery(ssh, ssh));

        ScanUntil(model, HostKind.Ssh);

        Assert.AreEqual(1, model.Rows.Count(candidate => candidate.Kind == HostKind.Ssh && candidate.Host == "192.168.1.30"));
    }

    [TestMethod]
    public void AnAnnouncementWithoutAnAddressIsListedByItsHostName()
    {
        var nfs = new BonjourService("_nfs._tcp.local", "Vault", "vault.local", null, 2049);
        var model = CreateModel(new AnnouncingDiscovery(nfs));

        ScanUntil(model, HostKind.Nfs);

        Assert.AreEqual("vault.local", model.Rows.Single(candidate => candidate.Kind == HostKind.Nfs).Host);
    }
}
