using iTerminal.Presentation.Model;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net.NetworkInformation;
using iTerminal.Core.Model;

namespace iTerminal.Core.Model.Test;

[TestClass]
public class NetworkInterfaceDetailsTest
{
    private static NetworkInterfaceDetails Sample(string name = "Ethernet0", string description = "Intel Ethernet", OperationalStatus status = OperationalStatus.Up,
        string? ipv4 = "192.168.1.20") =>
        new(name, description, status, NetworkInterfaceType.Ethernet, ipv4 is null ? [] : [ipv4], ["fe80::1"], [], [], null, null, null, null, null);

    [TestMethod]
    public void AnEmptyFilterMatchesEverything()
    {
        Assert.IsTrue(Sample().Matches(string.Empty));
        Assert.IsTrue(Sample().Matches("   "));
    }

    [TestMethod]
    public void TheFilterMatchesNameDescriptionStatusTypeAndAddresses()
    {
        NetworkInterfaceDetails network = Sample();

        Assert.IsTrue(network.Matches("ETHERNET0"), "name, ignoring case");
        Assert.IsTrue(network.Matches("intel"), "description");
        Assert.IsTrue(network.Matches("up"), "status");
        Assert.IsTrue(network.Matches("ethernet"), "type");
        Assert.IsTrue(network.Matches("192.168"), "IPv4 address");
        Assert.IsTrue(network.Matches("fe80"), "IPv6 address");
        Assert.IsFalse(network.Matches("wireless"));
        Assert.IsFalse(network.Matches("10.0.0"));
    }

    [TestMethod]
    public void TheIpv4SortKeyOrdersAddressesByTheirNumbers()
    {
        long nine = Sample(ipv4: "10.0.0.9").Ipv4SortKey();
        long ten = Sample(ipv4: "10.0.0.10").Ipv4SortKey();

        Assert.IsTrue(nine < ten, "10.0.0.9 sorts before 10.0.0.10");
        Assert.AreEqual(-1, Sample(ipv4: null).Ipv4SortKey(), "an interface with no address sorts first");
    }

    [TestMethod]
    [DataRow(1_000_000_000L, "1 Gbit/s")]
    [DataRow(2_500_000_000L, "2.5 Gbit/s")]
    [DataRow(100_000_000L, "100 Mbit/s")]
    public void TheSpeedIsWrittenInMegabitsOrGigabits(long bitsPerSecond, string expected) =>
        Assert.AreEqual(expected, NetworkInterfaceDetails.FormatSpeed(bitsPerSecond));

    [TestMethod]
    public void AnInterfaceWithoutASystemObjectKeepsItsNameAndNothingElse()
    {
        NetworkInterfaceDetails details = NetworkInterfaceDetails.Read("  Pseudo  ", null);

        Assert.AreEqual("Pseudo", details.Name);
        Assert.AreEqual(OperationalStatus.Unknown, details.Status);
        Assert.IsNull(details.Ipv4Address);
        Assert.IsNull(details.MacAddress);
    }

    [TestMethod]
    public void TheLoopbackInterfaceIsReadWhenTheMachineHasOne()
    {
        NetworkInterface? loopback = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(nic => nic.NetworkInterfaceType == NetworkInterfaceType.Loopback);
        if (loopback is null)
        {
            Assert.Inconclusive("This machine has no loopback interface.");
        }

        NetworkInterfaceDetails details = NetworkInterfaceDetails.Read(loopback.Name, loopback);

        Assert.AreEqual(loopback.Description, details.Description);
        Assert.AreEqual(NetworkInterfaceType.Loopback, details.Type);
        Assert.IsTrue(details.Ipv4Addresses.Any(address => address.StartsWith("127.", StringComparison.Ordinal)), "the loopback has a 127.x address");
    }
}
