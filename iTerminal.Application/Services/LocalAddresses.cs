using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace iTerminal.Application.Services;

/// <summary>Whether an address belongs to this machine.</summary>
public static class LocalAddresses
{
    /// <summary>True when <paramref name="address"/> belongs to this machine.</summary>
    public static bool IsLocal(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
        {
            return true;
        }
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
                .Any(unicast => unicast.Address.Equals(address));
        }
        catch
        {
            return false;
        }
    }
}
