using System.Diagnostics;
using System.Net.NetworkInformation;

namespace iTerminal.Domain.Data;

[DebuggerDisplay("{Name}")]
public class NetworkInfo
{
    public string Name { get; set; } = string.Empty;
    public NetworkInterface NetworkInterface { get; set; } = null!;
}
