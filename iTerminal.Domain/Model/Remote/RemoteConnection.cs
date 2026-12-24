using iConsole.Data;
using System.Net;
using iTerminal.Domain.Model.Network;
using System.Text.RegularExpressions;

namespace iTerminal.Domain.Model.Remote;

/// <summary>What a saved <see cref="RemoteConnection"/> speaks.</summary>
public enum RemoteProtocol
{
    Ssh,
    PowerShell,

    /// <summary>A file drive, <c>ftp://</c> (FTPS is negotiated by the service). Opened as a panel, never as a shell.</summary>
    Ftp,

    /// <summary>A file drive, <c>dav://</c>, or <c>davs://</c> when <see cref="RemoteConnection.Secure"/> is set.</summary>
    WebDav,

    /// <summary>A file drive on a Windows or Samba share, <c>smb://</c>, on port 445.</summary>
    Smb,

    /// <summary>A file drive on Amazon S3 or an S3-compatible server, <c>s3://</c>.</summary>
    S3,
}

/// <summary>How a PowerShell remoting session reaches its host.</summary>
public enum PowerShellTransport
{
    /// <summary>WS-Management (<c>Enter-PSSession -ComputerName</c>): Windows hosts, Windows clients only.</summary>
    WinRm,

    /// <summary>PowerShell over SSH (<c>Enter-PSSession -HostName</c>): any host with an SSH server and PowerShell 7 on this side.</summary>
    Ssh,
}

/// <summary>
/// One entry of the remote connection manager: where to connect and how. It never holds a password —
/// <c>ssh</c> and PowerShell ask for it on the terminal they are given, which is also where a key's
/// passphrase or a host-key question belongs. An FTP or WebDAV entry has no terminal to ask on, so its
/// password lives in the password manager under <see cref="Id"/>, the way the drives look it up
/// (<see cref="HasSavedCredential"/> only says that one is there).
/// </summary>
public sealed partial class RemoteConnection
{
    public const int MaxNameLength = 60;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public RemoteProtocol Protocol { get; set; } = RemoteProtocol.Ssh;
    public string Host { get; set; } = string.Empty;
    public int? Port { get; set; }
    public string Username { get; set; } = string.Empty;

    /// <summary>Private key to authenticate with (SSH, and PowerShell over SSH); empty for the ssh defaults — agent, config, default keys.</summary>
    public string? PrivateKeyPath { get; set; }

    /// <summary>PowerShell only.</summary>
    public PowerShellTransport Transport { get; set; } = PowerShellTransport.WinRm;

    public string? Notes { get; set; }
    public DateTime? LastConnectedUtc { get; set; }

    /// <summary>WebDAV only: HTTPS (<c>davs://</c>) rather than HTTP.</summary>
    public bool Secure { get; set; }

    /// <summary>FTP only: whether and how the connection is encrypted.</summary>
    public FtpTlsMode FtpTls { get; set; } = FtpTlsMode.Auto;

    /// <summary>FTP only: who opens the data connection.</summary>
    public FtpDataMode FtpData { get; set; } = FtpDataMode.Auto;

    /// <summary>S3 only: the region requests are signed for; empty leaves it to the drive.</summary>
    public string? Region { get; set; }

    /// <summary>
    /// File drives: the folder the panel opens in; empty is the root. SMB: <c>share[/folder]</c>, the share being
    /// required. S3: <c>bucket[/prefix]</c>; empty lists the buckets.
    /// </summary>
    public string? RemotePath { get; set; }

    /// <summary>File drives: a password for this entry is in the password manager.</summary>
    public bool HasSavedCredential { get; set; }

    /// <summary>The port the connection actually uses.</summary>
    public int EffectivePort => Port ?? DefaultPort;

