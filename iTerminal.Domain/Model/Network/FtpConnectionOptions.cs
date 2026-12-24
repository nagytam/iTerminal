namespace iTerminal.Domain.Model.Network;

/// <summary>Whether and how an FTP connection is encrypted.</summary>
public enum FtpTlsMode
{
    /// <summary>Explicit FTPS, falling back to plain FTP where that is allowed.</summary>
    Auto,

    /// <summary>AUTH TLS on the control port; a server without it is refused.</summary>
    Explicit,

    /// <summary>TLS from the first byte, usually on port 990.</summary>
    Implicit,

    /// <summary>Plain FTP: the password crosses the network in clear text.</summary>
    None,
}

/// <summary>Who opens an FTP data connection.</summary>
public enum FtpDataMode
{
    Auto,
    Passive,
    Active,
}

/// <summary>What a saved FTP connection chose.</summary>
public sealed record FtpConnectionOptions(FtpTlsMode Tls = FtpTlsMode.Auto, FtpDataMode Data = FtpDataMode.Auto);
