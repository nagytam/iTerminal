using System.Net;
using System.Text;
using iTerminal.Application.Services.Mdns;

namespace iTerminal.Core.Test.Services.Mdns;

[TestClass]
public class MdnsMessageTest
{
    private const ushort TypeA = 1;
    private const ushort TypePtr = 12;
    private const ushort TypeSrv = 33;

    private static void Name(List<byte> buffer, string name)
    {
        foreach (var label in name.Split('.'))
        {
            var bytes = Encoding.ASCII.GetBytes(label);
            buffer.Add((byte)bytes.Length);
            buffer.AddRange(bytes);
        }
        buffer.Add(0);
    }

    private static void U16(List<byte> buffer, int value)
    {
        buffer.Add((byte)(value >> 8));
        buffer.Add((byte)value);
    }

    private static void Record(List<byte> buffer, string owner, ushort type, byte[] data)
    {
        Name(buffer, owner);
        U16(buffer, type);
        U16(buffer, 1);
        buffer.AddRange([0, 0, 0, 120]);
        U16(buffer, data.Length);
        buffer.AddRange(data);
    }

    private static byte[] NameBytes(string name)
    {
        var buffer = new List<byte>();
        Name(buffer, name);
        return [.. buffer];
    }

    private static byte[] SrvData(int port, string target)
    {
        var buffer = new List<byte>();
        U16(buffer, 0);
        U16(buffer, 0);
        U16(buffer, port);
        Name(buffer, target);
        return [.. buffer];
    }

    /// <summary>A response announcing "Vault" as an NFS server at 192.168.1.20, with one answer per record.</summary>
    private static byte[] NfsAnnouncement()
    {
        var buffer = new List<byte>();
        U16(buffer, 0);
        U16(buffer, 0x8400);
        U16(buffer, 0);
        U16(buffer, 3);
        U16(buffer, 0);
        U16(buffer, 0);
        Record(buffer, "_nfs._tcp.local", TypePtr, NameBytes("Vault._nfs._tcp.local"));
        Record(buffer, "Vault._nfs._tcp.local", TypeSrv, SrvData(2049, "vault.local"));
        Record(buffer, "vault.local", TypeA, [192, 168, 1, 20]);
        return [.. buffer];
    }

    [TestMethod]
    public void AnAnnouncementResolvesToTheServiceItNames()
    {
        var answers = new MdnsAnswers();

        MdnsMessage.Parse(NfsAnnouncement(), answers);
        var services = MdnsMessage.Resolve(answers);

        var service = services.Single();
        Assert.AreEqual("_nfs._tcp.local", service.ServiceType);
        Assert.AreEqual("Vault", service.Instance);
        Assert.AreEqual("vault.local", service.HostName);
        Assert.AreEqual(IPAddress.Parse("192.168.1.20"), service.Address);
        Assert.AreEqual(2049, service.Port);
    }

    [TestMethod]
    public void ANameThatPointsBackToAnEarlierNameIsFollowed()
    {
        // The PTR's data is "Vault" and then a pointer to "_nfs._tcp.local", which starts right after the header.
        var buffer = new List<byte>();
        U16(buffer, 0);
        U16(buffer, 0x8400);
        U16(buffer, 0);
        U16(buffer, 1);
        U16(buffer, 0);
        U16(buffer, 0);
        Name(buffer, "_nfs._tcp.local");
        U16(buffer, TypePtr);
        U16(buffer, 1);
        buffer.AddRange([0, 0, 0, 120]);
        var data = new List<byte> { 5 };
        data.AddRange(Encoding.ASCII.GetBytes("Vault"));
        data.AddRange([0xC0, 0x0C]);
        U16(buffer, data.Count);
        buffer.AddRange(data);
        var answers = new MdnsAnswers();

        MdnsMessage.Parse([.. buffer], answers);

        Assert.AreEqual("Vault._nfs._tcp.local", answers.Pointers.Single().Target);
    }

    [TestMethod]
    public void AnswersFromTwoPacketsAreMergedIntoOneService()
    {
        var full = NfsAnnouncement();
        var answers = new MdnsAnswers();

        // The PTR in one packet, the SRV and A in another: neither alone names a service.
        var ptrOnly = new List<byte>();
        U16(ptrOnly, 0);
        U16(ptrOnly, 0x8400);
        U16(ptrOnly, 0);
        U16(ptrOnly, 1);
        U16(ptrOnly, 0);
        U16(ptrOnly, 0);
        Record(ptrOnly, "_nfs._tcp.local", TypePtr, NameBytes("Vault._nfs._tcp.local"));
        MdnsMessage.Parse([.. ptrOnly], answers);
        Assert.AreEqual(0, MdnsMessage.Resolve(answers).Count);

        MdnsMessage.Parse(full, answers);

        Assert.AreEqual(1, MdnsMessage.Resolve(answers).Count);
    }

    [TestMethod]
    public void AServiceAnnouncedTwiceIsListedOnce()
    {
        var answers = new MdnsAnswers();

        MdnsMessage.Parse(NfsAnnouncement(), answers);
        MdnsMessage.Parse(NfsAnnouncement(), answers);

        Assert.AreEqual(1, MdnsMessage.Resolve(answers).Count);
    }

    [TestMethod]
    public void APacketCutShortIsRefusedNotMisread()
    {
        var cut = NfsAnnouncement()[..^5];

        Assert.ThrowsExactly<FormatException>(() => MdnsMessage.Parse(cut, new MdnsAnswers()));
    }

    [TestMethod]
    public void ANameThatPointsAtItselfIsRefused()
    {
        var buffer = new List<byte>();
        U16(buffer, 0);
        U16(buffer, 0x8400);
        U16(buffer, 0);
        U16(buffer, 1);
        U16(buffer, 0);
        U16(buffer, 0);
        // A name that is a pointer to its own first byte, which the reader would follow for ever.
        buffer.AddRange([0xC0, 0x0C, 0x00, 0x0C, 0x00, 0x01, 0x00, 0x00, 0x00, 0x78, 0x00, 0x00]);

        Assert.ThrowsExactly<FormatException>(() => MdnsMessage.Parse([.. buffer], new MdnsAnswers()));
    }

    [TestMethod]
    public void AQueryAsksForEachServiceTypeWithAUnicastAnswer()
    {
        var query = MdnsMessage.BuildQuery(["_nfs._tcp.local", "_smb._tcp.local"]);

        // Header: two questions, no answers.
        Assert.AreEqual(2, (query[4] << 8) | query[5]);
        Assert.AreEqual(0, (query[6] << 8) | query[7]);
        // Each question ends with its type (PTR) and its class, which has the unicast bit set.
        var firstEnd = 12 + 1 + "_nfs".Length + 1 + "_tcp".Length + 1 + "local".Length + 1;
        Assert.AreEqual(TypePtr, (query[firstEnd] << 8) | query[firstEnd + 1]);
        Assert.AreEqual(0x8001, (query[firstEnd + 2] << 8) | query[firstEnd + 3]);
    }

    [TestMethod]
    public void TheBrowserAsksForTheServicesTheFileManagerReaches()
    {
        CollectionAssert.Contains(MdnsMessage.ServiceTypes.ToList(), "_smb._tcp.local");
        CollectionAssert.Contains(MdnsMessage.ServiceTypes.ToList(), "_nfs._tcp.local");
        CollectionAssert.Contains(MdnsMessage.ServiceTypes.ToList(), "_sftp-ssh._tcp.local");
    }
}
