using System.Collections.Concurrent;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Passwords;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// Logging in to an SMB host: L asks for the user name and password in the form, the host's shares are listed under that login, and the
/// login is kept in the password safe, so later scans list the shares by themselves. O forgets it after a y.
/// </summary>
public sealed partial class NetworkBrowserModel
{
    private sealed record LoginOutcome(string Host, string Username, string Password, IReadOnlyList<string>? Shares, bool Typed);

    private readonly ConcurrentQueue<LoginOutcome> _logins = new();
    private string? _loginHost;
    private string? _pendingLogout;

    /// <summary>True when the form's Enter logs in rather than connects.</summary>
    public bool IsLoggingIn => _loginHost is not null;

    /// <summary>L: fills the form for a login to the SMB host under the cursor; false when there is none.</summary>
    public bool AskLogin()
    {
        if (_current is not { IsSmb: true } row)
        {
            Status = "Choose an SMB host to log in to.";
            return false;
        }
        _loginHost = row.Host;
        _target = row;
        OnPropertyChanged(nameof(ShowForm));
        OnPropertyChanged(nameof(FormHeading));
        Status = $"Type the user name and password for {row.Host}, then Enter.";
        return true;
    }

    /// <summary>The form's Enter after L: lists the host's shares under the login, off the key handler.</summary>
    public void Login(string password)
    {
        if (_loginHost is not { } host)
        {
            return;
        }
        var user = UserName.Trim();
        if (user.Length == 0 || user.Any(char.IsControl))
        {
            Status = "A user name is required.";
            return;
        }
        _loginHost = null;
        OnPropertyChanged(nameof(FormHeading));
        Status = $"Logging in to {host} as {user}…";
        ListShares(host, user, password, typed: true);
    }

    /// <summary>O: asks before forgetting the saved logins of the host under the cursor.</summary>
    public void AskLogout()
    {
        if (_current is not { } row || SavedLogins().All(login => !SameHost(login.Host, row.Host)))
        {
            Status = "There is no saved login for this host.";
            return;
        }
        _pendingLogout = row.Host;
        Status = $"Log out of {row.Host} and remove the saved password? (y/n)";
    }

    private void Logout(string host, bool yes)
    {
        _pendingLogout = null;
        if (!yes)
        {
            Status = "Kept.";
            return;
        }
        foreach (var login in SavedLogins().Where(login => SameHost(login.Host, host)))
        {
            _passwords.Delete(SmbLoginKey.Id(login.Host, login.Username));
        }
        // The shares seen only through the login go; a later scan lists what the host shows to anyone.
        _discovered.RemoveAll(row => row.Login is not null && SameHost(row.Host, host));
        Rebuild();
        Status = $"Logged out of {host}; the saved password is removed.";
    }

    private void ListSavedLogins()
    {
        foreach (var (host, user, password) in SavedLogins())
        {
            ListShares(host, user, password, typed: false);
        }
    }

    private List<(string Host, string Username, string Password)> SavedLogins()
    {
        var saved = new List<(string, string, string)>();
        foreach (var entry in _passwords.List())
        {
            if (SmbLoginKey.TryParse(entry.Id, out var host, out var user))
            {
                saved.Add((host, user, entry.Password));
            }
        }
        return saved;
    }

    private void ListShares(string host, string user, string password, bool typed)
    {
        var token = _scan?.Token ?? CancellationToken.None;
        _ = Task.Run(async () =>
        {
            IReadOnlyList<string>? shares = null;
            try
            {
                shares = (await _discovery.ListSharesWithLoginAsync(host, user, password, token))?.Shares;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // A host that refuses or does not answer is a failed login, which the status line says.
            }
            _logins.Enqueue(new LoginOutcome(host, user, password, shares, typed));
        }, token);
    }

    private bool ApplyLogins()
    {
        var changed = false;
        while (_logins.TryDequeue(out var outcome))
        {
            if (outcome.Shares is null)
            {
                if (outcome.Typed)
                {
                    Status = $"The login to {outcome.Host} failed.";
                }
                continue;
            }
            foreach (var share in outcome.Shares)
            {
                _discovered.RemoveAll(row => SameHost(row.Host, outcome.Host) && string.Equals(row.Share, share, StringComparison.OrdinalIgnoreCase));
                _discovered.Add(new HostRow($"{outcome.Host}\\{share} (SMB, {outcome.Username})", HostKind.SmbShare, outcome.Host, share, null)
                {
                    Login = outcome.Username,
                });
            }
            changed = true;
            if (outcome.Typed)
            {
                Status = Remember(outcome)
                    ? $"Logged in to {outcome.Host} as {outcome.Username}."
                    : "Logged in, but the password safe could not be opened, so the login was not saved.";
            }
        }
        return changed;
    }

    private bool Remember(LoginOutcome outcome)
    {
        try
        {
            if (!_passwords.IsUnlocked && !_passwords.Unlock())
            {
                return false;
            }
            _passwords.Save(new PasswordEntry
            {
                Id = SmbLoginKey.Id(outcome.Host, outcome.Username),
                Title = $"SMB login {outcome.Username}@{outcome.Host}",
                Username = outcome.Username,
                Category = PasswordCategory.Network,
                Password = outcome.Password,
            });
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static bool SameHost(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
