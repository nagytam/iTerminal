using System.Net;
using System.Net.Sockets;
using iTerminal.Application.Services;
using iTerminal.Application.Services.NetworkTime;

namespace iTerminal.Infrastructure.Services.NetworkTime;

/// <summary>
/// Asks an NTP server over UDP port 123 (SNTP, RFC 4330): one request, one answer, the reading kept by
/// <see cref="SntpPacket"/>. The server is the <see cref="SettingKey"/> setting, <see cref="DefaultServer"/> when it is empty.
/// </summary>
public sealed class UdpNtpService(ISettingsService settings) : INetworkTimeService
{
    /// <summary>The setting that names the time server.</summary>
    public const string SettingKey = "Calendar.NtpServer";

    /// <summary>The server used when the setting has never been set.</summary>
    public const string DefaultServer = "pool.ntp.org";

    private const int NtpPort = 123;
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(4);

    /// <inheritdoc />
    public async Task<NetworkTimeSample> QueryAsync(CancellationToken cancellationToken = default)
    {
        string server = (settings.Get(SettingKey) ?? string.Empty).Trim();
        if (server.Length == 0)
        {
            server = DefaultServer;
        }

        IPAddress address = await ResolveAsync(server, cancellationToken);
        using var udp = new UdpClient(address.AddressFamily);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(AnswerTimeout);

        try
        {
            // Connected, so the socket takes datagrams from this address only.
            udp.Connect(address, NtpPort);
            byte[] request = SntpPacket.CreateRequest(DateTime.UtcNow);
            await udp.SendAsync(request, deadline.Token);
            UdpReceiveResult reply = await udp.ReceiveAsync(deadline.Token);
            return SntpPacket.Read(server, request, reply.Buffer, DateTime.UtcNow);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NetworkTimeException($"{server} did not answer within {(int)AnswerTimeout.TotalSeconds} seconds");
        }
        catch (SocketException exception)
        {
            throw new NetworkTimeException($"{server} could not be asked: {exception.Message}", exception);
        }
    }

    private static async Task<IPAddress> ResolveAsync(string server, CancellationToken cancellationToken)
    {
        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(server, cancellationToken);
        }
        catch (SocketException exception)
        {
            throw new NetworkTimeException($"{server} could not be found: {exception.Message}", exception);
        }

        // A pool name has several addresses; the first IPv4 one answers for the rest of the exchange.
        return addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
            ?? addresses.FirstOrDefault()
            ?? throw new NetworkTimeException($"{server} has no address");
    }
}
