

using Serilog;
using System.Text.Json;

namespace iTerminal.Application.Services.Torrents;

/// <summary>One torrent as the manager lists it: a snapshot, safe to hold on to.</summary>
public sealed record TorrentItem(
    string Id,
    string Name,
    TorrentStatus Status,
    double Progress,
    long Size,
    long DownloadRate,
    long UploadRate,
    int Peers,
    string SavePath,
    string? Error);

/// <summary>The three kinds of thing the add prompt accepts.</summary>
public enum TorrentSourceKind
{
    Invalid,
    Magnet,
    File,
    Url,
}
