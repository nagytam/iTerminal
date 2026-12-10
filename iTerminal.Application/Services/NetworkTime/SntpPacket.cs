using System.Buffers.Binary;

namespace iTerminal.Application.Services.NetworkTime;

/// <summary>
/// The SNTP packet of RFC 4330, client side: the 48-byte request and the reading of the server's answer as an offset from
/// the local clock. Pure functions, so the rules are tested without a socket; the socket is in the infrastructure.
/// </summary>
public static class SntpPacket
{
    /// <summary>The length of every NTP and SNTP packet without extensions.</summary>
    public const int Length = 48;

    private const int VersionNumber = 4;
    private const int ModeClient = 3;
    private const int ModeServer = 4;
    private const int LeapUnsynchronized = 3;
    private const int StratumUnspecified = 0;
    private const int StratumUnsynchronized = 16;

    private const int OriginateOffset = 24;
    private const int ReceiveOffset = 32;
    private const int TransmitOffset = 40;

    private const long TicksPerSecond = TimeSpan.TicksPerSecond;
    private static readonly DateTime Epoch = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A client request whose transmit timestamp is <paramref name="transmitUtc"/>. The server echoes those eight bytes back
    /// as the originate timestamp of its answer, which is how <see cref="Read"/> knows the answer belongs to this request.
    /// </summary>
    public static byte[] CreateRequest(DateTime transmitUtc)
    {
        byte[] packet = new byte[Length];
        packet[0] = (byte)((VersionNumber << 3) | ModeClient);
        BinaryPrimitives.WriteUInt64BigEndian(packet.AsSpan(TransmitOffset, 8), ToBits(transmitUtc));
        return packet;
    }

    /// <summary>
    /// Reads the server's <paramref name="answer"/> to <paramref name="request"/>, received at <paramref name="receivedUtc"/>,
    /// with the standard offset and delay: offset = ((T2 − T1) + (T3 − T4)) / 2, delay = (T4 − T1) − (T3 − T2).
    /// </summary>
    /// <exception cref="NetworkTimeException">The answer is short, is not a server's, is unsynchronised, or does not answer this request.</exception>
    public static NetworkTimeSample Read(string server, byte[] request, byte[] answer, DateTime receivedUtc)
    {
        if (answer.Length < Length)
        {
            throw new NetworkTimeException($"{server} sent {answer.Length} bytes, not an NTP packet");
        }

        int mode = answer[0] & 0x7;
        if (mode != ModeServer)
        {
            throw new NetworkTimeException($"{server} did not answer as a time server");
        }

        if (answer[0] >> 6 == LeapUnsynchronized)
        {
            throw new NetworkTimeException($"{server} has no synchronised clock");
        }

        int stratum = answer[1];
        if (stratum == StratumUnspecified)
        {
            throw new NetworkTimeException($"{server} refused the request (kiss-of-death)");
        }

        if (stratum >= StratumUnsynchronized)
        {
            throw new NetworkTimeException($"{server} has no synchronised clock");
        }

        // The originate timestamp must be the request's transmit timestamp, byte for byte: anything else is a late or stray answer.
        if (!answer.AsSpan(OriginateOffset, 8).SequenceEqual(request.AsSpan(TransmitOffset, 8)))
        {
            throw new NetworkTimeException($"{server} answered another request");
        }

        long transmit = (long)BinaryPrimitives.ReadUInt64BigEndian(answer.AsSpan(TransmitOffset, 8));
        if (transmit == 0)
        {
            throw new NetworkTimeException($"{server} sent no transmit time");
        }

        DateTime originT1 = FromBits(BinaryPrimitives.ReadUInt64BigEndian(request.AsSpan(TransmitOffset, 8)));
        DateTime serverReceiveT2 = FromBits(BinaryPrimitives.ReadUInt64BigEndian(answer.AsSpan(ReceiveOffset, 8)));
        DateTime serverTransmitT3 = FromBits(BinaryPrimitives.ReadUInt64BigEndian(answer.AsSpan(TransmitOffset, 8)));
        DateTime destinationT4 = receivedUtc;

        TimeSpan offset = TimeSpan.FromTicks(((serverReceiveT2 - originT1).Ticks + (serverTransmitT3 - destinationT4).Ticks) / 2);
        TimeSpan roundTrip = (destinationT4 - originT1) - (serverTransmitT3 - serverReceiveT2);
        return new NetworkTimeSample(server, serverTransmitT3, offset, roundTrip, stratum);
    }

    /// <summary>NTP's 64-bit timestamp: seconds since 1900 in the high 32 bits, the fraction of a second in the low 32.</summary>
    public static ulong ToBits(DateTime utc)
    {
        long ticks = (utc - Epoch).Ticks;
        ulong seconds = (ulong)(ticks / TicksPerSecond);
        ulong remainder = (ulong)(ticks % TicksPerSecond);
        ulong fraction = (remainder << 32) / TicksPerSecond;
        return (seconds << 32) | fraction;
    }

    /// <summary>The UTC time of an NTP timestamp, to the 100 ns tick.</summary>
    public static DateTime FromBits(ulong bits)
    {
        ulong seconds = bits >> 32;
        ulong fraction = bits & 0xFFFF_FFFF;
        long ticks = (long)seconds * TicksPerSecond + (long)((fraction * (ulong)TicksPerSecond + (1UL << 31)) >> 32);
        return Epoch.AddTicks(ticks);
    }
}
