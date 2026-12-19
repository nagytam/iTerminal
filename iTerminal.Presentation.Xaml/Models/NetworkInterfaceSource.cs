using System.Net.NetworkInformation;
using iTerminal.Presentation.Model;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The network interfaces the network manager lists, each read whole.</summary>
public interface INetworkInterfaceSource
{
    IReadOnlyList<NetworkInterfaceDetails> Read();
}

/// <summary>The interfaces the application's network job keeps, each read again for its addresses and traffic.</summary>
public sealed class NetworkInfoInterfaceSource(NetworkInfoModel networks) : INetworkInterfaceSource
{
    public IReadOnlyList<NetworkInterfaceDetails> Read() =>
        [.. networks.Networks.AsSnapshot().Select(network => NetworkInterfaceDetails.Read(network.Name, network.NetworkInterface))];
}
