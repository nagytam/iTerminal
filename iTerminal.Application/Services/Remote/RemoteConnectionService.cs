using iTerminal.Domain.Data;
using System.Text.Json;
using iConsole.Localization;
using System.Text.Json.Serialization;
using iTerminal.Domain.Model.Remote;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Passwords;

namespace iTerminal.Application.Services.Remote;

/// <summary>The saved remote connections, in name order.</summary>
public interface IRemoteConnectionService
{
    IReadOnlyList<RemoteConnection> GetAll();
    RemoteConnection? Get(string id);

    /// <summary>Adds or replaces the entry with the same id. Throws <see cref="InvalidOperationException"/> when it is not sound.</summary>
    void Save(RemoteConnection connection);

    /// <summary>
    /// Saves, and for a file-drive entry also records the login the drives look up
    /// (<see cref="NetworkConnectionProfile"/> + password manager; S3 is a password manager entry alone). A null or empty <paramref name="password"/>
    /// keeps the one already saved; the password never goes into the connection's own JSON.
    /// </summary>
    void Save(RemoteConnection connection, string? password);

    void Delete(string id);

    /// <summary>Stamps the entry as connected to now.</summary>
    void MarkConnected(string id);
}

/// <summary>Keeps the connections as JSON in one setting, the way <see cref="NetworkProfileService"/> keeps its profiles.</summary>
public sealed class RemoteConnectionService(
    ISettingsService settingsService,
    INetworkProfileService? networkProfiles = null,
    IPasswordManager? passwordManager = null) : IRemoteConnectionService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly Lock _lock = new();

    public IReadOnlyList<RemoteConnection> GetAll()
    {
        lock (_lock)
        {
            return Read();
        }
    }

    public RemoteConnection? Get(string id)
    {
        lock (_lock)
        {
            return Read().FirstOrDefault(c => c.Id == id);
        }
    }

    public void Save(RemoteConnection connection) => Save(connection, null);

    public void Save(RemoteConnection connection, string? password)
    {
        if (connection.Validate() is { } problem)
        {
            throw new InvalidOperationException(problem);
        }

        var saved = connection.Clone();
        saved.Name = saved.Name.Trim();
        saved.Host = saved.Host.Trim();
        saved.Username = saved.Username.Trim();
        saved.RemotePath = string.IsNullOrWhiteSpace(saved.RemotePath) ? null : saved.RemotePath.Trim();
        saved.Region = string.IsNullOrWhiteSpace(saved.Region) || saved.Protocol != RemoteProtocol.S3 ? null : saved.Region.Trim();
        if (saved.Protocol != RemoteProtocol.Ftp)
        {
            saved.FtpTls = FtpTlsMode.Auto;
            saved.FtpData = FtpDataMode.Auto;
        }

        if (saved.Protocol is RemoteProtocol.Smb or RemoteProtocol.S3)
        {
            saved.Port = null; // SMB is always on 445; an S3 port is part of the endpoint.
        }

        lock (_lock)
        {
            var stored = Read().FirstOrDefault(c => c.Id == saved.Id);
            var typeChanged = stored is not null && stored.Protocol != saved.Protocol;

            // Every refusal comes before anything is removed, so a refused save keeps the login as it was.
            RefuseFtpConflict(saved);
            var s3Secret = saved.Protocol == RemoteProtocol.S3 ? S3Secret(saved, stored, password) : null;
            if (typeChanged && (stored!.HasSavedCredential || !string.IsNullOrEmpty(password)))
            {
                RequireUnlocked();
            }

            if (typeChanged)
            {
                // The old secret must not be sent to a server of another kind.
                RemoveLogin(saved.Id);
                saved.HasSavedCredential = false;
            }

            if (saved.Protocol == RemoteProtocol.S3)
            {
                SaveS3Login(saved, s3Secret!);
            }
            else if (saved.IsFileDrive)
            {
                // Before the entry is written: a locked password manager refuses, and the entry must not
                // then claim a password it does not have.
                SaveLogin(saved, password);
            }
            else
            {
                saved.Secure = false;
                saved.RemotePath = null;
                if (saved.Protocol == RemoteProtocol.Ssh)
                {
                    SaveSshProfile(saved, password);
                }
                else
                {
                    if (connection.HasSavedCredential || networkProfiles?.Get(saved.Id) is not null)
                    {
                        // The entry used to be an FTP or WebDAV one: its login goes with it.
                        RemoveLogin(saved.Id);
                    }

                    saved.HasSavedCredential = false;
                }
            }

            var connections = Read().Where(c => c.Id != saved.Id).ToList();
            connections.Add(saved);
            Write(connections);
        }
    }

    public void Delete(string id)
    {
        lock (_lock)
        {
            var connections = Read();
            // Locked after a restart, the manager would keep the secret, and the S3 drive could still pick it.
            if (connections.Any(c => c.Id == id && c.HasSavedCredential) && passwordManager is { IsUnlocked: false })
            {
                passwordManager.Unlock();
            }

            Write(connections.Where(c => c.Id != id).ToList());
            RemoveLogin(id);
        }
    }

    /// <summary>
    /// What <c>ContentModelFtpDrive</c> / <c>ContentModelWebDavDrive</c> look for when a URL names a user: a profile of
    /// the same protocol, host (with the port, when it is not the default) and user, and a secret under its id.
    /// </summary>
    private void SaveLogin(RemoteConnection saved, string? password)
    {
        if (!string.IsNullOrEmpty(password))
        {
            var kind = saved.Protocol switch { RemoteProtocol.Ftp => "FTP", RemoteProtocol.Smb => "SMB", _ => "WebDAV" };
            SaveSecret(saved, kind, password);
            saved.HasSavedCredential = true;
        }

        // Anonymous: the drives look a profile up by user name, so there is nothing to find and nothing to keep.
        if (string.IsNullOrEmpty(saved.Username) && saved.HasSavedCredential)
        {
            passwordManager?.DeleteSecret(saved.Id);
            saved.HasSavedCredential = false;
        }

        networkProfiles?.Save(new NetworkConnectionProfile
        {
            Id = saved.Id,
            Protocol = saved.Protocol switch
            {
                RemoteProtocol.Ftp => NetworkProtocol.Ftp,
                RemoteProtocol.Smb => NetworkProtocol.Smb,
                _ => NetworkProtocol.WebDav,
            },
            Host = saved.DriveHost,
            ShareName = saved.Protocol == RemoteProtocol.Smb ? ShareOf(saved) : null,
            FtpTls = saved.FtpTls,
            FtpData = saved.FtpData,
            Username = saved.Username,
            HasSavedCredential = saved.HasSavedCredential,
        });
    }

    /// <summary>
    /// Writes the password manager entry the drives look a login up in. A locked password manager refuses.
    /// </summary>
    private void SaveSecret(RemoteConnection saved, string kind, string password)
    {
        RequireUnlocked().Save(new PasswordEntry
        {
            Id = saved.Id,
            Title = $"{kind} {saved.Username}@{saved.DriveHost}",
            Username = saved.Username,
            Category = PasswordCategory.Network,
            Password = password,
        });
    }

    private IPasswordManager RequireUnlocked() =>
        passwordManager is not null && (passwordManager.IsUnlocked || passwordManager.Unlock())
            ? passwordManager
            : throw new InvalidOperationException(UiText.Get("Remote.VaultClosed", "The password manager could not be opened, so nothing was saved."));

    private static string ShareOf(RemoteConnection connection) =>
        (connection.RemotePath ?? string.Empty).Replace('\\', '/').Trim('/').Split('/')[0];

    /// <summary>The FTP drive finds a login by host and user alone, so two entries for one login must agree on the modes.</summary>
    private void RefuseFtpConflict(RemoteConnection saved)
    {
        if (saved.Protocol == RemoteProtocol.Ftp && Read().Any(c => c.Id != saved.Id && c.Protocol == RemoteProtocol.Ftp
                && string.Equals(c.DriveHost, saved.DriveHost, StringComparison.OrdinalIgnoreCase)
                && string.Equals(c.Username, saved.Username, StringComparison.OrdinalIgnoreCase)
                && (c.FtpTls != saved.FtpTls || c.FtpData != saved.FtpData)))
        {
            throw new InvalidOperationException(UiText.Get("Remote.FtpConflict",
                "Another FTP connection has this host and user with different security or data settings."));
        }
    }

    private static string S3Notes(RemoteConnection connection)
    {
        List<string> lines = [];
        if (connection.Host.Length > 0)
        {
            lines.Add("endpoint=" + connection.Host);
        }

        if (!string.IsNullOrEmpty(connection.Region))
        {
            lines.Add("region=" + connection.Region);
        }

        return string.Join('\n', lines);
    }

    /// <summary>
    /// The secret an S3 entry is saved with: the one typed, else the one this entry already has. Refuses when there is
    /// none, or when another password entry for the same key id says something else — the S3 drive picks by key id.
    /// </summary>
    private string S3Secret(RemoteConnection saved, RemoteConnection? stored, string? password)
    {
        var passwords = RequireUnlocked();
        var secret = password;
        if (string.IsNullOrEmpty(secret) && stored is { Protocol: RemoteProtocol.S3 } && stored.Username == saved.Username)
        {
            secret = passwords.Get(saved.Id)?.Password;
        }

        if (string.IsNullOrEmpty(secret))
        {
            throw new InvalidOperationException(UiText.Get("Remote.SecretNeeded", "Enter the secret access key in Password."));
        }

        var notes = S3Notes(saved);
        if (passwords.List().Any(e => e.Id != saved.Id && e.Title.StartsWith("s3", StringComparison.OrdinalIgnoreCase)
                && string.Equals(e.Username, saved.Username, StringComparison.Ordinal)
                && (e.Password != secret || e.Notes.Replace("\r", string.Empty).Trim() != notes)))
        {
            throw new InvalidOperationException(UiText.Get("Remote.S3Conflict",
                "The password manager has another S3 entry for this access key id with different settings."));
        }

        return secret;
    }

    private void SaveS3Login(RemoteConnection saved, string secret)
    {
        RequireUnlocked().Save(new PasswordEntry
        {
            Id = saved.Id,
            Title = $"S3 {saved.Name}",
            Username = saved.Username,
            Category = PasswordCategory.Network,
            Password = secret,
            Notes = S3Notes(saved),
        });
        saved.HasSavedCredential = true;
    }

    /// <summary>
    /// An SSH entry is also a network profile, so the SFTP drive finds its login under the same host and user it
    /// connects with. A non-default port gets none: the SSH drive has no port to connect on, so the entry is
    /// left to the shell alone rather than listed for an SFTP connection that cannot be made.
    /// <para>
    /// A password, when one is given, is kept for the SFTP drive (the shell still asks for its own). Saving again
    /// without one keeps the password already saved; otherwise the profile authenticates with the key or the agent.
    /// </para>
    /// </summary>
    private void SaveSshProfile(RemoteConnection saved, string? password)
    {
        var previous = networkProfiles?.Get(saved.Id);
        if (previous is not null && previous.Protocol != NetworkProtocol.Ssh)
        {
            // The entry used to be an FTP or WebDAV one: its login goes with it.
            RemoveLogin(saved.Id);
        }

        saved.HasSavedCredential = false;
        if (saved.EffectivePort != saved.DefaultPort || networkProfiles is null)
        {
            return;
        }

        var passwordAuth = !string.IsNullOrEmpty(password)
            || previous is { SshAuthMethod: SshAuthMethod.Password, HasSavedCredential: true };
        if (!string.IsNullOrEmpty(password))
        {
            SaveSecret(saved, "SSH", password);
        }

        networkProfiles.Save(new NetworkConnectionProfile
        {
            Id = saved.Id,
            Protocol = NetworkProtocol.Ssh,
            Host = saved.Host,
            Username = saved.Username,
            SshAuthMethod = passwordAuth ? SshAuthMethod.Password : SshAuthMethod.PrivateKey,
            PrivateKeyPath = passwordAuth || string.IsNullOrEmpty(saved.PrivateKeyPath) ? null : saved.PrivateKeyPath,
            HasSavedCredential = passwordAuth,
        });
        saved.HasSavedCredential = passwordAuth;
    }

    private void RemoveLogin(string id)
    {
        if (networkProfiles?.Get(id) is not null)
        {
            networkProfiles.Delete(id);
        }

        try
        {
            passwordManager?.DeleteSecret(id);
        }
        catch (InvalidOperationException)
        {
            // Locked: the entry stays in the manager, where it can be removed by hand. Deleting the
            // connection must not fail for it.
        }
    }

    public void MarkConnected(string id)
    {
        lock (_lock)
        {
            var connections = Read();
            var connection = connections.FirstOrDefault(c => c.Id == id);
            if (connection is not null)
            {
                connection.LastConnectedUtc = DateTime.UtcNow;
                Write(connections);
            }
        }
    }

    private List<RemoteConnection> Read()
    {
        var json = settingsService.Get(Settings.RemoteConnections);
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        try
        {
            var connections = JsonSerializer.Deserialize<List<RemoteConnection>>(json, JsonOptions) ?? [];
            // A null entry ("[null]") is not a connection; sorting it threw from the dialog that opened the list.
            return [.. connections.Where(c => c is not null).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void Write(List<RemoteConnection> connections) =>
        settingsService.Set(Settings.RemoteConnections, JsonSerializer.Serialize(connections, JsonOptions));
}
