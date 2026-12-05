using System.Net;

namespace iTerminal.Domain.Model.Network;

public record DiscoveredHost(
    IPAddress IPAddress,
    bool SshAvailable,
    bool SmbAvailable,
    IReadOnlyList<string> Shares,
    int SmbVersion = 0);