    public int DefaultPort => Protocol switch
    {
        RemoteProtocol.Ftp => FtpTls == FtpTlsMode.Implicit ? 990 : 21,
        RemoteProtocol.Smb => 445,
        RemoteProtocol.S3 => 443,
        RemoteProtocol.WebDav => Secure ? 443 : 80,
        RemoteProtocol.PowerShell when Transport == PowerShellTransport.WinRm => 5985,
        _ => 22,
    };

    public bool UsesSsh => Protocol == RemoteProtocol.Ssh || (Protocol == RemoteProtocol.PowerShell && Transport == PowerShellTransport.Ssh);

    /// <summary>Opened as a panel drive; there is no shell to lend the terminal to.</summary>
    public bool IsFileDrive => IsFileProtocol(Protocol);

    public static bool IsFileProtocol(RemoteProtocol protocol) =>
        protocol is RemoteProtocol.Ftp or RemoteProtocol.WebDav or RemoteProtocol.Smb or RemoteProtocol.S3;

    /// <summary>
    /// The host as the drives see it — <c>host</c> or <c>host:port</c> — which is what a saved
    /// <see cref="Network.NetworkConnectionProfile"/> is matched on. The default port is left off, because
    /// a URL without one carries the bare host.
    /// </summary>
    public string DriveHost
    {
        get
        {
            // A URL without a port means 21 to the FTP drive, so implicit FTPS keeps its 990 in the address.
            var urlDefault = Protocol == RemoteProtocol.Ftp ? 21 : DefaultPort;
            return EffectivePort != urlDefault ? $"{Host}:{EffectivePort}" : Host;
        }
    }

