using iConsole.Localization;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Domain.Model.Network;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using Serilog;

namespace iTerminal.Presentation.Model.ContentModels;

/// <summary>
/// Remote drive content model backed by SMB. See <see cref="ContentModelRemoteDrive"/> for the
/// shared listing/caching/delegation behavior; this class only resolves the saved share
/// credentials and connects the SMB service.
/// </summary>
public class ContentModelSmbDrive(
    string name,
    ISettingsService settingsService,
    ISmbFileSystemService smbFileSystemService,
    INetworkProfileService networkProfileService,
    IPasswordManager passwordManager,
    FolderHistoryService folderHistoryService,
    IFrequentExecutionGuardService frequentExecutionGuardService,
    IMemoryCacheService memoryCacheService,
    ILogger logger
    )
    : ContentModelRemoteDrive(name, settingsService, smbFileSystemService, folderHistoryService, frequentExecutionGuardService, memoryCacheService, logger)
{
    protected override void Connect(Url url)
    {
        var profile = networkProfileService.GetAll().FirstOrDefault(p =>
            p.Protocol == NetworkProtocol.Smb
            && string.Equals(p.Host, url.Host, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.ShareName, url.Share, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Username, url.Username, StringComparison.OrdinalIgnoreCase));
        // The vault is locked after a restart until something opens it.
        if ((profile is { HasSavedCredential: true } || !string.IsNullOrEmpty(url.Username)) && !passwordManager.IsUnlocked)
        {
            passwordManager.Unlock();
        }
        var password = profile is not null && profile.HasSavedCredential ? passwordManager.GetSecret(profile.Id) : null;
        // A login typed on the 7-SMB page is kept in the password safe under its host and user, not as a profile.
        if (password is null && !string.IsNullOrEmpty(url.Username))
        {
            password = passwordManager.GetSecret(SmbLoginKey.Id(url.Host, url.Username));
        }
        smbFileSystemService.Connect(url.Host, url.Share, url.Username, password ?? string.Empty);
    }

    protected override string FormatConnectionError(Url url, Exception exception) =>
        string.Format(UiText.Get("Remote.ConnError", "Connection error: {0}: {1}"), url.Host + "\\" + url.Share, exception.Message);
}
