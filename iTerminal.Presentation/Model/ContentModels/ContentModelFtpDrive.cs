using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Domain.Model.Network;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using Serilog;

namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>
/// Remote drive content model backed by FTP (<c>ftp://[user@]host[:port]/path</c>). See
/// <see cref="ContentModelRemoteDrive"/> for the shared listing/caching/delegation behavior; this
/// class resolves the login — a saved FTP connection's password from the vault, else anonymous —
/// and lets a cross-drive folder copy walk the folder through <see cref="IFolderListingFileSystem"/>.
/// </summary>
public class ContentModelFtpDrive(
    string name,
    ISettingsService settingsService,
    IFtpFileSystemService ftpFileSystemService,
    FolderHistoryService folderHistoryService,
    IFrequentExecutionGuardService frequentExecutionGuardService,
    IMemoryCacheService memoryCacheService,
    ILogger logger,
    INetworkProfileService? networkProfileService = null,
    IPasswordManager? passwordManager = null)
    : ContentModelRemoteDrive(name, settingsService, ftpFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger),
      IFolderListingFileSystem
{
    protected override void Connect(Url url)
    {
        // Anonymous too: a saved connection without a user name still chooses its security and data mode.
        var profile = networkProfileService?.GetAll().FirstOrDefault(p =>
            p.Protocol == NetworkProtocol.Ftp
            && string.Equals(p.Host, url.Host, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Username, url.Username ?? string.Empty, StringComparison.OrdinalIgnoreCase));

        if (profile is { HasSavedCredential: true } && passwordManager is { IsUnlocked: false })
        {
            passwordManager.Unlock();
        }

        var password = profile is not null && profile.HasSavedCredential
            ? passwordManager?.GetSecret(profile.Id)
            : null;
        ftpFileSystemService.Connect(url.Host, url.Username, password,
            profile is null ? null : new FtpConnectionOptions(profile.FtpTls, profile.FtpData));
    }

    protected override string FormatConnectionError(Url url, Exception exception) =>
        $"FTP connection error: {url.Host}: {exception.Message}";

    public override IEnumerable<Url> ListChildren(Url folderUrl) =>
        ftpFileSystemService is IFolderListingFileSystem listing
            ? listing.ListChildren(folderUrl)
            : [];
}
