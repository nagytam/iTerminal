namespace iTerminal.Application.Services.NetworkTime;

/// <summary>Reads the time from a network time server (NTP). The end-to-end suite replaces it, so no run reaches a time server.</summary>
public interface INetworkTimeService
{
    /// <summary>Asks the configured time server once and reads the local clock's offset from it.</summary>
    /// <exception cref="NetworkTimeException">The server did not resolve, did not answer in time, or answered with something unusable.</exception>
    Task<NetworkTimeSample> QueryAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// One reading of a time server.
/// </summary>
/// <param name="Server">The server asked.</param>
/// <param name="ServerTimeUtc">The server's clock when it answered.</param>
/// <param name="Offset">The server's time minus the local clock: negative when the local clock is ahead, positive when it is behind.</param>
/// <param name="RoundTrip">The network delay of the exchange, without the server's own processing time.</param>
/// <param name="Stratum">The server's distance from a reference clock (1 is a reference itself).</param>
public sealed record NetworkTimeSample(string Server, DateTime ServerTimeUtc, TimeSpan Offset, TimeSpan RoundTrip, int Stratum);

/// <summary>A time server could not give a reading. The message is for the person, in English, and names the server.</summary>
public sealed class NetworkTimeException(string message, Exception? innerException = null) : Exception(message, innerException);
