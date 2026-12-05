namespace iTerminal.Application.Services.Torrents;

/// <summary>Trims what a user pastes or drags as a torrent source.</summary>
public static class TorrentSourceText
{
    /// <summary>Trims the spaces and the quotes a file manager puts around a dragged or copied path.</summary>
    public static string Clean(string? text) => (text ?? string.Empty).Trim().Trim('"');
}
