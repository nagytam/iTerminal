using System.Collections.Concurrent;
using iConsole.Data;
using iTerminal.Application.Services;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Passwords;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What a row of the network browser stands for.</summary>
public enum HostKind
{
    SavedProfile,
    Ssh,
    SmbShare,
    SmbHost,

    /// <summary>An NFS server a Bonjour announcement named: its exports are listed when it is chosen.</summary>
    Nfs,
}

/// <summary>One row: a saved connection, or a host (or a share of it) the scan found.</summary>
public sealed record HostRow(string Label, HostKind Kind, string Host, string? Share, NetworkConnectionProfile? Profile)
{
    /// <summary>The user whose login showed this share, or null when anyone sees it.</summary>
    public string? Login { get; init; }

    public bool IsSmb => Kind is HostKind.SmbShare or HostKind.SmbHost || Profile?.Protocol == NetworkProtocol.Smb;

    public override string ToString() => Label;
}

/// <summary>
/// Shift+Alt+F8 or Go > Network hosts: the saved SSH and SMB connections, then the hosts the scan of the local subnets finds, which
/// arrive while the dialog is open (the scan runs on its own task and its rows land in <see cref="Tick"/>). Enter on a saved connection
/// connects; on a found host it fills the form, and the form's Enter connects with its user name, password and share, saving the
/// connection (its password in the password manager, never in the URL) when asked. D deletes a saved connection after a y.
/// </summary>
public sealed partial class NetworkBrowserModel : ObservableModel, IDisposable
{
    public const string Heading = "Network Browser";

    /// <summary>The count over the list.</summary>
    public string HostsHeading => $" Hosts ({_rows.Count})";

    /// <summary>Whether a scan runs: the heading says so.</summary>
    public bool Scanning => _scanTask is not null;

    /// <summary>The form is shown once a host is chosen or a login starts: the list alone is the first screen.</summary>
    public bool ShowForm => _target is not null;

    /// <summary>Esc in the form: back to the list.</summary>
    public void Back()
    {
        _target = null;
        _loginHost = null;
        Status = string.Empty;
        OnPropertyChanged(nameof(ShowForm));
        OnPropertyChanged(nameof(FormHeading));
    }

    private readonly INetworkDiscoveryService _discovery;
    private readonly INetworkProfileService _profiles;
    private readonly IPasswordManager _passwords;
    private readonly ConcurrentQueue<DiscoveredHost> _found = new();
    private readonly ConcurrentQueue<iTerminal.Application.Services.Mdns.BonjourService> _bonjourFound = new();
    private CancellationTokenSource? _scan;
    private Task? _scanTask;
    private IReadOnlyList<HostRow> _rows = [];
    private List<HostRow> _discovered = [];
    private HostRow? _current;
    private HostRow? _target;
    private string _status = string.Empty;
    private string _userName = string.Empty;
    private string _share = string.Empty;
    private bool _save;
    private HostRow? _pendingDelete;

    public NetworkBrowserModel(INetworkDiscoveryService discovery, INetworkProfileService profiles, IPasswordManager passwords)
    {
        _discovery = discovery;
        _profiles = profiles;
        _passwords = passwords;
        Rebuild();
    }

