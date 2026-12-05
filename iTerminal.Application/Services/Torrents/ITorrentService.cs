

using Serilog;
using System.Text.Json;

namespace iTerminal.Application.Services.Torrents;

public interface ITorrentService
{
    /// <summary>Where a torrent goes when no folder is given.</summary>
    string DefaultDownloadDirectory { get; }

    /// <summary>Every torrent, in the order added.</summary>
    IReadOnlyList<TorrentItem> Snapshot();

    /// <summary>Adds a magnet link, a <c>.torrent</c> file or the URL of one, and starts it. Returns the new item's id.</summary>
    Task<string> AddAsync(string source, string? saveDirectory = null, CancellationToken cancellationToken = default);

    /// <summary>Starts the torrents saved by an earlier run that were not paused. Does nothing when there are none.</summary>
    Task RestoreAsync(CancellationToken cancellationToken = default);

    Task PauseAsync(string id);
    Task ResumeAsync(string id);

    /// <summary>Forgets the torrent; with <paramref name="deleteData"/> its downloaded files go too.</summary>
    Task RemoveAsync(string id, bool deleteData);

    /// <summary>Stops everything and closes the listening sockets.</summary>
    Task ShutdownAsync();

    /// <summary>What the text names: a magnet link, a web address, a torrent file, or nothing usable.</summary>
    TorrentSourceKind Classify(string? text);
}
