

using Serilog;
using System.Text.Json;

namespace iTerminal.Application.Services.Torrents;

/// <summary>Where a torrent is in its life, as the manager shows it.</summary>
public enum TorrentStatus
{
    Starting,
    Metadata,
    Checking,
    Downloading,
    Seeding,
    Paused,
    Stopped,
    Error,
}
