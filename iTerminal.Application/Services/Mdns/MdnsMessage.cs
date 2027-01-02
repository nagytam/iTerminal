using System.Net;
using System.Text;

namespace iTerminal.Application.Services.Mdns;

/// <summary>One service a host announces over Bonjour: its type, its instance name, the host it runs on, and where and on what port.</summary>
/// <param name="ServiceType">The type as announced, such as <c>_smb._tcp.local</c>.</param>
/// <param name="Instance">The name the service gives itself, such as the computer's name.</param>
/// <param name="HostName">The host name the service is reached by, such as <c>nas.local</c>.</param>
/// <param name="Address">The IPv4 address of the host, when the answers gave one.</param>
/// <param name="Port">The port the service listens on.</param>
public sealed record BonjourService(string ServiceType, string Instance, string HostName, IPAddress? Address, int Port);

/// <summary>What the answers of one or more mDNS packets say, gathered from their answer, authority and additional sections.</summary>
public sealed class MdnsAnswers
{
    /// <summary>Each PTR record: the service type it is on, and the instance name it names.</summary>
    public List<(string Owner, string Target)> Pointers { get; } = [];

    /// <summary>Each SRV record by instance name: the host it runs on and the port.</summary>
    public Dictionary<string, (string Target, int Port)> Services { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Each A record by host name.</summary>
    public Dictionary<string, IPAddress> Addresses { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// The DNS wire format that multicast DNS speaks (RFC 6762): a query for the service types a browser wants, and the reading of the
/// answers that come back. Pure: it touches no socket, so the parts that read untrusted packets can be tested on their own.
/// </summary>
public static class MdnsMessage
{
    public const int Port = 5353;

    public static readonly IPAddress Group = IPAddress.Parse("224.0.0.251");

    /// <summary>The services the file manager looks for: SSH (both names a server uses), SMB and NFS.</summary>
    public static IReadOnlyList<string> ServiceTypes { get; } = ["_sftp-ssh._tcp.local", "_ssh._tcp.local", "_smb._tcp.local", "_nfs._tcp.local"];

    private const ushort TypeA = 1;
    private const ushort TypePtr = 12;
    private const ushort TypeSrv = 33;
    private const ushort ClassIn = 1;

    /// <summary>The top bit of a question's class asks for a unicast answer, which reaches a browser that does not listen on the port.</summary>
    private const ushort UnicastResponseBit = 0x8000;

    /// <summary>A name may point back to earlier ones; a chain that does not end is refused after this many jumps.</summary>
    private const int MaxPointerJumps = 16;

    /// <summary>A query for PTR records of <paramref name="serviceTypes"/>: one question each, asking for unicast answers.</summary>
    public static byte[] BuildQuery(IEnumerable<string> serviceTypes)
    {
        var names = serviceTypes.ToList();
        var buffer = new List<byte>();
        // Identifier 0, flags 0 (a query), then one question each.
        AddUInt16(buffer, 0);
        AddUInt16(buffer, 0);
        AddUInt16(buffer, (ushort)names.Count);
        AddUInt16(buffer, 0);
        AddUInt16(buffer, 0);
        AddUInt16(buffer, 0);
        foreach (var name in names)
        {
            AddName(buffer, name);
            AddUInt16(buffer, TypePtr);
            AddUInt16(buffer, (ushort)(ClassIn | UnicastResponseBit));
        }
        return [.. buffer];
    }

    /// <summary>
    /// Reads one packet's answers into <paramref name="answers"/>, which may already hold those of earlier packets. Throws
    /// <see cref="FormatException"/> for a packet that is cut short or points at itself; the packets before it still count.
    /// </summary>
    public static void Parse(byte[] packet, MdnsAnswers answers)
    {
        if (packet.Length < 12)
        {
            throw new FormatException("The packet is shorter than its header.");
        }
        var questions = ReadUInt16(packet, 4);
        var records = ReadUInt16(packet, 6) + ReadUInt16(packet, 8) + ReadUInt16(packet, 10);
        var position = 12;
        for (var question = 0; question < questions; question++)
        {
            ReadName(packet, position, out position);
            position += 4;
            Require(packet, position, 0);
        }
        for (var record = 0; record < records; record++)
        {
            var owner = ReadName(packet, position, out position);
            Require(packet, position, 10);
            var type = ReadUInt16(packet, position);
            var length = ReadUInt16(packet, position + 8);
            var data = position + 10;
            Require(packet, data, length);
            switch (type)
            {
                case TypeA when length == 4:
                    answers.Addresses[owner] = new IPAddress(packet.AsSpan(data, 4));
                    break;
                case TypePtr:
                    answers.Pointers.Add((owner, ReadName(packet, data, out _)));
                    break;
                case TypeSrv when length >= 7:
                    var port = ReadUInt16(packet, data + 4);
                    answers.Services[owner] = (ReadName(packet, data + 6, out _), port);
                    break;
            }
            position = data + length;
        }
    }

    /// <summary>
    /// The services the answers describe: each PTR whose SRV record is known, with the address of its host when an A record gave one.
    /// Duplicates (the same answer from two packets) are listed once.
    /// </summary>
    public static IReadOnlyList<BonjourService> Resolve(MdnsAnswers answers)
    {
        var found = new List<BonjourService>();
        foreach (var (owner, target) in answers.Pointers)
        {
            if (!answers.Services.TryGetValue(target, out var service))
            {
                continue;
            }
            var instance = target.EndsWith("." + owner, StringComparison.OrdinalIgnoreCase) ? target[..^(owner.Length + 1)] : target;
            var address = answers.Addresses.TryGetValue(service.Target, out var found4) ? found4 : null;
            var entry = new BonjourService(owner, instance, service.Target, address, service.Port);
            if (!found.Contains(entry))
            {
                found.Add(entry);
            }
        }
        return found;
    }

    /// <summary>Reads a name at <paramref name="start"/>, following compression pointers; <paramref name="next"/> is the position after it in place.</summary>
    internal static string ReadName(byte[] packet, int start, out int next)
    {
        var labels = new List<string>();
        var position = start;
        var jumps = 0;
        next = -1;
        while (true)
        {
            Require(packet, position, 1);
            var length = packet[position];
            if ((length & 0xC0) == 0xC0)
            {
                Require(packet, position, 2);
                next = next < 0 ? position + 2 : next;
                if (++jumps > MaxPointerJumps)
                {
                    throw new FormatException("The names point at each other.");
                }
                position = ((length & 0x3F) << 8) | packet[position + 1];
                continue;
            }
            if (length == 0)
            {
                next = next < 0 ? position + 1 : next;
                break;
            }
            if ((length & 0xC0) != 0)
            {
                throw new FormatException("A name label has a reserved length.");
            }
            Require(packet, position + 1, length);
            labels.Add(Encoding.UTF8.GetString(packet, position + 1, length));
            position += 1 + length;
        }
        return string.Join('.', labels);
    }

    private static void AddName(List<byte> buffer, string name)
    {
        foreach (var label in name.TrimEnd('.').Split('.'))
        {
            var bytes = Encoding.UTF8.GetBytes(label);
            buffer.Add((byte)bytes.Length);
            buffer.AddRange(bytes);
        }
        buffer.Add(0);
    }

    private static void AddUInt16(List<byte> buffer, ushort value)
    {
        buffer.Add((byte)(value >> 8));
        buffer.Add((byte)value);
    }

    private static ushort ReadUInt16(byte[] packet, int position)
    {
        Require(packet, position, 2);
        return (ushort)((packet[position] << 8) | packet[position + 1]);
    }

    private static void Require(byte[] packet, int position, int count)
    {
        if (position < 0 || count < 0 || position + count > packet.Length)
        {
            throw new FormatException("The packet ends before its data does.");
        }
    }
}
