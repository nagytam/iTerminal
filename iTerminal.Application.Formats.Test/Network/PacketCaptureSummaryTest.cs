using iTerminal.Application.Formats.Network;

namespace iTerminal.Application.Formats.Test.Network;

/// <summary>
/// The pcap and pcapng summaries, checked on the examples in Test/FileTypes. The timestamps are not asserted here, since
/// the timestamp resolution of the pcap example is still under review.
/// </summary>
[TestClass]
public class PacketCaptureSummaryTest
{
    private static byte[] Sample(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "FileTypes", name));

    [TestMethod]
    public void PcapExample_CountsPacketsAndProtocols()
    {
        var lines = PacketCaptureSummary.Summarize(Sample("example.pcap"));

        CollectionAssert.Contains(lines.ToList(), "Link type: Ethernet (1)");
        CollectionAssert.Contains(lines.ToList(), "Packets: 13");
        CollectionAssert.Contains(lines.ToList(), "Duration: 1.5 s");
        CollectionAssert.Contains(lines.ToList(), "Protocols: IPv4 TCP 6, ARP 2, IPv4 DNS 2, IPv4 ICMP 2, IPv6 UDP 1");
    }

    [TestMethod]
    public void PcapngExample_ReadsTheInterfaceAndDnsNames()
    {
        var lines = PacketCaptureSummary.Summarize(Sample("example.pcapng"));

        CollectionAssert.Contains(lines.ToList(), "Interface 0: Ethernet (1), name eth0");
        CollectionAssert.Contains(lines.ToList(), "Packets: 13");
        Assert.IsTrue(lines.Any(line => line.Contains("DNS query example.org A", StringComparison.Ordinal)));
        Assert.IsTrue(lines.Any(line => line.Contains("DNS response example.org A", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void PcapngExample_TopSourceIsTheClient()
    {
        var lines = PacketCaptureSummary.Summarize(Sample("example.pcapng"));

        int index = lines.ToList().IndexOf("Top sources:");
        Assert.IsTrue(index >= 0);
        StringAssert.StartsWith(lines[index + 1].Trim(), "192.0.2.10");
    }
}
