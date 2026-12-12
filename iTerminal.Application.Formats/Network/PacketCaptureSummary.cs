using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Text;

namespace iTerminal.Application.Formats.Network;

/// <summary>
/// The summary the F3 viewer shows for a packet capture: the format and link type, the number of packets and their time
/// span, the protocols and the busiest sources, and the first packets, one line each. Classic libpcap files (.pcap,
/// .cap) and pcapng files (.pcapng) are read in either byte order. Only the headers are decoded: the payload is never
/// shown, and no address is resolved or contacted.
/// </summary>
public static class PacketCaptureSummary
{
    /// <summary>The extensions the viewer summarizes.</summary>
    public static readonly IReadOnlySet<string> Extensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "pcap", "cap", "pcapng" };

    private const int MaxListed = 50;
    private const int MaxTalkers = 10;
    private const uint SectionHeaderType = 0x0A0D0D0A;
    private const uint ByteOrderMagic = 0x1A2B3C4D;
    private const int EthernetLinkType = 1;

    private sealed class Capture
    {
        public string Format { get; init; } = string.Empty;
        public string ByteOrder { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public uint SnapLength { get; set; }
        public List<Interface> Interfaces { get; } = [];
        public Dictionary<string, int> OtherBlocks { get; } = new(StringComparer.Ordinal);
        public int Comments { get; set; }
        public List<Packet> Packets { get; } = [];
        public bool Truncated { get; set; }
    }

    private sealed class Interface
    {
        public int LinkType { get; init; }
        public string? Name { get; set; }

        /// <summary>The timestamp units per second: 10^6 for microseconds, the default, and so on.</summary>
        public double TicksPerSecond { get; set; } = 1_000_000;
    }

    private readonly record struct Packet(
        DateTimeOffset? Time, int LinkType, uint OriginalLength, string Source, string Destination, string Protocol, string Info)
    {
        public int CapturedLength { get; init; }
    }

    /// <summary>
    /// The lines to show. Throws <see cref="FormatException"/> when the bytes are neither a libpcap file nor a pcapng
    /// file, so the caller can show them as text.
    /// </summary>
    public static IReadOnlyList<string> Summarize(byte[] content)
    {
        try
        {
            Capture capture = content.Length >= 4 && BinaryPrimitives.ReadUInt32LittleEndian(content) == SectionHeaderType
                ? ReadPcapng(content)
                : ReadPcap(content);
            return Lines(capture);
        }
        catch (ArgumentOutOfRangeException)
        {
            // A header field that runs past the end of a short file is a malformed file, not a program error.
            throw new FormatException("a header field runs past the end of the file");
        }
    }

    private static Capture ReadPcap(byte[] content)
    {
        if (content.Length < 24)
        {
            throw new FormatException("the file is shorter than a libpcap header");
        }

        bool bigEndian;
        bool nanoseconds;
        switch (BinaryPrimitives.ReadUInt32LittleEndian(content))
        {
            case 0xA1B2C3D4:
                (bigEndian, nanoseconds) = (false, false);
                break;
            case 0xD4C3B2A1:
                (bigEndian, nanoseconds) = (true, false);
                break;
            case 0xA1B23C4D:
                (bigEndian, nanoseconds) = (false, true);
                break;
            case 0x4D3CB2A1:
                (bigEndian, nanoseconds) = (true, true);
                break;
            default:
                throw new FormatException("the file does not start with a libpcap magic number");
        }

        var capture = new Capture
        {
            Format = "pcap",
            ByteOrder = bigEndian ? "big-endian" : "little-endian",
            Version = U16(content, 4, bigEndian) + "." + U16(content, 6, bigEndian),
            Detail = nanoseconds ? "nanosecond timestamps" : "microsecond timestamps",
            SnapLength = U32(content, 16, bigEndian),
        };
        var iface = new Interface
        {
            LinkType = (int)U32(content, 20, bigEndian),
            TicksPerSecond = nanoseconds ? 1_000_000_000 : 1_000_000,
        };
        capture.Interfaces.Add(iface);

        int offset = 24;
        while (offset < content.Length)
        {
            if (offset + 16 > content.Length)
            {
                capture.Truncated = true;
                break;
            }

            ulong seconds = U32(content, offset, bigEndian);
            ulong fraction = U32(content, offset + 4, bigEndian);
            uint captured = U32(content, offset + 8, bigEndian);
            uint original = U32(content, offset + 12, bigEndian);
            offset += 16;
            if (captured > content.Length - offset)
            {
                capture.Truncated = true;
                break;
            }

            ulong ticks = seconds * (ulong)iface.TicksPerSecond + fraction;
            capture.Packets.Add(Dissect(content.AsSpan(offset, (int)captured), iface.LinkType, FromTicks(ticks, iface.TicksPerSecond), captured, original));
            offset += (int)captured;
        }

        return capture;
    }

    private static Capture ReadPcapng(byte[] content)
    {
        var capture = new Capture { Format = "pcapng" };
        bool bigEndian = false;
        int offset = 0;
        while (offset < content.Length)
        {
            if (offset + 12 > content.Length)
            {
                capture.Truncated = true;
                break;
            }

            // The section header type is a palindrome, so it reads the same in either byte order.
            uint type = BinaryPrimitives.ReadUInt32LittleEndian(content.AsSpan(offset));
            if (type == SectionHeaderType)
            {
                bigEndian = ReadByteOrder(content, offset);
                capture.ByteOrder = bigEndian ? "big-endian" : "little-endian";
                capture.Version = U16(content, offset + 12, bigEndian) + "." + U16(content, offset + 14, bigEndian);
                ulong sectionLength = U64(content, offset + 16, bigEndian);
                capture.Detail = sectionLength == ulong.MaxValue ? "section length not set" : "section length " + sectionLength.ToString(CultureInfo.InvariantCulture) + " bytes";
            }
            else
            {
                type = U32(content, offset, bigEndian);
            }

            uint total = U32(content, offset + 4, bigEndian);
            if (total < 12 || total % 4 != 0 || total > content.Length - offset)
            {
                capture.Truncated = true;
                break;
            }

            ReadOnlySpan<byte> body = content.AsSpan(offset + 8, (int)total - 12);
            switch (type)
            {
                case SectionHeaderType:
                    break;
                case 1:
                    AddInterface(capture, body, bigEndian);
                    break;
                case 6:
                    EnhancedPacket(capture, body, bigEndian);
                    break;
                case 3:
                    SimplePacket(capture, body, bigEndian);
                    break;
                default:
                    CountBlock(capture, type);
                    break;
            }

            offset += (int)total;
        }

        if (capture.ByteOrder.Length == 0)
        {
            throw new FormatException("a pcapng file starts with a section header block");
        }

        return capture;
    }

    /// <summary>The byte order of a section, from its byte-order magic (the first field of the body).</summary>
    private static bool ReadByteOrder(byte[] content, int sectionOffset)
    {
        if (sectionOffset + 12 > content.Length)
        {
            throw new FormatException("the section header is cut short");
        }

        if (BinaryPrimitives.ReadUInt32LittleEndian(content.AsSpan(sectionOffset + 8)) == ByteOrderMagic)
        {
            return false;
        }

        if (BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(sectionOffset + 8)) == ByteOrderMagic)
        {
            return true;
        }

        throw new FormatException("the pcapng byte-order magic is not recognized");
    }

    private static void AddInterface(Capture capture, ReadOnlySpan<byte> body, bool bigEndian)
    {
        if (body.Length < 8)
        {
            throw new FormatException("an interface block is too short");
        }

        var iface = new Interface { LinkType = U16(body, 0, bigEndian) };
        foreach ((ushort code, byte[] value) in Options(body[8..], bigEndian))
        {
            switch (code)
            {
                case 2:
                    iface.Name = Encoding.UTF8.GetString(value);
                    break;
                case 9 when value.Length == 1:
                    // The high bit picks a power of two; the other seven bits are the exponent.
                    int exponent = value[0] & 0x7F;
                    iface.TicksPerSecond = (value[0] & 0x80) == 0 ? Math.Pow(10, exponent) : Math.Pow(2, exponent);
                    break;
            }
        }

        capture.Interfaces.Add(iface);
    }

    private static void EnhancedPacket(Capture capture, ReadOnlySpan<byte> body, bool bigEndian)
    {
        if (body.Length < 20)
        {
            throw new FormatException("an enhanced packet block is too short");
        }

        int interfaceId = (int)U32(body, 0, bigEndian);
        ulong ticks = ((ulong)U32(body, 4, bigEndian) << 32) | U32(body, 8, bigEndian);
        uint captured = U32(body, 12, bigEndian);
        uint original = U32(body, 16, bigEndian);
        Interface iface = InterfaceAt(capture, interfaceId);
        int available = (int)Math.Min(captured, (uint)(body.Length - 20));
        capture.Packets.Add(Dissect(body.Slice(20, available), iface.LinkType, FromTicks(ticks, iface.TicksPerSecond), captured, original));

        // The packet data is padded to four bytes; the options (a packet comment, say) follow it.
        int optionsStart = 20 + (int)((captured + 3) / 4 * 4);
        if (optionsStart <= body.Length)
        {
            foreach ((ushort code, _) in Options(body[optionsStart..], bigEndian))
            {
                if (code == 1)
                {
                    capture.Comments++;
                }
            }
        }
    }

    private static void SimplePacket(Capture capture, ReadOnlySpan<byte> body, bool bigEndian)
    {
        if (body.Length < 4)
        {
            throw new FormatException("a simple packet block is too short");
        }

        uint original = U32(body, 0, bigEndian);
        Interface iface = InterfaceAt(capture, 0);
        int available = (int)Math.Min(original, (uint)(body.Length - 4));
        capture.Packets.Add(Dissect(body.Slice(4, available), iface.LinkType, null, (uint)available, original));
    }

    private static void CountBlock(Capture capture, uint type)
    {
        string kind = type switch
        {
            2 => "obsolete packet",
            4 => "name resolution",
            5 => "interface statistics",
            10 => "decryption secrets",
            _ => "block type " + type.ToString(CultureInfo.InvariantCulture),
        };
        capture.OtherBlocks[kind] = capture.OtherBlocks.GetValueOrDefault(kind) + 1;
    }

    private static Interface InterfaceAt(Capture capture, int id)
    {
        // A packet on an interface that no block described gets the default: Ethernet with microsecond timestamps.
        return id >= 0 && id < capture.Interfaces.Count ? capture.Interfaces[id] : new Interface { LinkType = EthernetLinkType };
    }

    /// <summary>
    /// The options that follow a block's fixed fields: a 16-bit code, a 16-bit length and the value padded to four bytes.
    /// They are copied out, so the result holds no span.
    /// </summary>
    private static List<(ushort Code, byte[] Value)> Options(ReadOnlySpan<byte> data, bool bigEndian)
    {
        var options = new List<(ushort, byte[])>();
        int offset = 0;
        while (offset + 4 <= data.Length)
        {
            ushort code = U16(data, offset, bigEndian);
            int length = U16(data, offset + 2, bigEndian);
            if (code == 0 || offset + 4 + length > data.Length)
            {
                break;
            }

            options.Add((code, data.Slice(offset + 4, length).ToArray()));
            offset += 4 + (length + 3) / 4 * 4;
        }

        return options;
    }

    /// <summary>A timestamp in units of 1 / <paramref name="ticksPerSecond"/> since the Unix epoch.</summary>
    private static DateTimeOffset FromTicks(ulong ticks, double ticksPerSecond)
    {
        // Resolutions that no capture tool writes (above 10^12 units a second) fall back to microseconds.
        if (!(ticksPerSecond >= 1) || ticksPerSecond > 1e12)
        {
            ticksPerSecond = 1_000_000;
        }

        ulong perSecond = (ulong)ticksPerSecond;
        ulong seconds = ticks / perSecond;
        ulong remainder = ticks % perSecond;
        long hundredNanoseconds = (long)(remainder * (ulong)TimeSpan.TicksPerSecond / perSecond);
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds((long)seconds).AddTicks(hundredNanoseconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            return DateTimeOffset.UnixEpoch;
        }
    }

    private static Packet Dissect(ReadOnlySpan<byte> data, int linkType, DateTimeOffset? time, uint captured, uint original)
    {
        string source = string.Empty;
        string destination = string.Empty;
        string protocol;
        string info = string.Empty;
        int network = -1;
        ushort etherType = 0;

        switch (linkType)
        {
            case EthernetLinkType when data.Length >= 14:
                etherType = U16(data, 12, true);
                network = 14;

                // An 802.1Q VLAN tag sits between the addresses and the real EtherType.
                if (etherType is 0x8100 or 0x88A8 && data.Length >= 18)
                {
                    etherType = U16(data, 16, true);
                    network = 18;
                }

                break;
            case 113 when data.Length >= 16:
                etherType = U16(data, 14, true);
                network = 16;
                break;
            case 276 when data.Length >= 20:
                etherType = U16(data, 0, true);
                network = 20;
                break;
            case 0 when data.Length >= 4:
                // A loopback family is written in the byte order of the capturing host, so either order is accepted.
                uint family = U32(data, 0, false);
                etherType = family is 2 or 0x02000000 ? (ushort)0x0800 : family is 10 or 24 or 28 or 30 ? (ushort)0x86DD : (ushort)0;
                network = 4;
                break;
            case 101 when data.Length >= 1:
                etherType = (data[0] >> 4) == 6 ? (ushort)0x86DD : (ushort)0x0800;
                network = 0;
                break;
        }

        if (network < 0 || network > data.Length)
        {
            return new Packet(time, linkType, original, source, destination, "link type " + linkType.ToString(CultureInfo.InvariantCulture), info) { CapturedLength = (int)captured };
        }

        ReadOnlySpan<byte> payload = data[network..];
        protocol = "other";
        if (etherType == 0x0800 && payload.Length >= 20)
        {
            int header = (payload[0] & 0x0F) * 4;
            source = new IPAddress(payload.Slice(12, 4)).ToString();
            destination = new IPAddress(payload.Slice(16, 4)).ToString();
            bool firstFragment = (U16(payload, 6, true) & 0x1FFF) == 0;
            protocol = "IPv4";
            if (header >= 20 && header <= payload.Length)
            {
                (protocol, info) = Transport(payload[9], payload[header..], firstFragment, "IPv4");
            }
        }
        else if (etherType == 0x86DD && payload.Length >= 40)
        {
            source = new IPAddress(payload.Slice(8, 16)).ToString();
            destination = new IPAddress(payload.Slice(24, 16)).ToString();
            byte next = payload[6];
            ReadOnlySpan<byte> rest = payload[40..];

            // Hop-by-hop, routing and destination options come before the transport header.
            while ((next is 0 or 43 or 60) && rest.Length >= 8)
            {
                int length = (rest[1] + 1) * 8;
                next = rest[0];
                rest = length > rest.Length ? [] : rest[length..];
            }

            (protocol, info) = Transport(next, rest, true, "IPv6");
        }
        else if (etherType == 0x0806 && payload.Length >= 28)
        {
            ushort operation = U16(payload, 6, true);
            source = new IPAddress(payload.Slice(14, 4)).ToString();
            destination = new IPAddress(payload.Slice(24, 4)).ToString();
            protocol = "ARP";
            info = operation switch
            {
                1 => "who has " + destination + "?",
                2 => source + " is at " + Convert.ToHexString(payload.Slice(8, 6)),
                _ => "operation " + operation.ToString(CultureInfo.InvariantCulture),
            };
        }
        else if (etherType != 0)
        {
            protocol = "EtherType 0x" + etherType.ToString("X4", CultureInfo.InvariantCulture);
        }

        return new Packet(time, linkType, original, source, destination, protocol, info) { CapturedLength = (int)captured };
    }

    private static (string Protocol, string Info) Transport(byte proto, ReadOnlySpan<byte> data, bool hasPorts, string network)
    {
        switch (proto)
        {
            case 6 when hasPorts && data.Length >= 14:
                return (network + " TCP", $"{U16(data, 0, true)} -> {U16(data, 2, true)} {TcpFlags(data[13])}".TrimEnd());
            case 17 when hasPorts && data.Length >= 8:
                ushort sourcePort = U16(data, 0, true);
                ushort destinationPort = U16(data, 2, true);
                if (sourcePort == 53 || destinationPort == 53)
                {
                    string dns = Dns(data[8..]);
                    return (network + " DNS", dns.Length == 0 ? $"{sourcePort} -> {destinationPort}" : dns);
                }

                return (network + " UDP", $"{sourcePort} -> {destinationPort}");
            case 1 when data.Length > 0:
                return (network + " ICMP", "type " + data[0].ToString(CultureInfo.InvariantCulture));
            case 58 when data.Length > 0:
                return (network + " ICMPv6", "type " + data[0].ToString(CultureInfo.InvariantCulture));
            default:
                return (network + " protocol " + proto.ToString(CultureInfo.InvariantCulture), string.Empty);
        }
    }

    private static string TcpFlags(byte flags)
    {
        var names = new List<string>();
        if ((flags & 0x02) != 0)
        {
            names.Add("SYN");
        }

        if ((flags & 0x10) != 0)
        {
            names.Add("ACK");
        }

        if ((flags & 0x08) != 0)
        {
            names.Add("PSH");
        }

        if ((flags & 0x01) != 0)
        {
            names.Add("FIN");
        }

        if ((flags & 0x04) != 0)
        {
            names.Add("RST");
        }

        return names.Count == 0 ? string.Empty : "[" + string.Join(',', names) + "]";
    }

    /// <summary>The first question of a DNS message: its query or response, name and record type. Unreadable gives an empty text.</summary>
    private static string Dns(ReadOnlySpan<byte> message)
    {
        if (message.Length < 12 || U16(message, 4, true) == 0)
        {
            return string.Empty;
        }

        var name = new StringBuilder();
        int offset = 12;
        while (offset < message.Length && message[offset] != 0)
        {
            int length = message[offset];
            if ((length & 0xC0) != 0 || offset + 1 + length > message.Length || name.Length > 253)
            {
                return string.Empty;
            }

            if (name.Length > 0)
            {
                name.Append('.');
            }

            name.Append(Encoding.ASCII.GetString(message.Slice(offset + 1, length)));
            offset += 1 + length;
        }

        if (offset + 3 > message.Length)
        {
            return string.Empty;
        }

        ushort type = U16(message, offset + 1, true);
        string typeName = type switch
        {
            1 => "A",
            5 => "CNAME",
            6 => "SOA",
            12 => "PTR",
            15 => "MX",
            16 => "TXT",
            28 => "AAAA",
            33 => "SRV",
            65 => "HTTPS",
            _ => type.ToString(CultureInfo.InvariantCulture),
        };
        string direction = (message[2] & 0x80) == 0 ? "query" : "response";
        return $"DNS {direction} {name} {typeName}";
    }

    private static IReadOnlyList<string> Lines(Capture capture)
    {
        var lines = new List<string>
        {
            $"Format: {capture.Format} {capture.Version} ({capture.ByteOrder}, {capture.Detail})".Replace(" ()", string.Empty),
        };
        if (capture.Format == "pcap")
        {
            lines.Add("Snapshot length: " + capture.SnapLength.ToString(CultureInfo.InvariantCulture) + " bytes");
            lines.Add("Link type: " + LinkTypeName(capture.Interfaces[0].LinkType));
        }
        else
        {
            for (int i = 0; i < capture.Interfaces.Count; i++)
            {
                Interface iface = capture.Interfaces[i];
                string name = iface.Name is null ? string.Empty : ", name " + iface.Name;
                lines.Add($"Interface {i}: {LinkTypeName(iface.LinkType)}{name}");
            }
        }

        var timed = capture.Packets.Where(packet => packet.Time is not null).Select(packet => packet.Time!.Value).ToList();
        long capturedBytes = capture.Packets.Sum(packet => (long)packet.CapturedLength);
        long wireBytes = capture.Packets.Sum(packet => (long)packet.OriginalLength);
        lines.Add("Packets: " + capture.Packets.Count + (capture.Truncated ? " (the file ends inside a packet, which is not read)" : string.Empty));
        lines.Add($"Bytes: {capturedBytes} captured, {wireBytes} on the wire");
        if (timed.Count > 0)
        {
            DateTimeOffset first = timed.Min();
            DateTimeOffset last = timed.Max();
            lines.Add("First packet: " + Utc(first));
            lines.Add("Last packet: " + Utc(last));
            lines.Add("Duration: " + (last - first).TotalSeconds.ToString("0.######", CultureInfo.InvariantCulture) + " s");
        }

        if (capture.Packets.Count > 0)
        {
            var protocols = capture.Packets
                .GroupBy(packet => packet.Protocol)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal);
            lines.Add("Protocols: " + string.Join(", ", protocols.Select(group => $"{group.Key} {group.Count()}")));

            var talkers = capture.Packets
                .Where(packet => packet.Source.Length > 0)
                .GroupBy(packet => packet.Source)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Take(MaxTalkers)
                .ToList();
            if (talkers.Count > 0)
            {
                lines.Add("Top sources:");
                foreach (var talker in talkers)
                {
                    lines.Add($"  {talker.Key}  {talker.Count()} packets");
                }
            }
        }

        if (capture.OtherBlocks.Count > 0)
        {
            lines.Add("Other blocks: " + string.Join(", ", capture.OtherBlocks.Select(pair => $"{pair.Value} {pair.Key}")));
        }

        if (capture.Comments > 0)
        {
            lines.Add("Packet comments: " + capture.Comments);
        }

        lines.Add(string.Empty);
        lines.Add("Packets:");
        DateTimeOffset? origin = timed.Count > 0 ? timed.Min() : null;
        for (int i = 0; i < capture.Packets.Count && i < MaxListed; i++)
        {
            Packet packet = capture.Packets[i];
            string when = packet.Time is null || origin is null
                ? "(no time)"
                : "+" + (packet.Time.Value - origin.Value).TotalSeconds.ToString("0.000000", CultureInfo.InvariantCulture);
            string route = packet.Source.Length == 0 ? string.Empty : $"{packet.Source} -> {packet.Destination}  ";
            string info = packet.Info.Length == 0 ? string.Empty : "  " + packet.Info;
            lines.Add($"{i + 1,5}  {when,-14} {route}{packet.Protocol}{info}  len {packet.OriginalLength}");
        }

        if (capture.Packets.Count > MaxListed)
        {
            lines.Add($"  ... and {capture.Packets.Count - MaxListed} more packets");
        }

        return lines;
    }

    private static string LinkTypeName(int linkType) => linkType switch
    {
        0 => "BSD loopback (0)",
        1 => "Ethernet (1)",
        101 => "raw IP (101)",
        105 => "IEEE 802.11 (105)",
        113 => "Linux cooked capture (113)",
        127 => "IEEE 802.11 with radiotap (127)",
        276 => "Linux cooked capture v2 (276)",
        _ => "link type " + linkType.ToString(CultureInfo.InvariantCulture),
    };

    private static string Utc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss.ffffff 'UTC'", CultureInfo.InvariantCulture);

    private static ushort U16(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);

    private static uint U32(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    private static ulong U64(ReadOnlySpan<byte> data, int offset, bool bigEndian) =>
        bigEndian ? BinaryPrimitives.ReadUInt64BigEndian(data[offset..]) : BinaryPrimitives.ReadUInt64LittleEndian(data[offset..]);
}
