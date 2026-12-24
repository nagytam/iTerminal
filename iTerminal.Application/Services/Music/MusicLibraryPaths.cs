using iTerminal.Application.Services;
using iTerminal.Domain.Data;

namespace iTerminal.Application.Services.Music;

/// <summary>Where the music library looks: the folder the user set, or the default Music folder.</summary>
public static class MusicLibraryPaths
{
    /// <summary>
    /// The folder the indexer walks: the <c>MusicFolder</c> setting when it is set, otherwise the
    /// platform's own Music folder. Shared with the settings page so both show the same default.
    /// </summary>
    public static string ResolveMusicFolder(ISettingsService? settingsService)
    {
        string? configured = settingsService?.Get(Settings.MusicFolder);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        if (!string.IsNullOrWhiteSpace(music))
        {
            return music;
        }

        // No Music folder is registered (for example a bare Linux session): the conventional folder under the home directory.
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Music");
    }
}
