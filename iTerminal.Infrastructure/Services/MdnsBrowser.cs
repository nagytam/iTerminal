using System.Net;
using System.Net.Sockets;
using iTerminal.Application.Services.Mdns;

namespace iTerminal.Infrastructure.Services;

/// <summary>
/// Finds the Bonjour services on the local link: it asks for each service type, listens for the answers for a short while, and returns
/// what they name. It listens on the mDNS port when it can, and on a port of its own when the port is taken (a system resolver often holds
/// it); the question asks for unicast answers, so both ways reach it. IPv4 only, on the default interface.
/// </summary>
public static class MdnsBrowser
{
    /// <summary>How long the answers are collected when the caller does not say.</summary>
    public static readonly TimeSpan DefaultListen = TimeSpan.FromSeconds(3);

    /// <summary>The query is sent again this long after the first, for an answer lost on the way.</summary>
    private static readonly TimeSpan ResendAfter = TimeSpan.FromSeconds(1);

    public static async Task<IReadOnlyList<BonjourService>> BrowseAsync(IEnumerable<string> serviceTypes, TimeSpan listen, CancellationToken cancellationToken = default)
    {
        var query = MdnsMessage.BuildQuery(serviceTypes);
        var answers = new MdnsAnswers();
        using var socket = OpenSocket();
        var destination = new IPEndPoint(MdnsMessage.Group, MdnsMessage.Port);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stop.CancelAfter(listen);

        // The listener reads until the window closes; the answers it merges are read only after it has stopped.
        var listener = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    var result = await socket.ReceiveAsync(stop.Token);
                    try
                    {
                        MdnsMessage.Parse(result.Buffer, answers);
                    }
                    catch (FormatException)
                    {
                        // A packet that is not mDNS, or is cut short, is skipped; the ones before it still count.
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // The window closed.
            }
        }, CancellationToken.None);

        try
        {
            await socket.SendAsync(query, destination, stop.Token);
            await Task.Delay(ResendAfter, stop.Token);
            await socket.SendAsync(query, destination, stop.Token);
            await Task.Delay(listen > ResendAfter ? listen - ResendAfter : TimeSpan.Zero, stop.Token);
        }
        catch (OperationCanceledException)
        {
            // The window is over (or the caller stopped the browse): what arrived still counts.
        }
        catch (SocketException)
        {
            // No multicast route here (no network, or a firewall): the browse finds nothing, as a scan of an empty subnet does.
        }
        stop.Cancel();
        await listener;
        return MdnsMessage.Resolve(answers);
    }

    /// <summary>The mDNS port when it can be shared and joined; otherwise a port of the system's choosing, which the unicast answers reach.</summary>
    private static UdpClient OpenSocket()
    {
        var shared = new UdpClient(AddressFamily.InterNetwork);
        try
        {
            shared.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            shared.Client.Bind(new IPEndPoint(IPAddress.Any, MdnsMessage.Port));
            shared.JoinMulticastGroup(MdnsMessage.Group);
            return shared;
        }
        catch (SocketException)
        {
            shared.Dispose();
            return new UdpClient(0, AddressFamily.InterNetwork);
        }
    }
}