    public IReadOnlyList<HostRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
            OnPropertyChanged(nameof(HostsHeading));
        }
    }

    public HostRow? Current
    {
        get => _current;
        set => Set(ref _current, value);
    }

    public string Status
    {
        get => _status;
        set => Set(ref _status, value);
    }

    /// <summary>The host the form connects to.</summary>
    public string FormHeading => _target is null ? "Choose a host, then Enter" : $"Connect to {_target.Host}" + (_target.IsSmb ? " (SMB)" : " (SSH)");

    public string UserName
    {
        get => _userName;
        set => Set(ref _userName, value);
    }

    public string Share
    {
        get => _share;
        set => Set(ref _share, value);
    }

    public bool Save
    {
        get => _save;
        set => Set(ref _save, value);
    }

    public bool IsAsking => _pendingDelete is not null || _pendingLogout is not null;

    public bool IsScanning => _scanTask is { IsCompleted: false };

    /// <summary>Scans the local subnets again; the found rows are replaced as the new ones arrive.</summary>
    public void Scan()
    {
        _scan?.Cancel();
        _scan = new CancellationTokenSource();
        var token = _scan.Token;
        _discovered = [];
        Rebuild();
        Status = "Scanning the local network…";
        _scanTask = Task.Run(async () =>
        {
            await foreach (var host in _discovery.ScanAsync(token).WithCancellation(token))
            {
                _found.Enqueue(host);
            }
        }, token);
        // The Bonjour announcements are listened for alongside the subnet scan; a network that cannot browse them adds nothing.
        _ = Task.Run(async () =>
        {
            try
            {
                foreach (var service in await _discovery.BrowseBonjourAsync(token))
                {
                    _bonjourFound.Enqueue(service);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Best-effort, as the scan is: the hosts the subnet scan found are still listed.
            }
        }, token);
        ListSavedLogins();
    }

    /// <summary>The hosts found since the last pass, and the scan's end.</summary>
    public void Tick()
    {
        var changed = false;
        while (_found.TryDequeue(out var host))
        {
            _discovered.AddRange(RowsOf(host));
            changed = true;
        }
        while (_bonjourFound.TryDequeue(out var service))
        {
            foreach (var row in BonjourRowsOf(service))
            {
                // A host the subnet scan already listed under the same kind is not listed twice.
                if (!_discovered.Any(existing => existing.Host == row.Host && existing.Kind == row.Kind))
                {
                    _discovered.Add(row);
                }
            }
            changed = true;
        }
        changed |= ApplyLogins();
        if (changed)
        {
            Rebuild();
        }
        if (_scanTask is { IsCompleted: true } done)
        {
            _scanTask = null;
            if (!IsAsking)
            {
                // A finished scan leaves no status behind: the count over the list says what it found.
                Status = done.IsFaulted ? $"The scan failed: {done.Exception?.GetBaseException().Message}" : string.Empty;
            }
        }
    }

    /// <summary>Enter on a row: a saved connection's URL to open; for a found host, null, and the form is filled for it.</summary>
    public Url? Choose()
    {
        if (_current is not { } row)
        {
            return null;
        }
        if (row.Profile is { } profile)
        {
            return UrlOf(profile);
        }
        if (row.Kind == HostKind.Nfs)
        {
            // An NFS server opens at its exports, as an NFS drive's root lists them.
            return new Url(iTerminal.Application.Services.Nfs.NfsDriveUrl.HostUrl(row.Host));
        }
        _loginHost = null;
        _target = row;
        Share = row.Share ?? string.Empty;
        UserName = row.Login ?? UserName;
        OnPropertyChanged(nameof(ShowForm));
        OnPropertyChanged(nameof(FormHeading));
        Status = row.IsSmb && row.Share is null ? "Type the user name, the password and the share." : "Type the user name and the password (empty: the SSH key).";
        return null;
    }

    /// <summary>The form's Enter: the URL to open, with the connection saved when asked; null, with the reason in the status line.</summary>
    public Url? Connect(string password)
    {
        if (_target is not { } row)
        {
            Status = "Choose a host first.";
            return null;
        }
        var isSmb = row.IsSmb;
        var share = Share.Trim();
        if (isSmb && share.Length == 0)
        {
            Status = "A share name is required.";
            return null;
        }
        var profile = new NetworkConnectionProfile
        {
            Protocol = isSmb ? NetworkProtocol.Smb : NetworkProtocol.Ssh,
            Host = row.Host,
            Username = UserName.Trim(),
            ShareName = isSmb ? share : null,
            SshAuthMethod = isSmb ? null : string.IsNullOrEmpty(password) ? SshAuthMethod.PrivateKey : SshAuthMethod.Password,
        };
        if (Save)
        {
            if (!string.IsNullOrEmpty(password))
            {
                _passwords.Save(new PasswordEntry
                {
                    Id = profile.Id,
                    Title = $"{(isSmb ? "SMB" : "SSH")} {profile.Username}@{profile.Host}" + (profile.ShareName is null ? string.Empty : $"/{profile.ShareName}"),
                    Username = profile.Username,
                    Category = PasswordCategory.Network,
                    Password = password,
                });
                profile.HasSavedCredential = true;
            }
            _profiles.Save(profile);
            Rebuild();
        }
        Status = $"Connecting to {row.Host}…";
        return UrlOf(profile);
    }

    /// <summary>D: asks before deleting the saved connection under the cursor, and its stored password.</summary>
    public void AskDelete()
    {
        if (_current is not { Profile: { } profile } row)
        {
            Status = "Only a saved connection can be deleted.";
            return;
        }
        _pendingDelete = row;
        Status = $"Delete the saved connection {profile.Username}@{profile.Host} and its password? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_pendingLogout is { } host)
        {
            Logout(host, yes);
            return;
        }
        if (_pendingDelete is not { Profile: { } profile })
        {
            return;
        }
        _pendingDelete = null;
        if (!yes)
        {
            Status = "Kept.";
            return;
        }
        _profiles.Delete(profile.Id);
        _passwords.DeleteSecret(profile.Id);
        Rebuild();
        Status = $"Deleted {profile.Username}@{profile.Host}.";
    }

    public void Dispose()
    {
        _scan?.Cancel();
        _scan?.Dispose();
    }

    private static Url UrlOf(NetworkConnectionProfile profile)
    {
        var user = string.IsNullOrEmpty(profile.Username) ? string.Empty : profile.Username + "@";
        return new Url(profile.Protocol == NetworkProtocol.Smb
            ? $"{Container.SMB}{user}{profile.Host}/{profile.ShareName}/"
            : $"{Container.SSH}{user}{profile.Host}:/");
    }

    private void Rebuild()
    {
        var previous = _current;
        var saved = _profiles.GetAll().Select(profile => new HostRow(
            profile.Protocol == NetworkProtocol.Smb
                ? $"* {profile.Username}@{profile.Host}/{profile.ShareName} (SMB, saved)"
                : $"* {profile.Username}@{profile.Host} (SSH, saved)",
            HostKind.SavedProfile, profile.Host, profile.ShareName, profile));
        Rows = [.. saved, .. _discovered];
        _current = Rows.FirstOrDefault(row => row.Label == previous?.Label) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Current));
    }

    /// <summary>The rows a Bonjour announcement stands for: SSH, SMB or NFS on the host it names, labelled with the instance's own name.</summary>
    private static IEnumerable<HostRow> BonjourRowsOf(iTerminal.Application.Services.Mdns.BonjourService service)
    {
        var host = service.Address?.ToString() ?? service.HostName;
        switch (service.ServiceType)
        {
            case "_sftp-ssh._tcp.local":
            case "_ssh._tcp.local":
                yield return new HostRow($"{host} (SSH, {service.Instance})", HostKind.Ssh, host, null, null);
                break;
            case "_smb._tcp.local":
                yield return new HostRow($"{host} (SMB, login required, {service.Instance})", HostKind.SmbHost, host, null, null);
                break;
            case "_nfs._tcp.local":
                yield return new HostRow($"{host} (NFS, {service.Instance})", HostKind.Nfs, host, null, null);
                break;
        }
    }

    private static IEnumerable<HostRow> RowsOf(DiscoveredHost host)
    {
        var address = host.IPAddress.ToString();
        if (host.SshAvailable)
        {
            yield return new HostRow($"{address} (SSH)", HostKind.Ssh, address, null, null);
        }
        if (!host.SmbAvailable)
        {
            yield break;
        }
        if (host.Shares.Count == 0)
        {
            yield return new HostRow($"{address} (SMB, login required)", HostKind.SmbHost, address, null, null);
        }
        foreach (var share in host.Shares)
        {
            yield return new HostRow($"{address}\\{share} (SMB)", HostKind.SmbShare, address, share, null);
        }
    }
}
