using iTerminal.Application.Services.NetworkTime;

namespace iTerminal.Core.Test.Services.NetworkTime;

[TestClass]
public class SntpPacketTest
{
    private static readonly DateTime T0 = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A server whose clock is 2 s behind the local one, with 100 ms each way on the wire and no time spent in the server:
    /// the local clock sends at T0, the server gets it at T0 + 0.1 s (its own clock reads 2 s less), and the answer lands at T0 + 0.2 s.
    /// </summary>
    private static (byte[] Request, byte[] Answer) Exchange(
        byte firstByte = 0x24, byte stratum = 2, bool echoOriginate = true, DateTime? serverReceive = null, DateTime? serverTransmit = null)
    {
        byte[] request = SntpPacket.CreateRequest(T0);
        byte[] answer = new byte[SntpPacket.Length];
        answer[0] = firstByte;
        answer[1] = stratum;
        if (echoOriginate)
        {
            Array.Copy(request, 40, answer, 24, 8);
        }

        DateTime receive = serverReceive ?? T0.AddMilliseconds(-1900);
        DateTime transmit = serverTransmit ?? receive;
        WriteBigEndian(answer, 32, SntpPacket.ToBits(receive));
        WriteBigEndian(answer, 40, SntpPacket.ToBits(transmit));
        return (request, answer);
    }

    private static void WriteBigEndian(byte[] buffer, int offset, ulong value)
    {
        for (int i = 0; i < 8; i++)
        {
            buffer[offset + i] = (byte)(value >> (56 - 8 * i));
        }
    }

    [TestMethod]
    public void RequestIsVersion4ClientWithTheTransmitTime()
    {
        byte[] request = SntpPacket.CreateRequest(T0);

        Assert.AreEqual(SntpPacket.Length, request.Length);
        Assert.AreEqual(0x23, request[0], "leap 0, version 4, mode 3 (client)");
        Assert.AreEqual(SntpPacket.ToBits(T0), ToBigEndian(request, 40));
    }

    [TestMethod]
    public void TimestampsRoundTripToTheTick()
    {
        var time = new DateTime(2026, 12, 10, 10, 11, 12, 345, DateTimeKind.Utc).AddTicks(1234);

        DateTime back = SntpPacket.FromBits(SntpPacket.ToBits(time));

        Assert.IsTrue(Math.Abs((back - time).Ticks) <= 1, $"{time:O} came back as {back:O}");
    }

    [TestMethod]
    public void OffsetIsServerMinusLocalAndTheDelayIsTheRoundTrip()
    {
        var (request, answer) = Exchange(serverReceive: T0.AddMilliseconds(-1900), serverTransmit: T0.AddMilliseconds(-1900));

        NetworkTimeSample sample = SntpPacket.Read("time.example", request, answer, T0.AddMilliseconds(200));

        Assert.AreEqual("time.example", sample.Server);
        Assert.AreEqual(2, sample.Stratum);
        Assert.AreEqual(-2.0, sample.Offset.TotalSeconds, 0.001, "the local clock is 2 s ahead");
        Assert.AreEqual(0.2, sample.RoundTrip.TotalSeconds, 0.001);
        Assert.AreEqual(T0.AddMilliseconds(-1900).Ticks, sample.ServerTimeUtc.Ticks, 2);
    }

    [TestMethod]
    public void AnAnswerBehindTheClockHasAPositiveOffset()
    {
        // A server 3 s ahead: it receives at T0 + 0.1 s on its clock, which reads 3.1 s more than the local one.
        var (request, answer) = Exchange(serverReceive: T0.AddMilliseconds(3100), serverTransmit: T0.AddMilliseconds(3100));

        NetworkTimeSample sample = SntpPacket.Read("time.example", request, answer, T0.AddMilliseconds(200));

        Assert.AreEqual(3.0, sample.Offset.TotalSeconds, 0.001, "the local clock is 3 s behind");
    }

    [TestMethod]
    public void AnAnswerThatDoesNotEchoTheRequestIsRefused()
    {
        var (request, answer) = Exchange(echoOriginate: false);

        var exception = Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request, answer, T0));

        StringAssert.Contains(exception.Message, "another request");
    }

    [TestMethod]
    public void AClientPacketIsNotAServersAnswer()
    {
        var (request, answer) = Exchange(firstByte: 0x1B);

        Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request, answer, T0));
    }

    [TestMethod]
    public void AKissOfDeathIsRefused()
    {
        var (request, answer) = Exchange(stratum: 0);

        var exception = Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request, answer, T0));

        StringAssert.Contains(exception.Message, "kiss-of-death");
    }

    [TestMethod]
    public void AnUnsynchronisedServerIsRefused()
    {
        var (request, answer) = Exchange(firstByte: 0xE4, stratum: 2);
        var (request16, answer16) = Exchange(stratum: 16);

        Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request, answer, T0));
        Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request16, answer16, T0));
    }

    [TestMethod]
    public void AShortAnswerIsRefused()
    {
        var (request, answer) = Exchange();

        Assert.ThrowsExactly<NetworkTimeException>(() => SntpPacket.Read("time.example", request, answer[..20], T0));
    }

    private static ulong ToBigEndian(byte[] buffer, int offset)
    {
        ulong value = 0;
        for (int i = 0; i < 8; i++)
        {
            value = (value << 8) | buffer[offset + i];
        }

        return value;
    }
}
