using iTerminal.Application.Services;
using iTerminal.Domain.Data;

namespace iTerminal.Application.Services.Documents;

/// <summary>Where the document library looks: the folder the user set, or the default Documents folder.</summary>
public static class DocumentLibraryPaths
{
    /// <summary>
    /// The folder the indexer walks: the <c>DocumentsFolder</c> setting when it is set, otherwise
    /// the user's Documents folder. Shared with the settings page so both show the same default.
    ///
    /// <para>On Windows this is the Documents known folder, which follows a redirected location
    /// (OneDrive, for example). Elsewhere it is <c>Documents</c> in the home folder.</para>
    /// </summary>
    public static string ResolveDocumentsFolder(ISettingsService? settingsService)
    {
        string? configured = settingsService?.Get(Settings.DocumentsFolder);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        if (OperatingSystem.IsWindows())
        {
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents");
    }
}
