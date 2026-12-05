using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace iTerminal.Presentation.Model;

/// <summary>
/// What the network manager shows about one interface: its addresses, gateway and name servers, link speed, MTU and traffic.
/// Read once per sample on a worker thread (<see cref="Read"/>), then immutable, so the table and the details pane can draw it
/// from the UI thread without touching the operating system.
/// </summary>
public sealed record NetworkInterfaceDetails(
    string Name,
    string Description,
    OperationalStatus Status,
    NetworkInterfaceType Type,
    IReadOnlyList<string> Ipv4Addresses,
    IReadOnlyList<string> Ipv6Addresses,
    IReadOnlyList<string> GatewayAddresses,
    IReadOnlyList<string> DnsServers,
    string? MacAddress,
    long? SpeedBitsPerSecond,
    int? Mtu,
    long? BytesReceived,
    long? BytesSent)
{
    /// <summary>The first IPv4 address, which is what the table shows and what Copy address puts on the clipboard.</summary>
    public string? Ipv4Address => Ipv4Addresses.Count > 0 ? Ipv4Addresses[0] : null;

    public bool IsUp => Status == OperationalStatus.Up;

    /// <summary>
    /// Whether the filter text appears in the name, the description, the status, the type or any address. The match is
    /// case-insensitive, and an empty filter matches everything.
    /// </summary>
    public bool Matches(string filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return true;
        }

        string text = filter.Trim();
        return Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || Description.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || Status.ToString().Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || Type.ToString().Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || Ipv4Addresses.Any(address => address.Contains(text, StringComparison.Ordinal))
            || Ipv6Addresses.Any(address => address.Contains(text, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>
    /// The IPv4 address as a number, so that addresses sort by their numbers (10.0.0.9 before 10.0.0.10), and -1 when the
    /// interface has none, so that it sorts first.
    /// </summary>
    public long Ipv4SortKey()
    {
        if (Ipv4Address is null || !IPAddress.TryParse(Ipv4Address, out IPAddress? address))
        {
            return -1;
        }

        byte[] bytes = address.GetAddressBytes();
        return bytes.Length == 4 ? ((long)bytes[0] << 24) | ((long)bytes[1] << 16) | ((long)bytes[2] << 8) | bytes[3] : -1;
    }

    /// <summary>Reads an interface. A value the system does not give (or refuses) is left empty rather than failing the sample.</summary>
    public static NetworkInterfaceDetails Read(string name, NetworkInterface? networkInterface)
    {
        if (networkInterface is null)
        {
            return new NetworkInterfaceDetails(name.Trim(), string.Empty, OperationalStatus.Unknown, NetworkInterfaceType.Unknown,
                [], [], [], [], null, null, null, null, null);
        }

        var ipv4 = new List<string>();
        var ipv6 = new List<string>();
        var gateways = new List<string>();
        var dns = new List<string>();
        int? mtu = null;
        try
        {
            IPInterfaceProperties properties = networkInterface.GetIPProperties();
            mtu = properties.GetIPv4Properties()?.Mtu;
            IEnumerable<IPAddress> unicast = properties.UnicastAddresses.Select(information => information.Address);
            ipv4.AddRange(unicast.Where(address => address.AddressFamily == AddressFamily.InterNetwork).Select(address => address.ToString()));
            ipv6.AddRange(unicast.Where(address => address.AddressFamily == AddressFamily.InterNetworkV6).Select(WithoutScope));

            gateways.AddRange(properties.GatewayAddresses
                .Select(gateway => gateway.Address)
                .Where(address => !IPAddress.Any.Equals(address) && !IPAddress.IPv6Any.Equals(address))
                .Select(WithoutScope)
                .Distinct());
            dns.AddRange(properties.DnsAddresses.Select(WithoutScope).Distinct());
        }
        catch (Exception exception)
        {
            // The MTU and the addresses come from the same call; a platform that refuses it leaves both empty.
            Debug.WriteLine($"{nameof(NetworkInterfaceDetails)}.{nameof(Read)} addresses failed: {exception}");
        }

        long? received = null;
        long? sent = null;
        try
        {
            IPInterfaceStatistics statistics = networkInterface.GetIPStatistics();
            received = statistics.BytesReceived;
            sent = statistics.BytesSent;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"{nameof(NetworkInterfaceDetails)}.{nameof(Read)} statistics failed: {exception}");
        }

        long? speed = null;
        try
        {
            speed = networkInterface.Speed;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"{nameof(NetworkInterfaceDetails)}.{nameof(Read)} speed failed: {exception}");
        }

        byte[] physical = networkInterface.GetPhysicalAddress().GetAddressBytes();

        return new NetworkInterfaceDetails(
            name.Trim(),
            networkInterface.Description,
            networkInterface.OperationalStatus,
            networkInterface.NetworkInterfaceType,
            ipv4,
            ipv6,
            gateways,
            dns,
            physical.Length > 0 ? string.Join('-', physical.Select(b => b.ToString("X2", CultureInfo.InvariantCulture))) : null,
            speed is > 0 ? speed : null,
            mtu is > 0 ? mtu : null,
            received,
            sent);
    }

    /// <summary>The link speed in Mbit/s or Gbit/s, as a short label such as "1000 Mbit/s" or "2.5 Gbit/s".</summary>
    public static string FormatSpeed(long bitsPerSecond)
    {
        if (bitsPerSecond >= 1_000_000_000)
        {
            return (bitsPerSecond / 1_000_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + " Gbit/s";
        }

        return (bitsPerSecond / 1_000_000).ToString(CultureInfo.InvariantCulture) + " Mbit/s";
    }

    /// <summary>An IPv6 address without its zone (the "%2" a link-local address carries), which is what the table and the copy show.</summary>
    private static string WithoutScope(IPAddress address)
    {
        string text = address.ToString();
        int scope = text.IndexOf('%', StringComparison.Ordinal);
        return scope < 0 ? text : text[..scope];
    }
}