    /// <summary>The drive URL of a file-drive entry: <c>ftp://user@host[:port]/path</c>, <c>dav[s]://…</c>, <c>smb://…</c> or <c>s3://key@bucket/…</c>.</summary>
    public string DriveUrl
    {
        get
        {
            var path = (RemotePath ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
            var user = string.IsNullOrEmpty(Username) ? string.Empty : Username + "@";
            if (Protocol is RemoteProtocol.Smb or RemoteProtocol.S3)
            {
                // These name a folder by its closing slash. S3 has the bucket where the others have the host.
                var folder = path.TrimEnd('/');
                return Protocol == RemoteProtocol.Smb ? $"{Container.SMB}{user}{Host}/{folder}/"
                    : $"{Container.S3}{user}{(folder.Length == 0 ? string.Empty : folder + "/")}{(folder.Length == 0 ? "/" : string.Empty)}";
            }

            var scheme = Protocol switch
            {
                RemoteProtocol.Ftp => Container.FTP,
                RemoteProtocol.WebDav when Secure => Container.WEBDAV_SECURE,
                _ => Container.WEBDAV,
            };
            return $"{scheme}{user}{DriveHost}/{path}";
        }
    }

    /// <summary><c>user@host</c>, or just the host when no user is set.</summary>
    public string Destination
    {
        get
        {
            var host = Protocol == RemoteProtocol.S3 && Host.Length == 0 ? "Amazon S3" : Host;
            return string.IsNullOrEmpty(Username) ? host : $"{Username}@{host}";
        }
    }

    /// <summary>Why this entry cannot be saved or connected to, or null when it is sound.</summary>
    public string? Validate()
    {
        var name = Name.Trim();
        if (name.Length == 0)
        {
            return iConsole.Localization.UiText.Get("Remote.NameNeeded", "Give the connection a name, so it can be found in the list.");
        }

        if (name.Length > MaxNameLength)
        {
            return string.Format(iConsole.Localization.UiText.Get("Remote.NameLong", "The name is longer than {0} characters."), MaxNameLength);
        }

        if (!HasValidHost)
        {
            return iConsole.Localization.UiText.Get("Remote.HostInvalid", "The host must be a host name or an IP address.");
        }

        if (Port is { } port && (port < 1 || port > 65535))
        {
            return iConsole.Localization.UiText.Get("Remote.PortInvalid", "The port must be between 1 and 65535.");
        }

        if (!IsValidUsername(Username))
        {
            return iConsole.Localization.UiText.Get("Remote.UserInvalid", "The user name has characters that cannot be passed on safely.");
        }

        if (!string.IsNullOrEmpty(PrivateKeyPath) && PrivateKeyPath.Any(char.IsControl))
        {
            return iConsole.Localization.UiText.Get("Remote.KeyInvalid", "The key file path has control characters.");
        }

        if (IsFileDrive)
        {
            // The user name is written into a URL, where these end it early.
            if (Username.IndexOfAny(['@', '/', '\\', ':']) >= 0)
            {
                return iConsole.Localization.UiText.Get("Remote.FileUserInvalid", "The user name of a file drive cannot contain @ / \\ or : (it is written into the drive's address).");
            }

            if (!string.IsNullOrEmpty(RemotePath) && RemotePath.Any(char.IsControl))
            {
                return iConsole.Localization.UiText.Get("Remote.FolderInvalid", "The folder has control characters.");
            }
        }

        if (Protocol == RemoteProtocol.Smb && string.IsNullOrWhiteSpace(RemotePath?.Replace('\\', '/').Trim('/')))
        {
            return iConsole.Localization.UiText.Get("Remote.ShareNeeded", "An SMB connection needs a share name in Folder.");
        }

        if (Protocol == RemoteProtocol.S3 && string.IsNullOrWhiteSpace(Username))
        {
            return iConsole.Localization.UiText.Get("Remote.KeyIdNeeded", "An S3 connection needs the access key id in User.");
        }

        // The region is written into the server's name.
        if (Protocol == RemoteProtocol.S3 && Region?.Trim().Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') == true)
        {
            return iConsole.Localization.UiText.Get("Remote.RegionInvalid", "A region has only letters, digits and dashes.");
        }

        return null;
    }

    /// <summary>
    /// Whether <see cref="Host"/> suits the protocol. S3's is an optional endpoint (a host or an <c>http(s)</c>
    /// address); SMB's must be one the <c>smb://</c> address can carry.
    /// </summary>
    public bool HasValidHost => Protocol switch
    {
        RemoteProtocol.Smb => SmbHostPattern().IsMatch(Host),
        // A bare host with a colon (IPv6) makes no address, and the S3 drive would fall back to Amazon.
        RemoteProtocol.S3 => Host.Length == 0 || (IsValidHost(Host) && !Host.Contains(':'))
            || (Uri.TryCreate(Host, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
                && uri.UserInfo.Length == 0 && uri.PathAndQuery == "/" && !Host.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))),
        _ => IsValidHost(Host),
    };

    /// <summary>
    /// A host name or address that begins with a letter, digit or colon — never a dash, which
    /// <c>ssh</c> would take for an option — and has nothing a shell could read as syntax.
    /// </summary>
    public static bool IsValidHost(string? host)
    {
        if (string.IsNullOrEmpty(host) || host.Length > 253)
        {
            return false;
        }

        return HostPattern().IsMatch(host) || (host.Contains(':') && !host.Contains('%') && IPAddress.TryParse(host, out _));
    }

    /// <summary>Names, <c>DOMAIN\name</c> and <c>name@domain</c>; no quotes, spaces or leading dash.</summary>
    public static bool IsValidUsername(string? username) =>
        string.IsNullOrEmpty(username) || (username.Length <= 128 && UsernamePattern().IsMatch(username));

    public RemoteConnection Clone() => (RemoteConnection)MemberwiseClone();

    [GeneratedRegex(@"^[A-Za-z0-9]([A-Za-z0-9._-]*[A-Za-z0-9])?$")]
    private static partial Regex HostPattern();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.-]*$")]
    private static partial Regex SmbHostPattern();

    [GeneratedRegex(@"^[A-Za-z0-9_.][A-Za-z0-9_.\-\\@$]*$")]
    private static partial Regex UsernamePattern();
}
